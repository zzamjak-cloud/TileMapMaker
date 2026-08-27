using UnityEditor;
using UnityEngine;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 상단 메뉴 CAT/TileMapMaker 항목 모음.
    /// </summary>
    public static class TileMapMakerMenu
    {
        private const string Root = "CAT/TileMapMaker/";
        private const string DialogTitle = "CAT TileMapMaker";

        /// <summary>메인 창을 연다.</summary>
        [MenuItem(Root + "Tilemap Importer", false, 0)]
        public static void OpenImporterWindow()
        {
            TileMapMakerWindow.Open();
        }

        /// <summary>유니티 기본 Tile Palette 창을 연다.</summary>
        [MenuItem(Root + "Open Tile Palette", false, 20)]
        public static void OpenTilePalette()
        {
            EditorApplication.ExecuteMenuItem("Window/2D/Tile Palette");
        }

        /// <summary>선택된 소스 폴더를 다시 검사해 결과를 콘솔에 출력한다.</summary>
        [MenuItem(Root + "Validate Selected Source Folder", false, 21)]
        public static void ValidateSelectedSource()
        {
            string path = TileMapMakerSettings.instance.GetSelectedSourcePath();

            if (string.IsNullOrEmpty(path))
            {
                EditorUtility.DisplayDialog(DialogTitle,
                    "선택된 소스 폴더가 없습니다. TileMapMaker 창에서 폴더를 등록하고 선택하세요.", "확인");
                return;
            }

            TilesetSourceInfo info = TilesetSourceScanner.Scan(path);
            string summary = "[CAT/TileMapMaker] 소스 폴더 검사\n" + TilesetSourceScanner.BuildSummary(info);

            if (!info.IsValid)
            {
                Debug.LogError(summary);
            }
            else if (info.Warnings.Count > 0)
            {
                Debug.LogWarning(summary + "\n\n경고:\n  ! " + string.Join("\n  ! ", info.Warnings));
            }
            else
            {
                Debug.Log(summary);
            }
        }

        /// <summary>등록된 폴더를 포함해 모든 설정을 초기화한다.</summary>
        [MenuItem(Root + "Reset Settings", false, 40)]
        public static void ResetSettings()
        {
            bool confirmed = EditorUtility.DisplayDialog(DialogTitle,
                "등록된 폴더를 포함한 모든 TileMapMaker 설정을 초기화합니다. 계속할까요?",
                "초기화", "취소");

            if (!confirmed)
            {
                return;
            }

            TileMapMakerSettings.instance.ResetToDefaults();

            if (EditorWindow.HasOpenInstances<TileMapMakerWindow>())
            {
                EditorWindow.GetWindow<TileMapMakerWindow>().Repaint();
            }

            Debug.Log("[CAT/TileMapMaker] 설정을 초기화했습니다.");
        }

        /// <summary>패키지 정보를 표시한다.</summary>
        [MenuItem(Root + "About", false, 60)]
        public static void About()
        {
            EditorUtility.DisplayDialog(DialogTitle,
                "CAT TileMapMaker\n" +
                "com.zzamjak.tilemapmaker\n\n" +
                "StyleStudio 타일셋을 Unity 타일맵으로 자동 구성합니다.\n" +
                "https://github.com/zzamjak-cloud/TileMapMaker",
                "확인");
        }
    }
}
