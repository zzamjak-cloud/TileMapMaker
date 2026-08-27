using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// StyleStudio 가 함께 내보내는 IMPORT_GUIDE.txt 를 파싱해 규칙 표를 만든다.
    /// 파싱에 실패한 행은 내장 표(<see cref="BuiltinBlobRuleTable"/>)로 대체하고 경고를 남긴다.
    /// </summary>
    public static class TilemapImportGuideParser
    {
        /// <summary>가이드의 슬롯 표 한 행. 예) "  (0,3) tile_03.png  코너↙  sig=  5  Any ThisNot | Not [본체]This| Any Not Any"</summary>
        private static readonly Regex SlotLineRegex = new Regex(
            @"^\s*\((?<row>\d+)\s*,\s*(?<col>\d+)\)\s+(?<file>[^\s]+\.png)\s+(?<role>.*?)\s*sig\s*=\s*(?<sig>\d+)\s+(?<rule>.+)$",
            RegexOptions.Compiled);

        /// <summary>규칙 칸의 토큰. This / Not / Any 를 왼쪽부터 순서대로 뽑아낸다.</summary>
        private static readonly Regex RuleTokenRegex = new Regex(
            @"This|Not|Any",
            RegexOptions.Compiled);

        /// <summary>"Pixels Per Unit: 128" 형태.</summary>
        private static readonly Regex PixelsPerUnitRegex = new Regex(
            @"Pixels\s*Per\s*Unit\s*:\s*(?<ppu>\d+)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>"64개 타일이 8x8 그리드로" 형태.</summary>
        private static readonly Regex GridSizeRegex = new Regex(
            @"(?<w>\d+)\s*[xX×]\s*(?<h>\d+)\s*그리드",
            RegexOptions.Compiled);

        /// <summary>"개별 타일 PNG (128x128px" 형태.</summary>
        private static readonly Regex TilePixelSizeRegex = new Regex(
            @"(?<w>\d+)\s*[xX×]\s*(?<h>\d+)\s*px",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// 가이드 파일 경로로부터 규칙 표를 파싱한다.
        /// 파일이 없거나 유효한 행이 하나도 없으면 내장 표를 반환한다.
        /// </summary>
        /// <param name="guideFilePath">IMPORT_GUIDE.txt 절대 경로. null 이어도 된다.</param>
        public static TilesetRuleTable ParseOrFallback(string guideFilePath)
        {
            if (string.IsNullOrEmpty(guideFilePath) || !File.Exists(guideFilePath))
            {
                TilesetRuleTable builtin = BuiltinBlobRuleTable.Create();
                builtin.Warnings.Add("IMPORT_GUIDE.txt 를 찾지 못해 내장 규칙 표를 사용합니다.");
                return builtin;
            }

            string text;
            try
            {
                text = File.ReadAllText(guideFilePath, Encoding.UTF8);
            }
            catch (Exception e)
            {
                TilesetRuleTable builtin = BuiltinBlobRuleTable.Create();
                builtin.Warnings.Add($"IMPORT_GUIDE.txt 를 읽지 못해 내장 규칙 표를 사용합니다. ({e.Message})");
                return builtin;
            }

            return Parse(text);
        }

        /// <summary>가이드 본문 문자열을 파싱한다.</summary>
        public static TilesetRuleTable Parse(string guideText)
        {
            TilesetRuleTable table = new TilesetRuleTable
            {
                Source = RuleTableSource.ImportGuide,
                Slots = new List<TileSlotDefinition>()
            };

            if (string.IsNullOrEmpty(guideText))
            {
                TilesetRuleTable builtin = BuiltinBlobRuleTable.Create();
                builtin.Warnings.Add("IMPORT_GUIDE.txt 내용이 비어 있어 내장 규칙 표를 사용합니다.");
                return builtin;
            }

            ParseMetadata(guideText, table);

            string[] lines = guideText.Split('\n');
            foreach (string rawLine in lines)
            {
                string line = rawLine.TrimEnd('\r');
                Match match = SlotLineRegex.Match(line);
                if (!match.Success)
                {
                    continue;
                }

                TileSlotDefinition slot = ParseSlotLine(match, table);
                if (slot != null)
                {
                    table.Slots.Add(slot);
                }
            }

            if (table.Slots.Count == 0)
            {
                TilesetRuleTable builtin = BuiltinBlobRuleTable.Create();
                builtin.Warnings.Add("IMPORT_GUIDE.txt 에서 슬롯 표를 찾지 못해 내장 규칙 표를 사용합니다.");
                return builtin;
            }

            // 슬롯 인덱스를 확정하고 순서를 보정한다.
            table.Slots.Sort((a, b) => a.Index.CompareTo(b.Index));

            if (!guideText.Contains("tile_base"))
            {
                table.BaseTileFileName = null;
                table.Warnings.Add("가이드에 tile_base 언급이 없습니다. 베이스 타일 생성은 건너뜁니다.");
            }

            return table;
        }

        /// <summary>가이드 헤더에서 그리드 크기 / PPU / 타일 픽셀 크기를 뽑아낸다.</summary>
        private static void ParseMetadata(string guideText, TilesetRuleTable table)
        {
            Match ppu = PixelsPerUnitRegex.Match(guideText);
            if (ppu.Success && int.TryParse(ppu.Groups["ppu"].Value, out int ppuValue) && ppuValue > 0)
            {
                table.PixelsPerUnit = ppuValue;
            }

            Match grid = GridSizeRegex.Match(guideText);
            if (grid.Success &&
                int.TryParse(grid.Groups["w"].Value, out int gridW) && gridW > 0 &&
                int.TryParse(grid.Groups["h"].Value, out int gridH) && gridH > 0)
            {
                table.GridWidth = gridW;
                table.GridHeight = gridH;
            }

            Match tilePx = TilePixelSizeRegex.Match(guideText);
            if (tilePx.Success && int.TryParse(tilePx.Groups["w"].Value, out int tileW) && tileW > 0)
            {
                table.TilePixelSize = tileW;
            }
        }

        /// <summary>슬롯 표 한 행을 <see cref="TileSlotDefinition"/> 으로 변환한다.</summary>
        private static TileSlotDefinition ParseSlotLine(Match match, TilesetRuleTable table)
        {
            int row = int.Parse(match.Groups["row"].Value, CultureInfo.InvariantCulture);
            int col = int.Parse(match.Groups["col"].Value, CultureInfo.InvariantCulture);
            string fileName = match.Groups["file"].Value.Trim();
            string role = match.Groups["role"].Value.Trim();
            int signature = int.Parse(match.Groups["sig"].Value, CultureInfo.InvariantCulture);
            string ruleText = match.Groups["rule"].Value;

            if (signature < 0 || signature > 255)
            {
                table.Warnings.Add($"{fileName}: signature 값 {signature} 이 범위를 벗어나 무시합니다.");
                return null;
            }

            int index = row * Math.Max(1, table.GridWidth) + col;

            TileSlotDefinition slot = new TileSlotDefinition
            {
                Index = index,
                Row = row,
                Column = col,
                FileName = fileName,
                Role = role,
                Signature = signature
            };

            if (TryParseNeighbors(ruleText, out int[] neighbors))
            {
                slot.Neighbors = neighbors;

                int recomputed = slot.ComputeSignature();
                if (recomputed != signature)
                {
                    // 표기와 signature 가 어긋나면 signature 를 신뢰하고 내장 규칙으로 대체한다.
                    table.Warnings.Add(
                        $"{fileName}: 규칙 표기(sig={recomputed})와 선언된 sig={signature} 가 달라 내장 규칙으로 대체했습니다.");
                    slot.Neighbors = BuiltinBlobRuleTable.DeriveNeighbors(signature);
                }
            }
            else
            {
                table.Warnings.Add($"{fileName}: 3x3 규칙 표기를 해석하지 못해 내장 규칙으로 대체했습니다.");
                slot.Neighbors = BuiltinBlobRuleTable.DeriveNeighbors(signature);
            }

            return slot;
        }

        /// <summary>
        /// "Any ThisNot | Not [본체]This| Any Not Any" 같은 규칙 칸에서 8개 토큰을 순서대로 추출한다.
        /// 토큰 사이 공백이 없거나(ThisNot) 구분자가 붙어 있어도(This| Any) 동작한다.
        /// </summary>
        public static bool TryParseNeighbors(string ruleText, out int[] neighbors)
        {
            neighbors = new int[NeighborDirection.Count];

            if (string.IsNullOrEmpty(ruleText))
            {
                return false;
            }

            // [본체] 표기는 토큰이 아니므로 미리 제거한다.
            string cleaned = ruleText.Replace("[본체]", " ").Replace("[Self]", " ");

            List<int> states = new List<int>(NeighborDirection.Count);
            foreach (Match token in RuleTokenRegex.Matches(cleaned))
            {
                switch (token.Value)
                {
                    case "This":
                        states.Add(NeighborState.This);
                        break;
                    case "Not":
                        states.Add(NeighborState.NotThis);
                        break;
                    default:
                        states.Add(NeighborState.Any);
                        break;
                }
            }

            if (states.Count != NeighborDirection.Count)
            {
                return false;
            }

            for (int i = 0; i < NeighborDirection.Count; i++)
            {
                neighbors[i] = states[i];
            }

            return true;
        }
    }
}
