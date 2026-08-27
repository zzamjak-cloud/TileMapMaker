using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 타일셋 임포트 전체 파이프라인.
    /// 스텝을 순서대로 실행하고, 실패하면 생성한 애셋을 되돌린다.
    /// </summary>
    public static class TileMapMakerPipeline
    {
        private const string ProgressTitle = "CAT TileMapMaker";

        /// <summary>
        /// 임포트를 실행한다.
        /// </summary>
        /// <param name="source">검사 완료된 소스 폴더 정보.</param>
        /// <param name="settings">사용할 설정.</param>
        /// <param name="outputRootOverride">출력 루트(Assets/...). null 이면 설정의 선택 폴더를 사용한다.</param>
        public static ImportReport Run(TilesetSourceInfo source, TileMapMakerSettings settings, string outputRootOverride = null)
        {
            ImportContext context = new ImportContext
            {
                Source = source,
                Settings = settings
            };

            ImportReport report = context.Report;

            try
            {
                if (!PrepareContext(context, outputRootOverride))
                {
                    return report;
                }

                EditorUtility.DisplayProgressBar(ProgressTitle, "스프라이트 임포트 중...", 0.15f);
                if (!SpriteImportStep.Execute(context))
                {
                    Rollback(context);
                    return report;
                }

                EditorUtility.DisplayProgressBar(ProgressTitle, "Rule Tile 생성 중...", 0.5f);
                if (!RuleTileBuildStep.Execute(context))
                {
                    Rollback(context);
                    return report;
                }

                EditorUtility.DisplayProgressBar(ProgressTitle, "Tile Palette 생성 중...", 0.75f);
                TilePaletteBuildStep.Execute(context);

                EditorUtility.DisplayProgressBar(ProgressTitle, "씬 구성 중...", 0.9f);
                SceneSetupStep.Execute(context);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                if (settings.CreatePalette && settings.OpenPaletteWindowAfterImport && context.PalettePrefab != null)
                {
                    OpenTilePaletteWindow(context);
                }

                if (context.RuleTileAsset != null)
                {
                    EditorGUIUtility.PingObject(context.RuleTileAsset);
                }
            }
            catch (Exception e)
            {
                report.Error($"예기치 못한 오류: {e.Message}");
                Debug.LogException(e);
                Rollback(context);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return report;
        }

        /// <summary>출력 경로와 PPU 등 실행 전 파라미터를 확정한다.</summary>
        private static bool PrepareContext(ImportContext context, string outputRootOverride)
        {
            ImportReport report = context.Report;

            if (context.Source == null || !context.Source.IsValid)
            {
                report.Error("소스 폴더 검사에 실패했습니다.");
                if (context.Source != null)
                {
                    foreach (string error in context.Source.Errors)
                    {
                        report.Error(error);
                    }
                }

                return false;
            }

            report.WarnRange(context.Source.Warnings);

            string outputBase = outputRootOverride ?? context.Settings.OutputFolder;
            if (string.IsNullOrEmpty(outputBase))
            {
                report.Error("저장 폴더가 지정되지 않았습니다. 창에서 저장 폴더를 지정하세요.");
                return false;
            }

            outputBase = AssetPathUtility.Normalize(outputBase);
            if (!outputBase.StartsWith("Assets", StringComparison.OrdinalIgnoreCase))
            {
                report.Error($"저장 폴더는 프로젝트 내부(Assets/...) 여야 합니다: {outputBase}");
                return false;
            }

            context.TilesetName = AssetPathUtility.SanitizeFileName(context.Source.FolderName);
            context.OutputRoot = outputBase;

            context.SpritesFolder = AssetPathUtility.Combine(context.OutputRoot, context.Settings.SpritesSubFolder);
            context.TilesFolder = AssetPathUtility.Combine(context.OutputRoot, context.Settings.TilesSubFolder);
            context.PalettesFolder = AssetPathUtility.Combine(context.OutputRoot, context.Settings.PalettesSubFolder);

            context.PixelsPerUnit = context.Settings.PixelsPerUnit > 0
                ? context.Settings.PixelsPerUnit
                : TileMapMakerSettings.DefaultPixelsPerUnit;

            // 타일이 서로 겹치거나 틈이 생기지 않도록 Grid 셀 크기를 스프라이트의 유닛 크기와 맞춘다.
            int tilePixels = Mathf.Max(1, context.RuleTable.TilePixelSize);
            context.CellSize = tilePixels / (float)context.PixelsPerUnit;

            try
            {
                AssetPathUtility.EnsureFolderExists(context.OutputRoot);
            }
            catch (Exception e)
            {
                report.Error($"출력 폴더를 만들지 못했습니다: {e.Message}");
                return false;
            }

            report.Step($"출력 위치: {context.OutputRoot}");
            report.Step(
                $"PPU {context.PixelsPerUnit} / 타일 {tilePixels}px → Grid 셀 크기 {context.CellSize:0.####}");
            return true;
        }

        /// <summary>실패 시 이번 실행에서 새로 만든 애셋을 삭제한다.</summary>
        private static void Rollback(ImportContext context)
        {
            List<string> created = context.Report.CreatedAssetPaths;
            if (created.Count == 0)
            {
                return;
            }

            // 나중에 만든 것부터 지운다.
            for (int i = created.Count - 1; i >= 0; i--)
            {
                AssetDatabase.DeleteAsset(created[i]);
            }

            AssetDatabase.Refresh();
            context.Report.Step($"실패로 인해 생성된 애셋 {created.Count}개를 롤백했습니다.");
            created.Clear();
        }

        /// <summary>Tile Palette 창을 열고 생성한 팔레트를 선택 상태로 만든다.</summary>
        private static void OpenTilePaletteWindow(ImportContext context)
        {
            try
            {
                EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
                Selection.activeObject = context.PalettePrefab;
            }
            catch (Exception e)
            {
                context.Report.Warn($"Tile Palette 창을 열지 못했습니다: {e.Message}");
            }
        }
    }
}
