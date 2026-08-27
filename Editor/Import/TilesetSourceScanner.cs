using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 사용자가 선택한 StyleStudio 타일셋 폴더를 검사한 결과.
    /// </summary>
    public sealed class TilesetSourceInfo
    {
        /// <summary>선택한 폴더의 절대 경로.</summary>
        public string RootPath;

        /// <summary>폴더명. 생성될 애셋 이름의 기준이 된다.</summary>
        public string FolderName;

        /// <summary>IMPORT_GUIDE.txt 절대 경로. 없으면 null.</summary>
        public string GuidePath;

        /// <summary>tilesheet.png 절대 경로. 없으면 null.</summary>
        public string TileSheetPath;

        /// <summary>tiles 폴더 절대 경로. 없으면 null.</summary>
        public string TilesFolderPath;

        /// <summary>tile_base.png 절대 경로. 없으면 null.</summary>
        public string BaseTilePath;

        /// <summary>슬롯 인덱스 → 개별 타일 PNG 절대 경로.</summary>
        public Dictionary<int, string> IndexedTilePaths = new Dictionary<int, string>();

        /// <summary>파싱된 규칙 표.</summary>
        public TilesetRuleTable RuleTable;

        public List<string> Errors = new List<string>();
        public List<string> Warnings = new List<string>();

        public bool IsValid => Errors.Count == 0;

        /// <summary>개별 타일 PNG 를 사용할 수 있는지.</summary>
        public bool HasIndividualTiles => IndexedTilePaths.Count > 0;

        /// <summary>tilesheet.png 슬라이싱 경로를 사용할 수 있는지.</summary>
        public bool HasTileSheet => !string.IsNullOrEmpty(TileSheetPath);
    }

    /// <summary>
    /// 타일셋 소스 폴더 구조를 검사하고 규칙 표를 준비한다.
    /// </summary>
    public static class TilesetSourceScanner
    {
        private const string GuideFileName = "IMPORT_GUIDE.txt";
        private const string TileSheetFileName = "tilesheet.png";
        private const string TilesFolderName = "tiles";
        private const string BaseTileFileName = "tile_base.png";

        /// <summary>
        /// 폴더를 검사한다. 실패해도 예외를 던지지 않고 Errors 에 사유를 담아 반환한다.
        /// </summary>
        public static TilesetSourceInfo Scan(string rootPath)
        {
            TilesetSourceInfo info = new TilesetSourceInfo
            {
                RootPath = rootPath
            };

            if (string.IsNullOrEmpty(rootPath))
            {
                info.Errors.Add("소스 폴더가 선택되지 않았습니다.");
                return info;
            }

            if (!Directory.Exists(rootPath))
            {
                info.Errors.Add($"소스 폴더를 찾을 수 없습니다: {rootPath}");
                return info;
            }

            info.FolderName = new DirectoryInfo(rootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)).Name;

            string guidePath = Path.Combine(rootPath, GuideFileName);
            info.GuidePath = File.Exists(guidePath) ? guidePath : null;
            if (info.GuidePath == null)
            {
                info.Warnings.Add($"{GuideFileName} 이 없습니다. 내장 규칙 표를 사용합니다.");
            }

            string sheetPath = Path.Combine(rootPath, TileSheetFileName);
            info.TileSheetPath = File.Exists(sheetPath) ? sheetPath : null;

            string tilesFolder = Path.Combine(rootPath, TilesFolderName);
            info.TilesFolderPath = Directory.Exists(tilesFolder) ? tilesFolder : null;

            info.RuleTable = TilemapImportGuideParser.ParseOrFallback(info.GuidePath);
            info.Warnings.AddRange(info.RuleTable.Warnings);

            if (info.TilesFolderPath != null)
            {
                CollectIndividualTiles(info);
            }

            if (!info.HasIndividualTiles && !info.HasTileSheet)
            {
                info.Errors.Add($"{TilesFolderName} 폴더의 개별 타일도, {TileSheetFileName} 도 찾지 못했습니다.");
            }

            return info;
        }

        /// <summary>tiles 폴더에서 슬롯별 PNG 와 베이스 타일을 수집한다.</summary>
        private static void CollectIndividualTiles(TilesetSourceInfo info)
        {
            TilesetRuleTable table = info.RuleTable;

            string basePath = Path.Combine(info.TilesFolderPath, BaseTileFileName);
            info.BaseTilePath = File.Exists(basePath) ? basePath : null;

            if (info.BaseTilePath == null && !string.IsNullOrEmpty(table.BaseTileFileName))
            {
                info.Warnings.Add($"{BaseTileFileName} 이 없어 베이스 타일 생성을 건너뜁니다.");
            }

            List<string> missing = new List<string>();

            foreach (TileSlotDefinition slot in table.Slots)
            {
                string path = Path.Combine(info.TilesFolderPath, slot.FileName);
                if (File.Exists(path))
                {
                    info.IndexedTilePaths[slot.Index] = path;
                }
                else
                {
                    missing.Add(slot.FileName);
                }
            }

            if (missing.Count > 0)
            {
                info.Warnings.Add(
                    $"개별 타일 {missing.Count}개가 없습니다: {string.Join(", ", missing.Take(8))}" +
                    (missing.Count > 8 ? " ..." : string.Empty));
            }

            if (info.IndexedTilePaths.Count == 0)
            {
                info.Warnings.Add($"{TilesFolderName} 폴더에서 규칙 표와 이름이 일치하는 타일을 찾지 못했습니다.");
            }
        }

        /// <summary>검사 결과를 사람이 읽을 수 있는 요약 문자열로 만든다.</summary>
        public static string BuildSummary(TilesetSourceInfo info)
        {
            if (info == null)
            {
                return "소스 폴더가 선택되지 않았습니다.";
            }

            if (!info.IsValid)
            {
                return string.Join(Environment.NewLine, info.Errors);
            }

            TilesetRuleTable table = info.RuleTable;
            int distinctSignatures = table.Slots.Select(s => s.Signature).Distinct().Count();

            List<string> lines = new List<string>
            {
                $"폴더명 : {info.FolderName}",
                $"규칙   : {table.Slots.Count} 슬롯 / {distinctSignatures} 규칙  (출처: {(table.Source == RuleTableSource.ImportGuide ? "IMPORT_GUIDE.txt" : "내장 표")})",
                $"타일   : 개별 PNG {info.IndexedTilePaths.Count}개" +
                (info.BaseTilePath != null ? " + tile_base.png" : " (베이스 없음)"),
                $"시트   : {(info.HasTileSheet ? "tilesheet.png 있음" : "없음")}",
                $"권장   : PPU {table.PixelsPerUnit} / 타일 {table.TilePixelSize}px / 그리드 {table.GridWidth}x{table.GridHeight}"
            };

            return string.Join(Environment.NewLine, lines);
        }
    }
}
