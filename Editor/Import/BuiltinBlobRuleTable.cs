using System.Collections.Generic;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// IMPORT_GUIDE.txt 를 읽을 수 없거나 파싱이 실패했을 때 사용하는 내장 규칙 표.
    /// StyleStudio 타일맵 내보내기 포맷(8x8 = blob 47종 + 변형 17종)을 기준으로 한다.
    /// </summary>
    public static class BuiltinBlobRuleTable
    {
        /// <summary>슬롯 인덱스(행우선 0~63) → signature.</summary>
        public static readonly int[] SlotSignatures =
        {
            /* 00~07 */   0,   1,   4,   5,   7,  16,  17,  20,
            /* 08~15 */  21,  23,  28,  29,  31,  64,  65,  68,
            /* 16~23 */  69,  71,  80,  81,  84,  85,  87,  92,
            /* 24~31 */  93,  95, 112, 113, 116, 117, 119, 124,
            /* 32~39 */ 125, 127, 193, 197, 199, 209, 213, 215,
            /* 40~47 */ 221, 223, 241, 245, 247, 253, 255, 255,
            /* 48~55 */ 124, 199,  31, 241,  28, 112,   7, 193,
            /* 56~63 */ 255, 124, 199,  31, 241,  28, 112,   7
        };

        /// <summary>슬롯 인덱스 → 역할 설명(리포트/디버그용).</summary>
        public static readonly string[] SlotRoles =
        {
            "고립", "끝단↑", "끝단→", "코너↙", "코너↙", "끝단↓", "통로↕", "코너↖",
            "엣지←", "엣지←", "코너↖", "엣지←", "엣지←", "끝단←", "코너↘", "통로↔",
            "엣지↓", "엣지↓", "코너↗", "엣지→", "엣지↑", "오목↖↗↙↘", "오목↖↙↘", "엣지↑",
            "오목↖↗↙", "오목↖↙", "코너↗", "엣지→", "엣지↑", "오목↖↗↘", "오목↖↘", "엣지↑",
            "오목↖↗", "오목↖", "코너↘", "엣지↓", "엣지↓", "엣지→", "오목↗↙↘", "오목↙↘",
            "오목↗↙", "오목↙", "엣지→", "오목↗↘", "오목↘", "오목↗", "채움", "채움 변형1",
            "엣지↑ 변형1", "엣지↓ 변형1", "엣지← 변형1", "엣지→ 변형1", "코너↖ 변형1", "코너↗ 변형1", "코너↙ 변형1", "코너↘ 변형1",
            "채움 변형2", "엣지↑ 변형2", "엣지↓ 변형2", "엣지← 변형2", "엣지→ 변형2", "코너↖ 변형2", "코너↗ 변형2", "코너↙ 변형2"
        };

        /// <summary>
        /// signature 로부터 3x3 이웃 상태 배열을 유도한다.
        ///
        /// 규칙:
        /// - 상하좌우(변)는 항상 명시한다. 비트가 켜져 있으면 This, 아니면 NotThis.
        /// - 대각은 인접한 두 변이 모두 This 일 때만 의미가 있다.
        ///   그때만 비트에 따라 This/NotThis 를 명시하고, 그 외에는 Any(미지정)로 둔다.
        ///   (가이드의 "의미 없는 대각을 고정하면 매칭이 실패한다"는 주의사항과 동일한 규칙)
        /// </summary>
        public static int[] DeriveNeighbors(int signature)
        {
            int[] neighbors = new int[NeighborDirection.Count];

            // 1) 변 방향 먼저 확정
            for (int dir = 0; dir < NeighborDirection.Count; dir++)
            {
                if (NeighborDirection.IsDiagonal(dir))
                {
                    continue;
                }

                bool on = (signature & NeighborDirection.Bits[dir]) != 0;
                neighbors[dir] = on ? NeighborState.This : NeighborState.NotThis;
            }

            // 2) 대각은 인접 두 변이 모두 This 인 경우에만 명시
            for (int dir = 0; dir < NeighborDirection.Count; dir++)
            {
                if (!NeighborDirection.TryGetAdjacentEdges(dir, out int edgeA, out int edgeB))
                {
                    continue;
                }

                bool meaningful = neighbors[edgeA] == NeighborState.This &&
                                  neighbors[edgeB] == NeighborState.This;

                if (!meaningful)
                {
                    neighbors[dir] = NeighborState.Any;
                    continue;
                }

                bool on = (signature & NeighborDirection.Bits[dir]) != 0;
                neighbors[dir] = on ? NeighborState.This : NeighborState.NotThis;
            }

            return neighbors;
        }

        /// <summary>내장 표로 완전한 규칙 표를 만든다.</summary>
        public static TilesetRuleTable Create()
        {
            TilesetRuleTable table = new TilesetRuleTable
            {
                Source = RuleTableSource.Builtin,
                GridWidth = 8,
                GridHeight = 8,
                PixelsPerUnit = 128,
                TilePixelSize = 128,
                BaseTileFileName = "tile_base.png",
                Slots = new List<TileSlotDefinition>(SlotSignatures.Length)
            };

            for (int i = 0; i < SlotSignatures.Length; i++)
            {
                int signature = SlotSignatures[i];

                table.Slots.Add(new TileSlotDefinition
                {
                    Index = i,
                    Row = i / table.GridWidth,
                    Column = i % table.GridWidth,
                    FileName = $"tile_{i:00}.png",
                    Role = i < SlotRoles.Length ? SlotRoles[i] : string.Empty,
                    Signature = signature,
                    Neighbors = DeriveNeighbors(signature)
                });
            }

            return table;
        }
    }
}
