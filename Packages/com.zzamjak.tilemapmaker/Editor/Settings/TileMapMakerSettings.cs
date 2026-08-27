using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// TileMapMaker 창의 설정. ProjectSettings 폴더에 저장되어 프로젝트 단위로 유지된다.
    /// (Assets 폴더를 오염시키지 않기 위해 ScriptableSingleton 을 사용한다)
    /// </summary>
    [FilePath("ProjectSettings/CAT.TileMapMaker.settings", FilePathAttribute.Location.ProjectFolder)]
    public sealed class TileMapMakerSettings : ScriptableSingleton<TileMapMakerSettings>
    {
        /// <summary>Pixels Per Unit 기본값.</summary>
        public const int DefaultPixelsPerUnit = 100;

        // ── 폴더 ────────────────────────────────────────────────────

        /// <summary>StyleStudio 타일셋 폴더의 절대 경로.</summary>
        public string SourceFolder = string.Empty;

        /// <summary>리소스를 생성할 "Assets/..." 형태의 프로젝트 상대 경로.</summary>
        public string OutputFolder = string.Empty;

        /// <summary>스프라이트가 들어갈 하위 폴더명.</summary>
        public string SpritesSubFolder = "Sprites";

        /// <summary>RuleTile / Tile 애셋이 들어갈 하위 폴더명.</summary>
        public string TilesSubFolder = "Tiles";

        /// <summary>Tile Palette 프리팹이 들어갈 하위 폴더명.</summary>
        public string PalettesSubFolder = "Palettes";

        // ── 임포트 옵션 ──────────────────────────────────────────────

        /// <summary>Pixels Per Unit.</summary>
        public int PixelsPerUnit = DefaultPixelsPerUnit;

        public FilterMode TextureFilterMode = FilterMode.Bilinear;

        /// <summary>텍스처 압축 없이 임포트할지 여부(손맵 품질 우선).</summary>
        public bool UncompressedTextures = true;

        /// <summary>RuleTile 에 적용할 콜라이더 타입.</summary>
        public Tile.ColliderType ColliderType = Tile.ColliderType.None;

        /// <summary>Tile Palette 프리팹을 생성할지.</summary>
        public bool CreatePalette = true;

        /// <summary>씬에 Grid / Tilemap 을 구성할지.</summary>
        public bool SetupScene = true;

        /// <summary>Ground 레이어를 베이스 타일로 채울 가로 칸 수.</summary>
        public int GroundFillWidth = 20;

        /// <summary>Ground 레이어를 베이스 타일로 채울 세로 칸 수.</summary>
        public int GroundFillHeight = 20;

        /// <summary>Terrain 레이어에 TilemapCollider2D + CompositeCollider2D 를 붙일지.</summary>
        public bool AddCompositeCollider = false;

        /// <summary>임포트 완료 후 Tile Palette 창을 열지.</summary>
        public bool OpenPaletteWindowAfterImport = true;

        // ── 헬퍼 ────────────────────────────────────────────────────

        /// <summary>변경 사항을 디스크에 기록한다.</summary>
        public void Persist()
        {
            Save(true);
        }

        /// <summary>
        /// 구버전 설정 파일에서 넘어온 값이나 잘못된 값을 보정한다.
        /// (예전에는 PixelsPerUnit 0 이 "가이드 권장값 사용"을 뜻했다)
        /// </summary>
        public void Normalize()
        {
            bool dirty = false;

            if (PixelsPerUnit <= 0)
            {
                PixelsPerUnit = DefaultPixelsPerUnit;
                dirty = true;
            }

            if (string.IsNullOrEmpty(SpritesSubFolder))
            {
                SpritesSubFolder = "Sprites";
                dirty = true;
            }

            if (string.IsNullOrEmpty(TilesSubFolder))
            {
                TilesSubFolder = "Tiles";
                dirty = true;
            }

            if (string.IsNullOrEmpty(PalettesSubFolder))
            {
                PalettesSubFolder = "Palettes";
                dirty = true;
            }

            if (dirty)
            {
                Persist();
            }
        }

        /// <summary>설정을 기본값으로 되돌린다.</summary>
        public void ResetToDefaults()
        {
            SourceFolder = string.Empty;
            OutputFolder = string.Empty;
            SpritesSubFolder = "Sprites";
            TilesSubFolder = "Tiles";
            PalettesSubFolder = "Palettes";
            PixelsPerUnit = DefaultPixelsPerUnit;
            TextureFilterMode = FilterMode.Bilinear;
            UncompressedTextures = true;
            ColliderType = Tile.ColliderType.None;
            CreatePalette = true;
            SetupScene = true;
            GroundFillWidth = 20;
            GroundFillHeight = 20;
            AddCompositeCollider = false;
            OpenPaletteWindowAfterImport = true;
            Persist();
        }
    }
}
