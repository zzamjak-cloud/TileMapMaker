using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 현재 씬에 Grid / Ground / Terrain Tilemap 을 구성한다.
    ///
    /// 구조
    ///   {Tileset} Grid  (Grid)
    ///     ├ Ground   : 베이스 타일로 바닥을 채우는 레이어 (sortingOrder 0)
    ///     └ Terrain  : Rule Tile 로 지형을 그리는 레이어 (sortingOrder 1)
    /// </summary>
    public static class SceneSetupStep
    {
        private const string GroundLayerName = "Ground";
        private const string TerrainLayerName = "Terrain";

        /// <summary>스텝 실행. 씬 구성 실패는 경고로 처리한다.</summary>
        public static bool Execute(ImportContext context)
        {
            if (!context.Settings.SetupScene)
            {
                return true;
            }

            if (context.RuleTileAsset == null)
            {
                context.Report.Warn("RuleTile 이 없어 씬 구성을 건너뜁니다.");
                return true;
            }

            GameObject root = new GameObject(context.TilesetName + " Grid");
            Undo.RegisterCreatedObjectUndo(root, "Create TileMapMaker Grid");

            Grid grid = Undo.AddComponent<Grid>(root);
            grid.cellSize = new Vector3(context.CellSize, context.CellSize, 0f);
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;

            CreateGroundLayer(root, context);
            CreateTerrainLayer(root, context);

            context.SceneGridRoot = root;
            Selection.activeGameObject = root;

            EditorSceneManager.MarkSceneDirty(root.scene);
            context.Report.Step($"씬 구성 완료: {root.name} ({GroundLayerName} / {TerrainLayerName})");
            return true;
        }

        /// <summary>베이스 타일로 채운 바닥 레이어를 만든다.</summary>
        private static void CreateGroundLayer(GameObject root, ImportContext context)
        {
            if (context.BaseTileAsset == null)
            {
                context.Report.Warn("베이스 Tile 이 없어 Ground 레이어를 만들지 않습니다.");
                return;
            }

            GameObject go = CreateTilemapLayer(root, GroundLayerName, 0);
            Tilemap tilemap = go.GetComponent<Tilemap>();

            int width = Mathf.Max(0, context.Settings.GroundFillWidth);
            int height = Mathf.Max(0, context.Settings.GroundFillHeight);
            if (width == 0 || height == 0)
            {
                return;
            }

            // 원점을 중심으로 배치한다.
            BoundsInt area = new BoundsInt(-width / 2, -height / 2, 0, width, height, 1);

            TileBase[] tiles = new TileBase[width * height];
            for (int i = 0; i < tiles.Length; i++)
            {
                tiles[i] = context.BaseTileAsset;
            }

            tilemap.SetTilesBlock(area, tiles);
            tilemap.CompressBounds();
        }

        /// <summary>Rule Tile 을 칠할 지형 레이어를 만든다.</summary>
        private static void CreateTerrainLayer(GameObject root, ImportContext context)
        {
            GameObject go = CreateTilemapLayer(root, TerrainLayerName, 1);

            if (!context.Settings.AddCompositeCollider)
            {
                return;
            }

            if (context.Settings.ColliderType == Tile.ColliderType.None)
            {
                context.Report.Warn(
                    "콜라이더 옵션이 켜져 있지만 RuleTile 의 Collider Type 이 None 입니다. " +
                    "Sprite 또는 Grid 로 설정해야 콜라이더가 생성됩니다.");
            }

            TilemapCollider2D tilemapCollider = Undo.AddComponent<TilemapCollider2D>(go);
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;

            Rigidbody2D body = Undo.AddComponent<Rigidbody2D>(go);
            body.bodyType = RigidbodyType2D.Static;

            Undo.AddComponent<CompositeCollider2D>(go);

            context.Report.Step($"{TerrainLayerName} 레이어에 CompositeCollider2D 를 추가했습니다.");
        }

        /// <summary>Tilemap + TilemapRenderer 를 가진 자식 오브젝트를 만든다.</summary>
        private static GameObject CreateTilemapLayer(GameObject root, string name, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Create TileMapMaker Layer");
            Undo.SetTransformParent(go.transform, root.transform, "Parent TileMapMaker Layer");
            go.transform.localPosition = Vector3.zero;

            Undo.AddComponent<Tilemap>(go);
            TilemapRenderer renderer = Undo.AddComponent<TilemapRenderer>(go);
            renderer.sortingOrder = sortingOrder;

            return go;
        }
    }
}
