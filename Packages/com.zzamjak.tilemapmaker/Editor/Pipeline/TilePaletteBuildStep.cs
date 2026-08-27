using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// Tile Palette 프리팹을 생성한다.
    ///
    /// 유니티의 팔레트 애셋은 "Grid + Tilemap 프리팹" 이며,
    /// 그 프리팹의 서브 애셋으로 GridPalette 설정 오브젝트가 붙어 있는 구조다.
    /// GridPaletteUtility 는 버전에 따라 internal 이므로 동일한 구조를 직접 만든다.
    /// </summary>
    public static class TilePaletteBuildStep
    {
        private const string PaletteSettingsName = "Palette Settings";

        /// <summary>스텝 실행. 팔레트 생성에 실패해도 전체 임포트를 중단하지 않는다.</summary>
        public static bool Execute(ImportContext context)
        {
            if (!context.Settings.CreatePalette)
            {
                return true;
            }

            if (context.RuleTileAsset == null)
            {
                context.Report.Warn("RuleTile 이 없어 팔레트 생성을 건너뜁니다.");
                return true;
            }

            AssetPathUtility.EnsureFolderExists(context.PalettesFolder);

            string assetPath = AssetDatabase.GenerateUniqueAssetPath(
                AssetPathUtility.Combine(context.PalettesFolder, context.TilesetName + "_Palette.prefab"));

            GameObject root = null;
            try
            {
                root = BuildPaletteHierarchy(context);

                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, assetPath);
                if (prefab == null)
                {
                    context.Report.Warn($"팔레트 프리팹 저장에 실패했습니다: {assetPath}");
                    return true;
                }

                AttachGridPaletteSettings(prefab, assetPath, context);

                context.PalettePrefab = prefab;
                context.Report.TrackCreated(assetPath);
                context.Report.Step($"Tile Palette 생성: {assetPath}");
            }
            catch (Exception e)
            {
                // 팔레트는 부가 산출물이므로 실패해도 나머지 결과는 살린다.
                context.Report.Warn($"팔레트 생성 중 예외가 발생했습니다: {e.Message}");
            }
            finally
            {
                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            return true;
        }

        /// <summary>팔레트 프리팹으로 저장할 임시 하이라키를 만든다.</summary>
        private static GameObject BuildPaletteHierarchy(ImportContext context)
        {
            GameObject root = new GameObject(context.TilesetName + "_Palette");

            Grid grid = root.AddComponent<Grid>();
            grid.cellSize = new Vector3(context.CellSize, context.CellSize, 0f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;

            GameObject layer = new GameObject("Layer1");
            layer.transform.SetParent(root.transform, false);

            Tilemap tilemap = layer.AddComponent<Tilemap>();
            layer.AddComponent<TilemapRenderer>();

            // 팔레트에는 개별 타일이 아니라 베이스 Tile 과 Rule Tile 만 등록한다.
            int x = 0;
            if (context.BaseTileAsset != null)
            {
                tilemap.SetTile(new Vector3Int(x++, 0, 0), context.BaseTileAsset);
            }

            tilemap.SetTile(new Vector3Int(x, 0, 0), context.RuleTileAsset);
            tilemap.CompressBounds();

            return root;
        }

        /// <summary>프리팹에 GridPalette 설정을 서브 애셋으로 붙인다.</summary>
        private static void AttachGridPaletteSettings(GameObject prefab, string assetPath, ImportContext context)
        {
            // 이미 붙어 있으면 중복 생성하지 않는다.
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(assetPath))
            {
                if (asset is GridPalette)
                {
                    return;
                }
            }

            GridPalette palette = ScriptableObject.CreateInstance<GridPalette>();
            palette.name = PaletteSettingsName;

            // cellSizing 은 기본값 0 이 곧 Automatic 이라 별도로 지정하지 않는다.
            // (열거형 타입 경로가 유니티 버전에 따라 달라 하드 참조를 피한다)

            AssetDatabase.AddObjectToAsset(palette, prefab);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }
    }
}
