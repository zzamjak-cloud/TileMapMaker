using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace CAT.TileMapMaker.Editor.Tests
{
    /// <summary>
    /// IMPORT_GUIDE.txt 파서와 내장 규칙 표에 대한 테스트.
    /// </summary>
    public sealed class TilemapImportGuideParserTests
    {
        /// <summary>실제 가이드 형식을 그대로 옮긴 최소 샘플.</summary>
        private const string SampleGuide = @"StyleStudio 타일맵 내보내기 — 유니티 임포트 가이드

구성:
- tilesheet.png : 64개 타일이 8x8 그리드로 배치된 시트 (1024x1024)
- tiles/tile_00.png ~ : 개별 타일 PNG (128x128px, 행우선 순서)

유니티 설정 (tilesheet.png 사용 시):
   - Pixels Per Unit: 128  (타일 1개 = 1유닛)

- tile_base.png : 순수 베이스 지형 타일.

슬롯 표 (행,열) — 파일명 · 역할 · signature · 유니티 3x3 규칙:
  (0,0) tile_00.png  고립          sig=  0  Any Not Any | Not [본체]Not | Any Not Any
  (0,3) tile_03.png  코너↙         sig=  5  Any ThisNot | Not [본체]This| Any Not Any
  (2,5) tile_21.png  오목↖↗↙↘      sig= 85  Not ThisNot | This[본체]This| Not ThisNot
  (4,2) tile_34.png  코너↘         sig=193  ThisThisAny | This[본체]Not | Any Not Any
  (5,6) tile_46.png  채움          sig=255  ThisThisThis| This[본체]This| ThisThisThis
";

        [Test]
        public void Parse_ReadsMetadata()
        {
            TilesetRuleTable table = TilemapImportGuideParser.Parse(SampleGuide);

            Assert.AreEqual(RuleTableSource.ImportGuide, table.Source);
            Assert.AreEqual(8, table.GridWidth);
            Assert.AreEqual(8, table.GridHeight);
            Assert.AreEqual(128, table.PixelsPerUnit);
            Assert.AreEqual(128, table.TilePixelSize);
            Assert.AreEqual("tile_base.png", table.BaseTileFileName);
        }

        [Test]
        public void Parse_ReadsAllSlotRows()
        {
            TilesetRuleTable table = TilemapImportGuideParser.Parse(SampleGuide);

            Assert.AreEqual(5, table.Slots.Count);
            CollectionAssert.AreEqual(
                new[] { 0, 3, 21, 34, 46 },
                table.Slots.Select(s => s.Index).ToArray());
        }

        [Test]
        public void Parse_NeighborsMatchDeclaredSignature()
        {
            TilesetRuleTable table = TilemapImportGuideParser.Parse(SampleGuide);

            foreach (TileSlotDefinition slot in table.Slots)
            {
                Assert.AreEqual(slot.Signature, slot.ComputeSignature(),
                    $"{slot.FileName} 의 3x3 표기와 signature 가 일치해야 합니다.");
            }
        }

        [Test]
        public void Parse_HandlesTokensWithoutSpaces()
        {
            // "ThisThisThis| This[본체]This| ThisThisThis" 처럼 붙어 있는 표기도 8개로 분해되어야 한다.
            Assert.IsTrue(TilemapImportGuideParser.TryParseNeighbors(
                "ThisThisThis| This[본체]This| ThisThisThis", out int[] neighbors));

            Assert.AreEqual(8, neighbors.Length);
            Assert.IsTrue(neighbors.All(n => n == NeighborState.This));
        }

        [Test]
        public void Parse_RejectsWrongTokenCount()
        {
            Assert.IsFalse(TilemapImportGuideParser.TryParseNeighbors("This Not Any", out _));
        }

        [Test]
        public void ParseOrFallback_UsesBuiltinWhenFileMissing()
        {
            TilesetRuleTable table = TilemapImportGuideParser.ParseOrFallback("존재하지_않는_경로/IMPORT_GUIDE.txt");

            Assert.AreEqual(RuleTableSource.Builtin, table.Source);
            Assert.AreEqual(64, table.Slots.Count);
            Assert.IsNotEmpty(table.Warnings);
        }

        [Test]
        public void Builtin_DerivedNeighborsRoundTripSignature()
        {
            TilesetRuleTable table = BuiltinBlobRuleTable.Create();

            foreach (TileSlotDefinition slot in table.Slots)
            {
                Assert.AreEqual(slot.Signature, slot.ComputeSignature(),
                    $"슬롯 {slot.Index} 의 유도된 이웃이 signature 와 일치해야 합니다.");
            }
        }

        [Test]
        public void Builtin_HasFortySevenDistinctRules()
        {
            TilesetRuleTable table = BuiltinBlobRuleTable.Create();

            int distinct = table.Slots.Select(s => s.Signature).Distinct().Count();
            Assert.AreEqual(47, distinct, "blob-47 규칙 수와 일치해야 합니다.");
        }

        [Test]
        public void Builtin_CoversEveryNeighborCombination()
        {
            TilesetRuleTable table = BuiltinBlobRuleTable.Create();

            List<int[]> rules = table.Slots
                .GroupBy(s => s.Signature)
                .Select(g => g.First().Neighbors)
                .ToList();

            for (int mask = 0; mask <= 255; mask++)
            {
                bool matched = rules.Any(rule => MatchesMask(rule, mask));
                Assert.IsTrue(matched, $"이웃 조합 {mask} 에 매칭되는 규칙이 있어야 합니다.");
            }
        }

        [Test]
        public void Builtin_DiagonalIsAnyWhenAdjacentEdgeIsEmpty()
        {
            // sig=5 (상 + 우). 좌상/좌하/우하는 인접 변이 비어 있으므로 Any 여야 한다.
            int[] neighbors = BuiltinBlobRuleTable.DeriveNeighbors(5);

            Assert.AreEqual(NeighborState.Any, neighbors[NeighborDirection.UpLeft]);
            Assert.AreEqual(NeighborState.NotThis, neighbors[NeighborDirection.UpRight]);
            Assert.AreEqual(NeighborState.Any, neighbors[NeighborDirection.DownLeft]);
            Assert.AreEqual(NeighborState.Any, neighbors[NeighborDirection.DownRight]);
            Assert.AreEqual(NeighborState.This, neighbors[NeighborDirection.Up]);
            Assert.AreEqual(NeighborState.This, neighbors[NeighborDirection.Right]);
            Assert.AreEqual(NeighborState.NotThis, neighbors[NeighborDirection.Left]);
            Assert.AreEqual(NeighborState.NotThis, neighbors[NeighborDirection.Down]);
        }

        private static bool MatchesMask(int[] neighbors, int mask)
        {
            for (int dir = 0; dir < NeighborDirection.Count; dir++)
            {
                int state = neighbors[dir];
                if (state == NeighborState.Any)
                {
                    continue;
                }

                bool on = (mask & NeighborDirection.Bits[dir]) != 0;
                if (state == NeighborState.This && !on)
                {
                    return false;
                }

                if (state == NeighborState.NotThis && on)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
