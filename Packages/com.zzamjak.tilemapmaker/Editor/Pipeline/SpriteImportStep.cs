using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 소스 폴더의 개별 타일 PNG 를 프로젝트로 복사하고 타일맵에 알맞은 임포트 설정을 적용한다.
    ///
    /// 처리 순서
    ///   1) 파일 복사 (AssetDatabase 는 Assets 외부 파일을 다룰 수 없으므로 복사가 필수)
    ///   2) AssetDatabase.Refresh 로 한 번에 등록
    ///   3) 임포트 설정 일괄 적용 (StartAssetEditing 으로 묶어 리임포트 횟수를 줄인다)
    ///   4) 스프라이트 레퍼런스 수집
    /// </summary>
    public static class SpriteImportStep
    {
        /// <summary>스텝 실행. 실패 시 Report 에 오류를 남기고 false 를 반환한다.</summary>
        public static bool Execute(ImportContext context)
        {
            AssetPathUtility.EnsureFolderExists(context.SpritesFolder);

            // 1) 개별 타일 + 베이스 타일 복사
            List<string> imported = new List<string>();

            foreach (KeyValuePair<int, string> pair in context.Source.IndexedTilePaths)
            {
                string assetPath = AssetPathUtility.Combine(
                    context.SpritesFolder, Path.GetFileName(pair.Value));

                if (CopyIntoProject(pair.Value, assetPath, context))
                {
                    imported.Add(assetPath);
                }
            }

            if (!string.IsNullOrEmpty(context.Source.BaseTilePath))
            {
                string baseAssetPath = GetBaseAssetPath(context);
                if (CopyIntoProject(context.Source.BaseTilePath, baseAssetPath, context))
                {
                    imported.Add(baseAssetPath);
                }
            }

            if (imported.Count == 0)
            {
                context.Report.Error("프로젝트로 복사된 텍스처가 없습니다.");
                return false;
            }

            // 2) 복사한 파일을 애셋으로 등록
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 3) 임포트 설정 일괄 적용
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (string assetPath in imported)
                {
                    ApplySpriteSettings(assetPath, context);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 4) 스프라이트 수집
            CollectSprites(context);
            CollectBaseSprite(context);

            if (context.SlotSprites.Count == 0)
            {
                context.Report.Error("임포트된 타일 스프라이트가 하나도 없습니다.");
                return false;
            }

            context.Report.Step($"스프라이트 임포트 완료 ({context.SlotSprites.Count}개" +
                                (context.BaseSprite != null ? " + 베이스 1개" : string.Empty) +
                                $", PPU {context.PixelsPerUnit})");
            return true;
        }

        // ── 경로 ────────────────────────────────────────────────────

        private static string GetBaseAssetPath(ImportContext context)
        {
            return AssetPathUtility.Combine(
                context.SpritesFolder, Path.GetFileName(context.Source.BaseTilePath));
        }

        // ── 스프라이트 수집 ─────────────────────────────────────────

        /// <summary>슬롯별 스프라이트를 수집한다.</summary>
        private static void CollectSprites(ImportContext context)
        {
            foreach (KeyValuePair<int, string> pair in context.Source.IndexedTilePaths)
            {
                string assetPath = AssetPathUtility.Combine(
                    context.SpritesFolder, Path.GetFileName(pair.Value));

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null)
                {
                    context.Report.Warn($"스프라이트를 불러오지 못했습니다: {assetPath}");
                    continue;
                }

                context.SlotSprites[pair.Key] = sprite;
            }
        }

        private static void CollectBaseSprite(ImportContext context)
        {
            if (string.IsNullOrEmpty(context.Source.BaseTilePath))
            {
                return;
            }

            string assetPath = GetBaseAssetPath(context);
            context.BaseSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

            if (context.BaseSprite == null)
            {
                context.Report.Warn($"베이스 스프라이트를 불러오지 못했습니다: {assetPath}");
            }
        }

        // ── 공용 ────────────────────────────────────────────────────

        /// <summary>프로젝트 밖 파일을 Assets 내부로 복사한다. 원본은 변경하지 않는다.</summary>
        private static bool CopyIntoProject(string sourceAbsolutePath, string projectRelativePath, ImportContext context)
        {
            try
            {
                string destination = Path.Combine(
                    Directory.GetParent(Application.dataPath).FullName,
                    projectRelativePath.Replace('/', Path.DirectorySeparatorChar));

                string destinationFolder = Path.GetDirectoryName(destination);
                if (!string.IsNullOrEmpty(destinationFolder) && !Directory.Exists(destinationFolder))
                {
                    Directory.CreateDirectory(destinationFolder);
                }

                bool isNew = !File.Exists(destination);
                File.Copy(sourceAbsolutePath, destination, true);

                if (isNew)
                {
                    context.Report.TrackCreated(projectRelativePath);
                }

                return true;
            }
            catch (Exception e)
            {
                context.Report.Warn($"복사 실패 {Path.GetFileName(sourceAbsolutePath)}: {e.Message}");
                return false;
            }
        }

        /// <summary>
        /// 타일맵용 텍스처 임포트 설정을 적용한다.
        /// FullRect + Extrude 0 + Clamp + mipmap off 는 타일 경계 이음새(seam)를 막기 위해 필수다.
        /// </summary>
        private static void ApplySpriteSettings(string assetPath, ImportContext context)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                context.Report.Warn($"TextureImporter 를 얻지 못했습니다: {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = context.PixelsPerUnit;
            importer.filterMode = context.Settings.TextureFilterMode;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = context.Settings.UncompressedTextures
                ? TextureImporterCompression.Uncompressed
                : TextureImporterCompression.Compressed;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spriteGenerateFallbackPhysicsShape = false;
            importer.SetTextureSettings(settings);

            EditorUtility.SetDirty(importer);
            AssetDatabase.WriteImportSettingsIfDirty(assetPath);
        }
    }
}
