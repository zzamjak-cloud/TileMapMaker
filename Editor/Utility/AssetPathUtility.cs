using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 애셋 경로 관련 공용 유틸리티.
    /// </summary>
    public static class AssetPathUtility
    {
        /// <summary>
        /// 절대 경로를 "Assets/..." 형태의 프로젝트 상대 경로로 변환한다.
        /// 프로젝트 밖 경로면 null 을 반환한다.
        /// </summary>
        public static string ToProjectRelativePath(string absolutePath)
        {
            if (string.IsNullOrEmpty(absolutePath))
            {
                return null;
            }

            string normalized = Normalize(absolutePath);
            string projectRoot = Normalize(Directory.GetParent(Application.dataPath).FullName);

            if (!normalized.StartsWith(projectRoot + "/", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            string relative = normalized.Substring(projectRoot.Length + 1);
            return relative.StartsWith("Assets", StringComparison.OrdinalIgnoreCase) ? relative : null;
        }

        /// <summary>구분자를 '/' 로 통일하고 끝의 구분자를 제거한다.</summary>
        public static string Normalize(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return string.Empty;
            }

            return path.Replace('\\', '/').TrimEnd('/');
        }

        /// <summary>여러 경로 조각을 '/' 로 이어 붙인다. 빈 조각은 건너뛴다.</summary>
        public static string Combine(params string[] parts)
        {
            string result = string.Empty;
            foreach (string part in parts)
            {
                if (string.IsNullOrEmpty(part))
                {
                    continue;
                }

                string trimmed = Normalize(part).Trim('/');
                if (trimmed.Length == 0)
                {
                    continue;
                }

                result = result.Length == 0 ? trimmed : result + "/" + trimmed;
            }

            return result;
        }

        /// <summary>
        /// "Assets/A/B/C" 형태의 폴더를 없으면 만들어 준다.
        /// </summary>
        public static void EnsureFolderExists(string projectRelativeFolder)
        {
            if (string.IsNullOrEmpty(projectRelativeFolder))
            {
                throw new ArgumentException("폴더 경로가 비어 있습니다.", nameof(projectRelativeFolder));
            }

            string normalized = Normalize(projectRelativeFolder);
            if (AssetDatabase.IsValidFolder(normalized))
            {
                return;
            }

            string[] parts = normalized.Split('/');
            if (parts.Length == 0 || !string.Equals(parts[0], "Assets", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"프로젝트 내부(Assets/...) 경로가 아닙니다: {projectRelativeFolder}");
            }

            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                if (string.IsNullOrEmpty(parts[i]))
                {
                    continue;
                }

                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        /// <summary>파일명으로 쓸 수 없는 문자를 '_' 로 치환한다.</summary>
        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "Tileset";
            }

            char[] invalid = Path.GetInvalidFileNameChars();
            char[] buffer = name.ToCharArray();
            for (int i = 0; i < buffer.Length; i++)
            {
                if (Array.IndexOf(invalid, buffer[i]) >= 0)
                {
                    buffer[i] = '_';
                }
            }

            return new string(buffer);
        }
    }
}
