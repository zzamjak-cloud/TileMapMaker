using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 임포트 파이프라인의 각 스텝이 공유하는 상태.
    /// </summary>
    public sealed class ImportContext
    {
        // ── 입력 ────────────────────────────────────────────────────

        /// <summary>소스 폴더 검사 결과.</summary>
        public TilesetSourceInfo Source;

        /// <summary>설정 스냅샷.</summary>
        public TileMapMakerSettings Settings;

        /// <summary>애셋 이름 접두사(타일셋 폴더명 기반).</summary>
        public string TilesetName;

        /// <summary>이번 임포트의 출력 루트. 예: Assets/Tilemaps/tilemap_123</summary>
        public string OutputRoot;

        public string SpritesFolder;
        public string TilesFolder;
        public string PalettesFolder;

        /// <summary>실제로 적용할 Pixels Per Unit.</summary>
        public int PixelsPerUnit = TileMapMakerSettings.DefaultPixelsPerUnit;

        /// <summary>
        /// Grid 한 칸의 크기(유닛). 타일 픽셀 크기 ÷ PPU 로 계산한다.
        /// 이 값이 스프라이트의 실제 유닛 크기와 같아야 타일 사이에 겹침이나 틈이 생기지 않는다.
        /// </summary>
        public float CellSize = 1f;

        // ── 스텝 산출물 ─────────────────────────────────────────────

        /// <summary>슬롯 인덱스 → 임포트된 스프라이트.</summary>
        public readonly Dictionary<int, Sprite> SlotSprites = new Dictionary<int, Sprite>();

        /// <summary>베이스 타일 스프라이트. 없으면 null.</summary>
        public Sprite BaseSprite;

        /// <summary>생성된 RuleTile.</summary>
        public TileBase RuleTileAsset;

        /// <summary>생성된 베이스 Tile. 없으면 null.</summary>
        public TileBase BaseTileAsset;

        /// <summary>생성된 팔레트 프리팹. 없으면 null.</summary>
        public GameObject PalettePrefab;

        /// <summary>씬에 만들어진 Grid 루트. 없으면 null.</summary>
        public GameObject SceneGridRoot;

        /// <summary>리포트.</summary>
        public readonly ImportReport Report = new ImportReport();

        /// <summary>규칙 표 바로가기.</summary>
        public TilesetRuleTable RuleTable => Source?.RuleTable;
    }
}
