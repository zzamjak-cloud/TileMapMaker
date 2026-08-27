using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 소스 폴더의 PNG 를 프로젝트로 복사하고 타일맵에 알맞은 임포트 설정을 적용한다.
    ///
    /// 처리 순서
    ///   1) 파일 복사 (AssetDatabase 는 Assets 외부 파일을 다룰 수 없으므로 복사가 필수)
    ///   2) AssetDatabase.Refresh 로 한 번에 등록
    ///   3) 임포트 설정 일괄 적용 (StartAssetEditing 으로 묶어 리임포트 횟수를 줄인다)
    ///   4) 시트 모드라면 그리드 슬라이싱
    ///   5) 스프라이트 레퍼런스 수집
    /// </summary>
    public static class SpriteImportStep
    {
        /// <summary>스텝 실행. 실패 시 Report 에 오류를 남기고 false 를 반환한다.</summary>
        public static bool Execute(ImportContext context)
        {
            AssetPathUtility.EnsureFolderExists(context.SpritesFolder);

            bool useSheet = context.Settings.UseTileSheet && context.Source.HasTileSheet;
            if (context.Settings.UseTileSheet && !context.Source.HasTileSheet)
            {
                context.Report.Warn("tilesheet.png 이 없어 개별 PNG 모드로 전환합니다.");
            }

            // 1) 복사 대상 목록 구성
            List<(string assetPath, SpriteImportMode mode)> imported =
                new List<(string, SpriteImportMode)>();

            if (useSheet)
            {
                string sheetAssetPath = GetSheetAssetPath(context);
                if (CopyIntoProject(context.Source.TileSheetPath, sheetAssetPath, context))
                {
                    imported.Add((sheetAssetPath, SpriteImportMode.Multiple));
                }
                else
                {
                    context.Report.Error("tilesheet.png 를 프로젝트로 복사하지 못했습니다.");
                    return false;
                }
            }
            else
            {
                foreach (KeyValuePair<int, string> pair in context.Source.IndexedTilePaths)
                {
                    string assetPath = AssetPathUtility.Combine(
                        context.SpritesFolder, Path.GetFileName(pair.Value));

                    if (CopyIntoProject(pair.Value, assetPath, context))
                    {
                        imported.Add((assetPath, SpriteImportMode.Single));
                    }
                }
            }

            // 베이스 타일은 시트에 포함되지 않으므로 항상 개별로 임포트한다.
            if (!string.IsNullOrEmpty(context.Source.BaseTilePath))
            {
                string baseAssetPath = GetBaseAssetPath(context);
                if (CopyIntoProject(context.Source.BaseTilePath, baseAssetPath, context))
                {
                    imported.Add((baseAssetPath, SpriteImportMode.Single));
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
                foreach ((string assetPath, SpriteImportMode mode) entry in imported)
                {
                    ApplySpriteSettings(entry.assetPath, entry.mode, context);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 4) 시트 슬라이싱
            if (useSheet && !SliceSheet(GetSheetAssetPath(context), context))
            {
                return false;
            }

            // 5) 스프라이트 수집
            if (useSheet)
            {
                CollectSheetSprites(context);
            }
            else
            {
                CollectIndividualSprites(context);
            }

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

        private static string GetSheetAssetPath(ImportContext context)
        {
            return AssetPathUtility.Combine(context.SpritesFolder, context.TilesetName + "_tilesheet.png");
        }

        private static string GetBaseAssetPath(ImportContext context)
        {
            return AssetPathUtility.Combine(
                context.SpritesFolder, Path.GetFileName(context.Source.BaseTilePath));
        }

        // ── 스프라이트 수집 ─────────────────────────────────────────

        /// <summary>개별 PNG 모드에서 슬롯별 스프라이트를 수집한다.</summary>
        private static void CollectIndividualSprites(ImportContext context)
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

        /// <summary>시트 모드에서 슬라이싱된 서브 스프라이트를 슬롯에 매칭한다.</summary>
        private static void CollectSheetSprites(ImportContext context)
        {
            string sheetAssetPath = GetSheetAssetPath(context);

            Dictionary<string, Sprite> byName = AssetDatabase
                .LoadAllAssetsAtPath(sheetAssetPath)
                .OfType<Sprite>()
                .GroupBy(s => s.name)
                .ToDictionary(g => g.Key, g => g.First());

            foreach (TileSlotDefinition slot in context.RuleTable.Slots)
            {
                if (byName.TryGetValue(slot.AssetName, out Sprite sprite))
                {
                    context.SlotSprites[slot.Index] = sprite;
                }
                else
                {
                    context.Report.Warn($"시트에서 {slot.AssetName} 스프라이트를 찾지 못했습니다.");
                }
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

        // ── 시트 슬라이싱 ───────────────────────────────────────────

        /// <summary>ISpriteEditorDataProvider 로 그리드 슬라이싱을 수행한다.</summary>
        private static bool SliceSheet(string assetPath, ImportContext context)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                context.Report.Error($"TextureImporter 를 얻지 못했습니다: {assetPath}");
                return false;
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            if (texture == null)
            {
                context.Report.Error($"텍스처를 불러오지 못했습니다: {assetPath}");
                return false;
            }

            TilesetRuleTable table = context.RuleTable;
            int columns = Mathf.Max(1, table.GridWidth);
            int rows = Mathf.Max(1, table.GridHeight);
            int cellWidth = texture.width / columns;
            int cellHeight = texture.height / rows;

            if (cellWidth <= 0 || cellHeight <= 0)
            {
                context.Report.Error(
                    $"시트 크기({texture.width}x{texture.height})가 그리드 {columns}x{rows} 에 맞지 않습니다.");
                return false;
            }

            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();

            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);
            if (provider == null)
            {
                context.Report.Error(
                    "Sprite Editor 데이터 프로바이더를 얻지 못했습니다. com.unity.2d.sprite 패키지를 확인하세요.");
                return false;
            }

            provider.InitSpriteEditorDataProvider();

            List<SpriteRect> rects = new List<SpriteRect>(table.Slots.Count);
            foreach (TileSlotDefinition slot in table.Slots)
            {
                // 슬롯은 좌상단부터 행우선. 스프라이트 좌표계는 좌하단 기준이므로 y 를 뒤집는다.
                int x = slot.Column * cellWidth;
                int y = texture.height - (slot.Row + 1) * cellHeight;

                if (x < 0 || y < 0 || x + cellWidth > texture.width || y + cellHeight > texture.height)
                {
                    context.Report.Warn($"{slot.FileName}: 슬롯 좌표가 시트 범위를 벗어나 건너뜁니다.");
                    continue;
                }

                rects.Add(new SpriteRect
                {
                    name = slot.AssetName,
                    spriteID = GUID.Generate(),
                    rect = new Rect(x, y, cellWidth, cellHeight),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero
                });
            }

            provider.SetSpriteRects(rects.ToArray());

            ISpriteNameFileIdDataProvider nameProvider = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameProvider != null)
            {
                nameProvider.SetNameFileIdPairs(
                    rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)).ToList());
            }

            provider.Apply();

            AssetImporter targetImporter = provider.targetObject as AssetImporter ?? importer;
            targetImporter.SaveAndReimport();

            context.Report.Step($"tilesheet.png 슬라이싱 완료 ({rects.Count}개 / 셀 {cellWidth}x{cellHeight}px)");
            return true;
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
        private static void ApplySpriteSettings(string assetPath, SpriteImportMode mode, ImportContext context)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                context.Report.Warn($"TextureImporter 를 얻지 못했습니다: {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = mode;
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
