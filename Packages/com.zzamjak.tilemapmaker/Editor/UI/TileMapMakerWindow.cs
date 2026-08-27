using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// CAT/TileMapMaker 메인 창.
    /// 소스 폴더와 저장 폴더를 드래그 앤 드롭 또는 폴더 선택 버튼으로 지정한다.
    /// </summary>
    public sealed class TileMapMakerWindow : EditorWindow
    {
        private const string WindowTitle = "TileMapMaker";

        private Vector2 _scroll;

        private bool _optionFoldout = true;
        private bool _resultFoldout = true;

        private TilesetSourceInfo _scannedSource;
        private string _scannedPath;
        private string _sourceError;
        private string _outputError;
        private string _resultSummary;
        private bool _resultHasError;

        /// <summary>창을 연다.</summary>
        public static TileMapMakerWindow Open()
        {
            TileMapMakerWindow window = GetWindow<TileMapMakerWindow>(false, WindowTitle, true);
            window.minSize = new Vector2(480f, 460f);
            window.Show();
            return window;
        }

        private void OnEnable()
        {
            titleContent = new GUIContent(WindowTitle);
            TileMapMakerSettings.instance.Normalize();
            Rescan(true);
        }

        private void OnGUI()
        {
            TileMapMakerSettings settings = TileMapMakerSettings.instance;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            DrawHeader();
            EditorGUILayout.Space(6f);

            EditorGUI.BeginChangeCheck();

            DrawFolderSection(settings);
            EditorGUILayout.Space(6f);

            DrawOptionSection(settings);

            if (EditorGUI.EndChangeCheck())
            {
                settings.Persist();
                Rescan(false);
            }

            EditorGUILayout.Space(6f);
            DrawValidationBox();

            EditorGUILayout.Space(6f);
            DrawImportButton(settings);

            EditorGUILayout.Space(6f);
            DrawResultSection();

            EditorGUILayout.EndScrollView();
        }

        // ── 헤더 ────────────────────────────────────────────────────

        private void DrawHeader()
        {
            EditorGUILayout.LabelField("CAT TileMapMaker", EditorStyles.boldLabel);
            EditorGUILayout.LabelField(
                "StyleStudio 타일셋 폴더를 지정하면 스프라이트 · Rule Tile · Tile Palette · 씬 구성을 자동으로 처리합니다.",
                EditorStyles.wordWrappedMiniLabel);
        }

        // ── 폴더 ────────────────────────────────────────────────────

        private void DrawFolderSection(TileMapMakerSettings settings)
        {
            EditorGUILayout.LabelField("폴더", EditorStyles.boldLabel);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                settings.SourceFolder = FolderPathField.Draw(
                    "소스 폴더",
                    settings.SourceFolder,
                    false,
                    "StyleStudio 타일셋 폴더 선택",
                    out _sourceError);

                if (_sourceError != null)
                {
                    EditorGUILayout.HelpBox(_sourceError, MessageType.Error);
                }

                EditorGUILayout.Space(2f);

                settings.OutputFolder = FolderPathField.Draw(
                    "저장 폴더",
                    settings.OutputFolder,
                    true,
                    "리소스 저장 폴더 선택",
                    out _outputError);

                if (_outputError != null)
                {
                    EditorGUILayout.HelpBox(_outputError, MessageType.Error);
                }

                EditorGUILayout.Space(4f);

                settings.SpritesSubFolder = EditorGUILayout.TextField("스프라이트 하위 폴더", settings.SpritesSubFolder);
                settings.TilesSubFolder = EditorGUILayout.TextField("타일 애셋 하위 폴더", settings.TilesSubFolder);
                settings.PalettesSubFolder = EditorGUILayout.TextField("팔레트 하위 폴더", settings.PalettesSubFolder);

                EditorGUILayout.Space(2f);
                EditorGUILayout.LabelField("생성 경로", BuildOutputPreview(settings), EditorStyles.wordWrappedMiniLabel);
            }
        }

        private static string BuildOutputPreview(TileMapMakerSettings settings)
        {
            if (string.IsNullOrEmpty(settings.OutputFolder))
            {
                return "(저장 폴더를 지정하세요)";
            }

            return
                AssetPathUtility.Combine(settings.OutputFolder, settings.SpritesSubFolder) + "/\n" +
                AssetPathUtility.Combine(settings.OutputFolder, settings.TilesSubFolder) + "/\n" +
                AssetPathUtility.Combine(settings.OutputFolder, settings.PalettesSubFolder) + "/";
        }

        // ── 옵션 ────────────────────────────────────────────────────

        private void DrawOptionSection(TileMapMakerSettings settings)
        {
            _optionFoldout = EditorGUILayout.Foldout(_optionFoldout, "임포트 옵션", true, EditorStyles.foldoutHeader);
            if (!_optionFoldout)
            {
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                settings.PixelsPerUnit = Mathf.Max(1, EditorGUILayout.IntField(
                    new GUIContent("Pixels Per Unit", "스프라이트 1유닛에 해당하는 픽셀 수."),
                    settings.PixelsPerUnit));

                EditorGUILayout.LabelField(" ", BuildCellSizeHint(settings), EditorStyles.miniLabel);

                settings.TextureFilterMode = (FilterMode)EditorGUILayout.EnumPopup("Filter Mode", settings.TextureFilterMode);
                settings.UncompressedTextures = EditorGUILayout.ToggleLeft(
                    new GUIContent("텍스처 압축 없이 임포트", "손맵 스타일 품질을 우선합니다."),
                    settings.UncompressedTextures);

                EditorGUILayout.Space(4f);

                settings.ColliderType = (Tile.ColliderType)EditorGUILayout.EnumPopup(
                    new GUIContent("Rule Tile Collider", "충돌이 필요하면 Sprite 또는 Grid 로 설정하세요."),
                    settings.ColliderType);

                settings.CreatePalette = EditorGUILayout.ToggleLeft("Tile Palette 생성", settings.CreatePalette);

                using (new EditorGUI.DisabledScope(!settings.CreatePalette))
                {
                    settings.OpenPaletteWindowAfterImport = EditorGUILayout.ToggleLeft(
                        "완료 후 Tile Palette 창 열기", settings.OpenPaletteWindowAfterImport);
                }

                EditorGUILayout.Space(4f);

                settings.SetupScene = EditorGUILayout.ToggleLeft("씬에 Grid / Tilemap 구성", settings.SetupScene);

                using (new EditorGUI.DisabledScope(!settings.SetupScene))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.PrefixLabel("Ground 채움 크기");
                        settings.GroundFillWidth = Mathf.Max(0, EditorGUILayout.IntField(settings.GroundFillWidth));
                        EditorGUILayout.LabelField("x", GUILayout.Width(12f));
                        settings.GroundFillHeight = Mathf.Max(0, EditorGUILayout.IntField(settings.GroundFillHeight));
                    }

                    settings.AddCompositeCollider = EditorGUILayout.ToggleLeft(
                        "Terrain 에 CompositeCollider2D 추가", settings.AddCompositeCollider);
                }
            }
        }

        /// <summary>PPU 에 따라 결정되는 Grid 셀 크기를 안내한다.</summary>
        private string BuildCellSizeHint(TileMapMakerSettings settings)
        {
            int tilePixels = _scannedSource?.RuleTable?.TilePixelSize ?? 128;
            float cell = tilePixels / (float)Mathf.Max(1, settings.PixelsPerUnit);

            string suffix = Mathf.Approximately(cell, 1f)
                ? "  (타일 1개 = 1유닛)"
                : "  (타일 크기에 맞춰 Grid 셀도 이 값으로 설정됩니다)";

            return $"→ Grid 셀 크기 {cell:0.####} x {cell:0.####} 유닛 = 타일 {tilePixels}px ÷ PPU {settings.PixelsPerUnit}{suffix}";
        }

        // ── 검증 / 실행 / 결과 ──────────────────────────────────────

        private void DrawValidationBox()
        {
            if (_scannedSource == null)
            {
                EditorGUILayout.HelpBox("소스 폴더를 지정하세요.", MessageType.Info);
                return;
            }

            string summary = TilesetSourceScanner.BuildSummary(_scannedSource);

            if (!_scannedSource.IsValid)
            {
                EditorGUILayout.HelpBox(summary, MessageType.Error);
                return;
            }

            EditorGUILayout.HelpBox(summary, MessageType.Info);

            if (_scannedSource.Warnings.Count > 0)
            {
                EditorGUILayout.HelpBox(
                    $"경고 {_scannedSource.Warnings.Count}건\n" +
                    string.Join("\n", _scannedSource.Warnings), MessageType.Warning);
            }
        }

        private void DrawImportButton(TileMapMakerSettings settings)
        {
            bool ready = _scannedSource != null &&
                         _scannedSource.IsValid &&
                         _sourceError == null &&
                         _outputError == null &&
                         !string.IsNullOrEmpty(settings.OutputFolder);

            using (new EditorGUI.DisabledScope(!ready))
            {
                if (GUILayout.Button("타일맵 자동 구성 실행", GUILayout.Height(34f)))
                {
                    RunImport(settings);
                }
            }

            if (!ready)
            {
                EditorGUILayout.LabelField("소스 폴더와 저장 폴더를 모두 지정해야 실행할 수 있습니다.", EditorStyles.miniLabel);
            }
        }

        private void RunImport(TileMapMakerSettings settings)
        {
            ImportReport report = TileMapMakerPipeline.Run(_scannedSource, settings);
            report.LogToConsole();

            _resultSummary = report.BuildSummary();
            _resultHasError = report.HasErrors;
            _resultFoldout = true;

            Repaint();
        }

        private void DrawResultSection()
        {
            if (string.IsNullOrEmpty(_resultSummary))
            {
                return;
            }

            _resultFoldout = EditorGUILayout.Foldout(_resultFoldout, "실행 결과", true, EditorStyles.foldoutHeader);
            if (!_resultFoldout)
            {
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.HelpBox(_resultSummary, _resultHasError ? MessageType.Error : MessageType.Info);

                if (GUILayout.Button("결과 지우기"))
                {
                    _resultSummary = null;
                }
            }
        }

        // ── 내부 ────────────────────────────────────────────────────

        /// <summary>소스 폴더가 바뀌었으면 다시 검사한다.</summary>
        private void Rescan(bool force)
        {
            string path = TileMapMakerSettings.instance.SourceFolder;

            if (!force && path == _scannedPath)
            {
                return;
            }

            _scannedPath = path;
            _scannedSource = string.IsNullOrEmpty(path) ? null : TilesetSourceScanner.Scan(path);
        }
    }
}
