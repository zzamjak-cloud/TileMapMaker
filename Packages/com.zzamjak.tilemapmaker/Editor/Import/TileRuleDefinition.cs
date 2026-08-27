using System;
using System.Collections.Generic;
using UnityEngine;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 3x3 이웃 슬롯의 상태값.
    /// 정수값은 RuleTile 이 직렬화하는 값과 동일하다.
    /// (Any 는 규칙 목록에 아예 등록하지 않는 것으로 표현한다)
    /// </summary>
    public static class NeighborState
    {
        /// <summary>무관. RuleTile 의 m_Neighbors 에 등록하지 않는다.</summary>
        public const int Any = 0;

        /// <summary>이 타일과 같음. RuleTile.TilingRule.Neighbor.This 와 동일한 값.</summary>
        public const int This = 1;

        /// <summary>이 타일과 다름(빈칸). RuleTile.TilingRule.Neighbor.NotThis 와 동일한 값.</summary>
        public const int NotThis = 2;
    }

    /// <summary>
    /// 3x3 이웃 방향 정의.
    /// 인덱스 순서는 IMPORT_GUIDE.txt 의 표기 순서(좌상 상 우상 | 좌 우 | 좌하 하 우하)를 따른다.
    /// </summary>
    public static class NeighborDirection
    {
        public const int Count = 8;

        public const int UpLeft = 0;
        public const int Up = 1;
        public const int UpRight = 2;
        public const int Left = 3;
        public const int Right = 4;
        public const int DownLeft = 5;
        public const int Down = 6;
        public const int DownRight = 7;

        /// <summary>
        /// 각 방향의 signature 비트값.
        /// 1=상, 2=우상, 4=우, 8=우하, 16=하, 32=좌하, 64=좌, 128=좌상
        /// </summary>
        public static readonly int[] Bits =
        {
            128, // 좌상
            1,   // 상
            2,   // 우상
            64,  // 좌
            4,   // 우
            32,  // 좌하
            16,  // 하
            8    // 우하
        };

        /// <summary>RuleTile 이 사용하는 이웃 좌표 오프셋.</summary>
        public static readonly Vector3Int[] Offsets =
        {
            new Vector3Int(-1, 1, 0),  // 좌상
            new Vector3Int(0, 1, 0),   // 상
            new Vector3Int(1, 1, 0),   // 우상
            new Vector3Int(-1, 0, 0),  // 좌
            new Vector3Int(1, 0, 0),   // 우
            new Vector3Int(-1, -1, 0), // 좌하
            new Vector3Int(0, -1, 0),  // 하
            new Vector3Int(1, -1, 0)   // 우하
        };

        public static readonly string[] KoreanNames =
        {
            "좌상", "상", "우상", "좌", "우", "좌하", "하", "우하"
        };

        /// <summary>대각 방향 여부.</summary>
        public static bool IsDiagonal(int direction)
        {
            return direction == UpLeft || direction == UpRight ||
                   direction == DownLeft || direction == DownRight;
        }

        /// <summary>
        /// 대각 방향에 인접한 두 변(상하좌우) 방향 인덱스를 반환한다.
        /// 대각이 아니면 false.
        /// </summary>
        public static bool TryGetAdjacentEdges(int diagonal, out int edgeA, out int edgeB)
        {
            switch (diagonal)
            {
                case UpLeft: edgeA = Up; edgeB = Left; return true;
                case UpRight: edgeA = Up; edgeB = Right; return true;
                case DownLeft: edgeA = Down; edgeB = Left; return true;
                case DownRight: edgeA = Down; edgeB = Right; return true;
                default: edgeA = -1; edgeB = -1; return false;
            }
        }
    }

    /// <summary>
    /// 타일셋 한 슬롯(= 개별 타일 PNG 하나)의 규칙 정의.
    /// </summary>
    [Serializable]
    public sealed class TileSlotDefinition
    {
        /// <summary>행우선 슬롯 인덱스(0~63).</summary>
        public int Index;

        /// <summary>그리드 행.</summary>
        public int Row;

        /// <summary>그리드 열.</summary>
        public int Column;

        /// <summary>확장자를 포함한 파일명. 예: tile_03.png</summary>
        public string FileName;

        /// <summary>역할 설명. 예: 코너↙, 채움 변형1</summary>
        public string Role;

        /// <summary>이웃 비트마스크(0~255).</summary>
        public int Signature;

        /// <summary>길이 8의 이웃 상태 배열. 인덱스는 <see cref="NeighborDirection"/> 을 따른다.</summary>
        public int[] Neighbors = new int[NeighborDirection.Count];

        /// <summary>확장자를 제외한 애셋 이름.</summary>
        public string AssetName
        {
            get
            {
                if (string.IsNullOrEmpty(FileName))
                {
                    return string.Empty;
                }

                int dot = FileName.LastIndexOf('.');
                return dot < 0 ? FileName : FileName.Substring(0, dot);
            }
        }

        /// <summary>Neighbors 배열로부터 signature 를 역산한다.</summary>
        public int ComputeSignature()
        {
            int sig = 0;
            for (int i = 0; i < NeighborDirection.Count; i++)
            {
                if (Neighbors[i] == NeighborState.This)
                {
                    sig |= NeighborDirection.Bits[i];
                }
            }

            return sig;
        }

        /// <summary>This/NotThis 로 명시된 이웃 개수. 규칙 정렬(구체성)에 사용한다.</summary>
        public int SpecifiedCount()
        {
            int count = 0;
            for (int i = 0; i < NeighborDirection.Count; i++)
            {
                if (Neighbors[i] != NeighborState.Any)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>규칙 표를 어디서 얻었는지.</summary>
    public enum RuleTableSource
    {
        /// <summary>IMPORT_GUIDE.txt 파싱 결과.</summary>
        ImportGuide,

        /// <summary>패키지에 내장된 blob-47 표.</summary>
        Builtin
    }

    /// <summary>
    /// 타일셋 전체의 규칙 표.
    /// </summary>
    public sealed class TilesetRuleTable
    {
        public RuleTableSource Source = RuleTableSource.Builtin;

        public List<TileSlotDefinition> Slots = new List<TileSlotDefinition>();

        /// <summary>그리드 열 수(기본 8).</summary>
        public int GridWidth = 8;

        /// <summary>그리드 행 수(기본 8).</summary>
        public int GridHeight = 8;

        /// <summary>가이드가 권장하는 Pixels Per Unit(기본 128).</summary>
        public int PixelsPerUnit = 128;

        /// <summary>개별 타일 한 변의 픽셀 크기(기본 128).</summary>
        public int TilePixelSize = 128;

        /// <summary>베이스 타일 파일명. 없으면 null.</summary>
        public string BaseTileFileName = "tile_base.png";

        /// <summary>파싱 과정에서 발생한 경고.</summary>
        public List<string> Warnings = new List<string>();

        /// <summary>signature 가 255 인 첫 슬롯(= 채움 타일). 없으면 null.</summary>
        public TileSlotDefinition FindFillSlot()
        {
            foreach (TileSlotDefinition slot in Slots)
            {
                if (slot.Signature == 255)
                {
                    return slot;
                }
            }

            return null;
        }
    }
}
