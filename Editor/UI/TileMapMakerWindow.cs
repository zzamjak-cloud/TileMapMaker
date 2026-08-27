using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// CAT/TileMapMaker 메인 창.
    /// 소스 폴더와 리소스 저장 폴더를 등록해 두고 필요할 때 바꿔가며 사용할 수 있다.
    /// </summary>
    public sealed class TileMapMakerWindow : EditorWindow
    {
        private const string WindowTitle = "TileMapMaker";

        private Vector2 _scroll;

        private bool _sourceFoldout = true;
        private bool _outputFoldout = true;
        private bool _optionFoldout = true;
        private bool _resultFoldout = true;

        private TilesetSourceInfo _scannedSource;
        private string _scannedPath;
        private string _resultSummary;
        private bool _resultHasError;

        /// <summary>창을 연다.</summary>
        public static TileMapMakerWindow Open()
        {
            TileMapMakerWindow window = GetWindow<TileMapMakerWindow>(false, WindowTitle, true);
            window.minSize = new Vector2(460f, 520f);
            window.Show();
            return window;
        }

        private void OnEnable()
        {
            titleContent = new GUIContent(WindowTitle);
            RescanIfNeeded(true);
        }

        private void OnGUI()
        {
            TileMapMakerSettings settings = TileMapMakerSettings.instance;

            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            DrawHeader();
            EditorGUILayout.Space(4f);

            EditorGUI.BeginChangeCheck();

            DrawSourceSection(settings);
            EditorGUILayout.Space(6f);

            DrawOutputSection(settings);
            EditorGUILayout.Space(6f);

            DrawOptionSection(settings);
            EditorGUILayout.Space(6f);

            if (EditorGUI.EndChangeCheck())
            {
                settings.Persist();
            }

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
                "StyleStudio 타일셋 폴더를 선택하면 스프라이트 · Rule Tile · Tile Palette · 씬 구성을 자동으로 처리합니다.",
                EditorStyles.wordWrappedMiniLabel);
        }

        // ── 소스 폴더 ───────────────────────────────────────────────

        private void DrawSourceSection(TileMapMakerSettings settings)
        {
            _sourceFoldout = DrawSectionFoldout(_sourceFoldout, "1. 소스 폴더 (StyleStudio 출력)");
            if (!_sourceFoldout)
            {
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawFolderList(settings.SourceFolders, ref settings.SelectedSourceIndex, false);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("+ 소스 폴더 등록", GUILayout.Height(22f)))
                    {
                        AddSourceFolder(settings);
                    }

                    using (new EditorGUI.DisabledScope(settings.GetSelectedSourcePath() == null))
                    {
                        if (GUILayout.Button("탐색기에서 열기", GUILayout.Width(110f), GUILayout.Height(22f)))
                        {
                            EditorUtility.RevealInFinder(settings.GetSelectedSourcePath());
                        }

                        if (GUILayout.Button("다시 검사", GUILayout.Width(80f), GUILayout.Height(22f)))
                        {
                            RescanIfNeeded(true);
                        }
                    }
                }
            }

            RescanIfNeeded(false);
        }

        private void AddSourceFolder(TileMapMakerSettings settings)
        {
            string picked = EditorUtility.OpenFolderPanel("StyleStudio 타일셋 폴더 선택", GetInitialSourceDirectory(settings), string.Empty);
            if (string.IsNullOrEmpty(picked))
            {
                return;
            }

            string normalized = AssetPathUtility.Normalize(picked);
            string label = new DirectoryInfo(normalized).Name;

            settings.SelectedSourceIndex = TileMapMakerSettings.AddFolder(settings.SourceFolders, label, normalized);
            settings.Persist();
            RescanIfNeeded(true);
        }

        private static string GetInitialSourceDirectory(TileMapMakerSettings settings)
        {
            string selected = settings.GetSelectedSourcePath();
            if (!string.IsNullOrEmpty(selected) && Directory.Exists(selected))
            {
                return selected;
            }

            return string.Empty;
        }

        // ── 저장 폴더 ───────────────────────────────────────────────

        private void DrawOutputSection(TileMapMakerSettings settings)
        {
            _outputFoldout = DrawSectionFoldout(_outputFoldout, "2. 리소스 저장 폴더 (프로젝트 내)");
            if (!_outputFoldout)
            {
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawFolderList(settings.OutputFolders, ref settings.SelectedOutputIndex, true);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("+ 저장 폴더 등록", GUILayout.Height(22f)))
                    {
                        AddOutputFolderFromPanel(settings);
                    }

                    if (GUILayout.Button("Project 창 선택 폴더 등록", GUILayout.Height(22f)))
                    {
                        AddOutputFolderFromSelection(settings);
                    }
                }

                EditorGUILayout.Space(4f);

                settings.GroupByTilesetName = EditorGUILayout.ToggleLeft(
                    new GUIContent("타일셋 폴더명으로 한 단계 더 묶기",
                        "켜면 <저장 폴더>/<타일셋 폴더명>/ 아래에 생성합니다."),
                    settings.GroupByTilesetName);

                settings.SpritesSubFolder = EditorGUILayout.TextField("스프라이트 하위 폴더", settings.SpritesSubFolder);
                settings.TilesSubFolder = EditorGUILayout.TextField("타일 애셋 하위 폴더", settings.TilesSubFolder);
                settings.PalettesSubFolder = EditorGUILayout.TextField("팔레트 하위 폴더", settings.PalettesSubFolder);

                EditorGUILayout.Space(2f);
                EditorGUILayout.LabelField("생성 경로 미리보기", BuildOutputPreview(settings), EditorStyles.wordWrappedMiniLabel);
            }
        }

        private void AddOutputFolderFromPanel(TileMapMakerSettings settings)
        {
            string picked = EditorUtility.OpenFolderPanel("리소스 저장 폴더 선택", Application.dataPath, string.Empty);
            if (string.IsNullOrEmpty(picked))
            {
                return;
            }

            string relative = AssetPathUtility.ToProjectRelativePath(picked);
            if (relative == null)
            {
                EditorUtility.DisplayDialog(WindowTitle,
                    "저장 폴더는 현재 프로젝트의 Assets 폴더 안에 있어야 합니다.", "확인");
                return;
            }

            RegisterOutputFolder(settings, relative);
        }

        private void AddOutputFolderFromSelection(TileMapMakerSettings settings)
        {
            string path = GetSelectedProjectFolder();
            if (path == null)
            {
                EditorUtility.DisplayDialog(WindowTitle,
                    "Project 창에서 폴더를 하나 선택한 뒤 다시 눌러 주세요.", "확인");
                return;
            }

            RegisterOutputFolder(settings, path);
        }

        private void RegisterOutputFolder(TileMapMakerSettings settings, string projectRelativePath)
        {
            string label = Path.GetFileName(projectRelativePath);
            settings.SelectedOutputIndex = TileMapMakerSettings.AddFolder(settings.OutputFolders, label, projectRelativePath);
            settings.Persist();
        }

        /// <summary>Project 창에서 선택된 폴더의 프로젝트 상대 경로. 없으면 null.</summary>
        private static string GetSelectedProjectFolder()
        {
            foreach (Object obj in Selection.GetFiltered<Object>(SelectionMode.Assets))
            {
                string path = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
                {
                    return path;
                }
            }

            return null;
        }

        private static string BuildOutputPreview(TileMapMakerSettings settings)
        {
            string root = settings.GetSelectedOutputPath();
            if (string.IsNullOrEmpty(root))
            {
                return "(저장 폴더를 등록하고 선택하세요)";
            }

            string tilesetName = settings.GroupByTilesetName ? "<타일셋명>" : null;
            string full = AssetPathUtility.Combine(root, tilesetName);

            return
                AssetPathUtility.Combine(full, settings.SpritesSubFolder) + "/\n" +
                AssetPathUtility.Combine(full, settings.TilesSubFolder) + "/\n" +
                AssetPathUtility.Combine(full, settings.PalettesSubFolder) + "/";
        }

        // ── 폴더 리스트 공통 UI ─────────────────────────────────────

        /// <summary>등록된 폴더 목록을 라디오 선택 + 라벨 편집 + 삭제 형태로 그린다.</summary>
        private void DrawFolderList(List<FolderEntry> entries, ref int selectedIndex, bool projectRelative)
        {
            if (entries.Count == 0)
            {
                EditorGUILayout.LabelField("등록된 폴더가 없습니다.", EditorStyles.miniLabel);
                return;
            }

            int removeIndex = -1;

            for (int i = 0; i < entries.Count; i++)
            {
                FolderEntry entry = entries[i];
                bool exists = projectRelative
                    ? AssetDatabase.IsValidFolder(entry.Path)
                    : Directory.Exists(entry.Path);

                using (new EditorGUILayout.HorizontalScope())
                {
                    bool isSelected = selectedIndex == i;
                    bool nowSelected = GUILayout.Toggle(isSelected, GUIContent.none, EditorStyles.radioButton, GUILayout.Width(18f));
                    if (nowSelected && !isSelected)
                    {
                        selectedIndex = i;
                    }

                    entry.Label = EditorGUILayout.TextField(entry.Label, GUILayout.Width(120f));

                    Color previous = GUI.color;
                    if (!exists)
                    {
                        GUI.color = new Color(1f, 0.6f, 0.6f);
                    }

                    EditorGUILayout.LabelField(
                        new GUIContent(entry.Path, exists ? entry.Path : entry.Path + "  (경로를 찾을 수 없음)"),
                        EditorStyles.miniLabel);
                    GUI.color = previous;

                    if (GUILayout.Button("X", GUILayout.Width(22f)))
                    {
                        removeIndex = i;
                    }
                }
            }

            if (removeIndex >= 0)
            {
                entries.RemoveAt(removeIndex);

                if (selectedIndex == removeIndex)
                {
                    selectedIndex = entries.Count > 0 ? 0 : -1;
                }
                else if (selectedIndex > removeIndex)
                {
                    selectedIndex--;
                }
            }
        }

        // ── 옵션 ────────────────────────────────────────────────────

        private void DrawOptionSection(TileMapMakerSettings settings)
        {
            _optionFoldout = DrawSectionFoldout(_optionFoldout, "3. 임포트 옵션");
            if (!_optionFoldout)
            {
                return;
            }

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                settings.PixelsPerUnit = EditorGUILayout.IntField(
                    new GUIContent("Pixels Per Unit", "0 이면 IMPORT_GUIDE.txt 의 권장값을 사용합니다."),
                    settings.PixelsPerUnit);
                settings.PixelsPerUnit = Mathf.Max(0, settings.PixelsPerUnit);

                settings.TextureFilterMode = (FilterMode)EditorGUILayout.EnumPopup("Filter Mode", settings.TextureFilterMode);
                settings.UncompressedTextures = EditorGUILayout.ToggleLeft(
                    new GUIContent("텍스처 압축 없이 임포트", "손맵 스타일 품질을 우선합니다."),
                    settings.UncompressedTextures);

                settings.UseTileSheet = EditorGUILayout.ToggleLeft(
                    new GUIContent("tilesheet.png 슬라이싱 사용", "끄면 tiles 폴더의 개별 PNG 를 사용합니다(권장)."),
                    settings.UseTileSheet);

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

        // ── 검증 / 실행 / 결과 ──────────────────────────────────────

        private void DrawValidationBox()
        {
            if (_scannedSource == null)
            {
                EditorGUILayout.HelpBox("소스 폴더를 등록하고 선택하세요.", MessageType.Info);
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
                    "경고 " + _scannedSource.Warnings.Count + "건\n" +
                    string.Join("\n", _scannedSource.Warnings), MessageType.Warning);
            }
        }

        private void DrawImportButton(TileMapMakerSettings settings)
        {
            bool ready = _scannedSource != null &&
                         _scannedSource.IsValid &&
                         !string.IsNullOrEmpty(settings.GetSelectedOutputPath());

            using (new EditorGUI.DisabledScope(!ready))
            {
                if (GUILayout.Button("타일맵 자동 구성 실행", GUILayout.Height(34f)))
                {
                    RunImport(settings);
                }
            }

            if (!ready)
            {
                EditorGUILayout.LabelField("소스 폴더와 저장 폴더를 모두 선택해야 실행할 수 있습니다.", EditorStyles.miniLabel);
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

            _resultFoldout = DrawSectionFoldout(_resultFoldout, "4. 실행 결과");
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

        private static bool DrawSectionFoldout(bool value, string label)
        {
            return EditorGUILayout.Foldout(value, label, true, EditorStyles.foldoutHeader);
        }

        /// <summary>선택된 소스 폴더가 바뀌었으면 다시 검사한다.</summary>
        private void RescanIfNeeded(bool force)
        {
            string path = TileMapMakerSettings.instance.GetSelectedSourcePath();

            if (!force && path == _scannedPath)
            {
                return;
            }

            _scannedPath = path;
            _scannedSource = string.IsNullOrEmpty(path) ? null : TilesetSourceScanner.Scan(path);
        }
    }
}
