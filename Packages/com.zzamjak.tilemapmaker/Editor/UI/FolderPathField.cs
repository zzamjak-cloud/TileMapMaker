using System.IO;
using UnityEditor;
using UnityEngine;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 폴더 경로 입력 필드.
    ///
    /// 세 가지 방법으로 값을 넣을 수 있다.
    ///   1) 탐색기 / Project 창에서 폴더를 필드 위로 드래그 앤 드롭
    ///   2) 필드 우측 폴더 아이콘 버튼 → 폴더 선택 다이얼로그
    ///   3) 경로 직접 타이핑 / 붙여넣기
    /// </summary>
    public static class FolderPathField
    {
        private const float ButtonWidth = 24f;

        /// <summary>
        /// 폴더 경로 필드를 그린다.
        /// </summary>
        /// <param name="label">라벨.</param>
        /// <param name="value">현재 경로.</param>
        /// <param name="projectRelative">
        /// true 면 프로젝트 내부("Assets/...") 경로만 허용하고 상대 경로로 변환한다.
        /// false 면 절대 경로를 그대로 사용한다.
        /// </param>
        /// <param name="dialogTitle">폴더 선택 다이얼로그 제목.</param>
        /// <param name="error">경로가 유효하지 않을 때의 사유. 없으면 null.</param>
        /// <returns>변경된 경로. 변경이 없으면 입력값과 동일.</returns>
        public static string Draw(string label, string value, bool projectRelative, string dialogTitle, out string error)
        {
            value = value ?? string.Empty;

            Rect line = EditorGUILayout.GetControlRect();
            Rect labelRect = new Rect(line.x, line.y, EditorGUIUtility.labelWidth, line.height);
            Rect fieldRect = new Rect(
                line.x + EditorGUIUtility.labelWidth,
                line.y,
                line.width - EditorGUIUtility.labelWidth - ButtonWidth - 2f,
                line.height);
            Rect buttonRect = new Rect(line.xMax - ButtonWidth, line.y, ButtonWidth, line.height);

            EditorGUI.LabelField(labelRect, label);

            string result = value;

            // 1) 드래그 앤 드롭
            if (TryHandleDragAndDrop(fieldRect, projectRelative, out string dropped, out string dropError))
            {
                result = dropped;
            }

            // 3) 직접 입력
            string typed = EditorGUI.TextField(fieldRect, result);
            if (typed != result)
            {
                result = typed.Trim().Trim('"');
            }

            // 2) 폴더 선택 다이얼로그
            if (GUI.Button(buttonRect, GetPickerIcon(), EditorStyles.miniButton))
            {
                string startPath = GetDialogStartPath(result, projectRelative);
                string picked = EditorUtility.OpenFolderPanel(dialogTitle, startPath, string.Empty);

                if (!string.IsNullOrEmpty(picked))
                {
                    if (TryNormalize(picked, projectRelative, out string normalized, out string pickError))
                    {
                        result = normalized;
                    }
                    else
                    {
                        EditorUtility.DisplayDialog("CAT TileMapMaker", pickError, "확인");
                    }
                }

                GUI.FocusControl(null);
            }

            // 드롭 실패 사유가 있으면 우선 노출한다.
            error = dropError ?? Validate(result, projectRelative);

            // 힌트 줄
            if (string.IsNullOrEmpty(result))
            {
                Rect hint = EditorGUILayout.GetControlRect();
                hint.x += EditorGUIUtility.labelWidth;
                hint.width -= EditorGUIUtility.labelWidth;
                EditorGUI.LabelField(hint, "폴더를 이 칸으로 드래그하거나 우측 버튼으로 선택하세요.", EditorStyles.miniLabel);
            }

            return result;
        }

        /// <summary>필드 영역으로의 드래그 앤 드롭을 처리한다.</summary>
        private static bool TryHandleDragAndDrop(Rect fieldRect, bool projectRelative, out string result, out string error)
        {
            result = null;
            error = null;

            Event evt = Event.current;
            if (evt == null || !fieldRect.Contains(evt.mousePosition))
            {
                return false;
            }

            if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform)
            {
                return false;
            }

            string candidate = ExtractFolderPath();
            if (candidate == null)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Rejected;
                return false;
            }

            bool ok = TryNormalize(candidate, projectRelative, out string normalized, out string normalizeError);

            DragAndDrop.visualMode = ok ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;

            if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                evt.Use();

                if (ok)
                {
                    result = normalized;
                    GUI.FocusControl(null);
                    return true;
                }

                error = normalizeError;
                return false;
            }

            evt.Use();
            return false;
        }

        /// <summary>
        /// 드래그 중인 대상에서 폴더 경로를 뽑아낸다.
        /// 탐색기 드래그(paths)와 Project 창 드래그(objectReferences) 모두 지원한다.
        /// 파일을 떨어뜨린 경우에는 그 파일이 든 폴더를 사용한다.
        /// </summary>
        private static string ExtractFolderPath()
        {
            // Project 창에서 끌어온 폴더 애셋
            Object[] references = DragAndDrop.objectReferences;
            if (references != null)
            {
                foreach (Object reference in references)
                {
                    string assetPath = AssetDatabase.GetAssetPath(reference);
                    if (string.IsNullOrEmpty(assetPath))
                    {
                        continue;
                    }

                    if (AssetDatabase.IsValidFolder(assetPath))
                    {
                        return assetPath;
                    }

                    // 폴더가 아니면 부모 폴더로 대체
                    string parent = Path.GetDirectoryName(assetPath);
                    if (!string.IsNullOrEmpty(parent))
                    {
                        return parent;
                    }
                }
            }

            // 탐색기에서 끌어온 경로
            string[] paths = DragAndDrop.paths;
            if (paths != null)
            {
                foreach (string path in paths)
                {
                    if (string.IsNullOrEmpty(path))
                    {
                        continue;
                    }

                    if (Directory.Exists(path))
                    {
                        return path;
                    }

                    if (File.Exists(path))
                    {
                        string parent = Path.GetDirectoryName(path);
                        if (!string.IsNullOrEmpty(parent))
                        {
                            return parent;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>경로를 필드 규칙에 맞는 형태로 변환한다.</summary>
        private static bool TryNormalize(string path, bool projectRelative, out string normalized, out string error)
        {
            normalized = null;
            error = null;

            string cleaned = AssetPathUtility.Normalize(path);
            if (string.IsNullOrEmpty(cleaned))
            {
                error = "경로가 비어 있습니다.";
                return false;
            }

            if (!projectRelative)
            {
                if (!Directory.Exists(cleaned))
                {
                    error = $"폴더를 찾을 수 없습니다: {cleaned}";
                    return false;
                }

                normalized = cleaned;
                return true;
            }

            // 이미 프로젝트 상대 경로인 경우(Project 창 드래그)
            if (AssetDatabase.IsValidFolder(cleaned))
            {
                normalized = cleaned;
                return true;
            }

            string relative = AssetPathUtility.ToProjectRelativePath(cleaned);
            if (relative == null)
            {
                error = "저장 폴더는 현재 프로젝트의 Assets 폴더 안에 있어야 합니다.";
                return false;
            }

            normalized = relative;
            return true;
        }

        /// <summary>확정된 값에 대한 검증 메시지. 문제가 없으면 null.</summary>
        private static string Validate(string value, bool projectRelative)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            if (projectRelative)
            {
                return AssetDatabase.IsValidFolder(value)
                    ? null
                    : $"프로젝트 안의 폴더가 아닙니다: {value}";
            }

            return Directory.Exists(value) ? null : $"폴더를 찾을 수 없습니다: {value}";
        }

        /// <summary>다이얼로그를 열 기준 경로.</summary>
        private static string GetDialogStartPath(string value, bool projectRelative)
        {
            if (projectRelative)
            {
                if (!string.IsNullOrEmpty(value) && AssetDatabase.IsValidFolder(value))
                {
                    return Path.Combine(Directory.GetParent(Application.dataPath).FullName, value);
                }

                return Application.dataPath;
            }

            return !string.IsNullOrEmpty(value) && Directory.Exists(value) ? value : string.Empty;
        }

        /// <summary>폴더 선택 버튼 아이콘. 아이콘을 못 찾으면 글자로 대체한다.</summary>
        private static GUIContent GetPickerIcon()
        {
            GUIContent icon = EditorGUIUtility.IconContent("Folder Icon");
            if (icon != null && icon.image != null)
            {
                return new GUIContent(icon.image, "폴더 선택");
            }

            return new GUIContent("…", "폴더 선택");
        }
    }
}
