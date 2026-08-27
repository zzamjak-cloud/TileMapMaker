using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 임포트 결과 리포트. 성공/경고/오류와 생성된 애셋 목록을 담는다.
    /// </summary>
    public sealed class ImportReport
    {
        public readonly List<string> Steps = new List<string>();
        public readonly List<string> Warnings = new List<string>();
        public readonly List<string> Errors = new List<string>();

        /// <summary>롤백 대상이 되는 생성된 애셋 경로.</summary>
        public readonly List<string> CreatedAssetPaths = new List<string>();

        public bool HasErrors => Errors.Count > 0;

        public void Step(string message)
        {
            Steps.Add(message);
        }

        public void Warn(string message)
        {
            Warnings.Add(message);
        }

        public void Error(string message)
        {
            Errors.Add(message);
        }

        public void WarnRange(IEnumerable<string> messages)
        {
            if (messages == null)
            {
                return;
            }

            foreach (string message in messages)
            {
                Warnings.Add(message);
            }
        }

        public void TrackCreated(string assetPath)
        {
            if (!string.IsNullOrEmpty(assetPath) && !CreatedAssetPaths.Contains(assetPath))
            {
                CreatedAssetPaths.Add(assetPath);
            }
        }

        /// <summary>콘솔/창에 표시할 요약 문자열을 만든다.</summary>
        public string BuildSummary()
        {
            StringBuilder sb = new StringBuilder();

            sb.AppendLine(HasErrors ? "■ 임포트 실패" : "■ 임포트 완료");

            if (Steps.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("[진행]");
                foreach (string step in Steps)
                {
                    sb.AppendLine("  · " + step);
                }
            }

            if (Warnings.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine($"[경고 {Warnings.Count}건]");
                foreach (string warning in Warnings)
                {
                    sb.AppendLine("  ! " + warning);
                }
            }

            if (Errors.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine($"[오류 {Errors.Count}건]");
                foreach (string error in Errors)
                {
                    sb.AppendLine("  X " + error);
                }
            }

            return sb.ToString().TrimEnd();
        }

        /// <summary>리포트를 콘솔에 출력한다.</summary>
        public void LogToConsole()
        {
            string summary = "[CAT/TileMapMaker]" + Environment.NewLine + BuildSummary();

            if (HasErrors)
            {
                Debug.LogError(summary);
            }
            else if (Warnings.Count > 0)
            {
                Debug.LogWarning(summary);
            }
            else
            {
                Debug.Log(summary);
            }
        }
    }
}
