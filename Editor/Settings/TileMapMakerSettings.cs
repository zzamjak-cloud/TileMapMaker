using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace CAT.TileMapMaker.Editor
{
    /// <summary>
    /// 사용자가 등록해 두고 재사용하는 폴더 항목.
    /// </summary>
    [Serializable]
    public sealed class FolderEntry
    {
        /// <summary>사용자가 지정하는 표시 이름.</summary>
        public string Label = string.Empty;

        /// <summary>
        /// 소스 폴더는 절대 경로, 저장 폴더는 "Assets/..." 형태의 프로젝트 상대 경로.
        /// </summary>
        public string Path = string.Empty;

        public FolderEntry()
        {
        }

        public FolderEntry(string label, string path)
        {
            Label = label;
            Path = path;
        }
    }

    /// <summary>
    /// TileMapMaker 창의 설정. ProjectSettings 폴더에 저장되어 프로젝트 단위로 유지된다.
    /// (Assets 폴더를 오염시키지 않기 위해 ScriptableSingleton 을 사용한다)
    /// </summary>
    [FilePath("ProjectSettings/CAT.TileMapMaker.settings", FilePathAttribute.Location.ProjectFolder)]
    public sealed class TileMapMakerSettings : ScriptableSingleton<TileMapMakerSettings>
    {
        // ── 폴더 등록 ────────────────────────────────────────────────

        /// <summary>등록된 소스 폴더(StyleStudio 출력 폴더) 목록.</summary>
        public List<FolderEntry> SourceFolders = new List<FolderEntry>();

        /// <summary>선택된 소스 폴더 인덱스. -1 이면 미선택.</summary>
        public int SelectedSourceIndex = -1;

        /// <summary>등록된 리소스 저장 폴더(프로젝트 내) 목록.</summary>
        public List<FolderEntry> OutputFolders = new List<FolderEntry>();

        /// <summary>선택된 저장 폴더 인덱스. -1 이면 미선택.</summary>
        public int SelectedOutputIndex = -1;

        // ── 저장 폴더 하위 구조 ──────────────────────────────────────

        /// <summary>스프라이트가 들어갈 하위 폴더명.</summary>
        public string SpritesSubFolder = "Sprites";

        /// <summary>RuleTile / Tile 애셋이 들어갈 하위 폴더명.</summary>
        public string TilesSubFolder = "Tiles";

        /// <summary>Tile Palette 프리팹이 들어갈 하위 폴더명.</summary>
        public string PalettesSubFolder = "Palettes";

        /// <summary>타일셋 폴더명으로 한 단계 더 묶을지 여부.</summary>
        public bool GroupByTilesetName = true;

        // ── 임포트 옵션 ──────────────────────────────────────────────

        /// <summary>Pixels Per Unit. 0 이면 가이드 권장값을 따른다.</summary>
        public int PixelsPerUnit = 0;

        public FilterMode TextureFilterMode = FilterMode.Bilinear;

        /// <summary>텍스처 압축 없이 임포트할지 여부(손맵 품질 우선).</summary>
        public bool UncompressedTextures = true;

        /// <summary>tilesheet.png 를 슬라이싱해서 쓸지, 개별 PNG 를 쓸지.</summary>
        public bool UseTileSheet = false;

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

        /// <summary>현재 선택된 소스 폴더의 절대 경로. 없으면 null.</summary>
        public string GetSelectedSourcePath()
        {
            return GetPathAt(SourceFolders, SelectedSourceIndex);
        }

        /// <summary>현재 선택된 저장 폴더의 프로젝트 상대 경로. 없으면 null.</summary>
        public string GetSelectedOutputPath()
        {
            return GetPathAt(OutputFolders, SelectedOutputIndex);
        }

        private static string GetPathAt(List<FolderEntry> entries, int index)
        {
            if (entries == null || index < 0 || index >= entries.Count)
            {
                return null;
            }

            string path = entries[index].Path;
            return string.IsNullOrEmpty(path) ? null : path;
        }

        /// <summary>중복을 피해 폴더를 등록하고, 등록된 항목의 인덱스를 반환한다.</summary>
        public static int AddFolder(List<FolderEntry> entries, string label, string path)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].Path, path, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            entries.Add(new FolderEntry(label, path));
            return entries.Count - 1;
        }

        /// <summary>설정을 기본값으로 되돌린다(등록된 폴더 포함).</summary>
        public void ResetToDefaults()
        {
            SourceFolders.Clear();
            OutputFolders.Clear();
            SelectedSourceIndex = -1;
            SelectedOutputIndex = -1;
            SpritesSubFolder = "Sprites";
            TilesSubFolder = "Tiles";
            PalettesSubFolder = "Palettes";
            GroupByTilesetName = true;
            PixelsPerUnit = 0;
            TextureFilterMode = FilterMode.Bilinear;
            UncompressedTextures = true;
            UseTileSheet = false;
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
