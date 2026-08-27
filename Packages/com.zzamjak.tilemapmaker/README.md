# CAT TileMapMaker

StyleStudio 로 생성한 타일맵 리소스를 Unity 에서 **한 번에** 타일맵으로 세팅해주는 에디터 패키지입니다.

폴더 하나만 지정하면 다음을 자동으로 처리합니다.

1. **스프라이트 임포트** — PPU / FullRect / Extrude 0 / Clamp / mipmap off 등 타일맵 전용 설정 일괄 적용
2. **Rule Tile 생성** — `IMPORT_GUIDE.txt` 의 blob-47 규칙표를 읽어 3x3 규칙을 자동 구성 (변형 타일은 Random 출력으로 묶음)
3. **Base Tile 생성** — `tile_base.png` 를 일반 Tile 애셋으로 생성
4. **Tile Palette 생성** — Grid + Tilemap 프리팹 + GridPalette 서브 애셋
5. **씬 구성** — `Grid / Ground / Terrain` 계층 생성, Ground 자동 채움, 선택 시 CompositeCollider2D 부착

---

## 요구 사항

| 항목 | 버전 |
|---|---|
| Unity | 6000.0 (Unity 6) 이상 |
| com.unity.2d.tilemap | 1.0.0 |
| com.unity.2d.tilemap.extras | 4.1.1 (Unity 6000.0 대응 최신) |
| com.unity.2d.sprite | 1.0.0 |

의존 패키지는 `package.json` 에 선언되어 있어 UPM 이 자동으로 설치합니다.

---

## 설치

### OpenUPM (CLI)

```bash
openupm add com.zzamjak.tilemapmaker
```

### Git URL

Unity 의 **Window > Package Manager > + > Install package from git URL...** 에 아래를 입력합니다.

```
https://github.com/zzamjak-cloud/TileMapMaker.git?path=/Packages/com.zzamjak.tilemapmaker
```

> 레포지토리 루트는 개발용 Unity 프로젝트이고 패키지는 `Packages/com.zzamjak.tilemapmaker` 에 있으므로
> `?path=` 가 반드시 필요합니다. 특정 버전을 고정하려면 뒤에 `#v0.1.0` 을 붙입니다.

### manifest.json 직접 편집

```jsonc
{
  "dependencies": {
    "com.zzamjak.tilemapmaker": "https://github.com/zzamjak-cloud/TileMapMaker.git?path=/Packages/com.zzamjak.tilemapmaker#v0.1.0"
  }
}
```

### OpenUPM 스코프 레지스트리

```jsonc
{
  "scopedRegistries": [
    {
      "name": "package.openupm.com",
      "url": "https://package.openupm.com",
      "scopes": ["com.zzamjak"]
    }
  ],
  "dependencies": {
    "com.zzamjak.tilemapmaker": "0.1.0"
  }
}
```

---

## 사용법

### 1. 창 열기

상단 메뉴 **CAT > TileMapMaker > Tilemap Importer**

### 2. 소스 폴더 등록

`+ 소스 폴더 등록` 으로 StyleStudio 가 내보낸 폴더를 등록합니다.

```
tilemap_1787805554254/
├─ IMPORT_GUIDE.txt        ← 룰타일 규칙표
├─ tilesheet.png           ← 8x8 = 64타일 시트 (선택)
└─ tiles/
   ├─ tile_00.png ~ tile_63.png
   └─ tile_base.png        ← 바닥용 베이스 타일
```

여러 폴더를 등록해 두고 라디오 버튼으로 바꿔가며 쓸 수 있습니다.
등록 즉시 검증 결과(슬롯 수 / 규칙 수 / 규칙 출처 / 권장 PPU)가 표시됩니다.

### 3. 저장 폴더 등록

`+ 저장 폴더 등록` 또는 `Project 창 선택 폴더 등록` 으로 프로젝트 내 저장 위치를 등록합니다.
이것도 여러 개 등록해 두고 필요할 때 선택하면 됩니다.

생성 구조:

```
<저장 폴더>/<타일셋명>/
├─ Sprites/    임포트된 PNG
├─ Tiles/      *_RuleTile.asset, *_BaseTile.asset
└─ Palettes/   *_Palette.prefab
```

하위 폴더명과 `타일셋 폴더명으로 한 단계 더 묶기` 여부는 창에서 변경할 수 있습니다.

### 4. 옵션 조정 후 실행

`타일맵 자동 구성 실행` 버튼을 누르면 진행률 표시와 함께 처리되고,
완료 후 결과 리포트(생성 목록 / 경고 / 오류)가 창과 콘솔에 함께 출력됩니다.

---

## 옵션

| 옵션 | 기본값 | 설명 |
|---|---|---|
| Pixels Per Unit | 0 | 0 이면 `IMPORT_GUIDE.txt` 의 권장값(보통 128)을 사용 |
| Filter Mode | Bilinear | 손맵 스타일 권장. 픽셀아트라면 Point |
| 텍스처 압축 없이 임포트 | ON | 품질 우선 |
| tilesheet.png 슬라이싱 사용 | OFF | 끄면 `tiles/` 개별 PNG 사용 (권장) |
| Rule Tile Collider | None | 충돌이 필요하면 Sprite 또는 Grid |
| Tile Palette 생성 | ON | |
| 씬에 Grid / Tilemap 구성 | ON | |
| Ground 채움 크기 | 20 x 20 | 원점 기준으로 베이스 타일을 채움 |
| Terrain 에 CompositeCollider2D 추가 | OFF | Rule Tile Collider 가 None 이 아니어야 동작 |

---

## 메뉴

| 메뉴 | 설명 |
|---|---|
| `CAT/TileMapMaker/Tilemap Importer` | 메인 창 열기 |
| `CAT/TileMapMaker/Open Tile Palette` | 유니티 Tile Palette 창 열기 |
| `CAT/TileMapMaker/Validate Selected Source Folder` | 선택된 소스 폴더 검사 결과를 콘솔에 출력 |
| `CAT/TileMapMaker/Reset Settings` | 등록 폴더 포함 전체 설정 초기화 |
| `CAT/TileMapMaker/About` | 패키지 정보 |

---

## 동작 원리

### signature 비트 규칙

`IMPORT_GUIDE.txt` 의 `sig=` 값은 8방향 이웃 비트마스크입니다.

| 비트 | 1 | 2 | 4 | 8 | 16 | 32 | 64 | 128 |
|---|---|---|---|---|---|---|---|---|
| 방향 | 상 | 우상 | 우 | 우하 | 하 | 좌하 | 좌 | 좌상 |

### Any 처리

상하좌우(변)는 항상 `This` / `Not` 으로 명시하고,
**대각은 인접한 두 변이 모두 `This` 일 때만** 명시합니다. 그 외에는 `Any`(RuleTile 규칙에 미등록)로 둡니다.

의미 없는 대각을 `This`/`Not` 으로 고정하면 매칭이 실패하기 때문이며,
이 규칙 덕분에 47개 규칙만으로 **256개 이웃 조합 전부를 중복 없이 커버**합니다.
(패키지의 EditMode 테스트가 이 커버리지를 검증합니다)

### 규칙 순서

RuleTile 은 위에서부터 먼저 일치하는 규칙을 사용하므로(first match wins),
조건이 많이 지정된 규칙을 앞쪽에 배치합니다.

### 변형 타일

같은 signature 를 가진 슬롯(예: `sig=255` → `tile_46/47/56`)은 하나의 규칙으로 묶고
`Output: Random` 으로 지정해 반복 무늬를 완화합니다.

### 규칙 표 폴백

`IMPORT_GUIDE.txt` 가 없거나 파싱에 실패한 행이 있으면
패키지에 내장된 blob-47 표에서 유도한 규칙으로 자동 대체하고 경고를 남깁니다.
표기와 `sig=` 값이 어긋나는 행도 `sig` 값을 신뢰해 내장 규칙으로 대체합니다.

---

## 주의 사항

- 소스 폴더는 프로젝트 밖이어도 됩니다. 원본은 변경하지 않고 **복사**해서 들여옵니다.
- 저장 폴더는 반드시 프로젝트의 `Assets/` 내부여야 합니다.
- 씬 구성은 `Undo` 로 되돌릴 수 있습니다.
- 임포트 도중 실패하면 이번 실행에서 생성한 애셋을 자동으로 롤백합니다.
- `2D Tilemap Extras` 패키지가 없으면 `RuleTile` 타입 자체가 없어 컴파일되지 않습니다.

---

## 개발

이 패키지는 [zzamjak-cloud/TileMapMaker](https://github.com/zzamjak-cloud/TileMapMaker)
저장소 루트의 Unity 프로젝트에 임베디드 패키지로 들어 있습니다.
저장소를 Unity 6 로 열면 Project 뷰 **Packages ▸ CAT TileMapMaker** 아래에서 바로 수정할 수 있습니다.

```
Packages/com.zzamjak.tilemapmaker/
├─ package.json
├─ Editor/
│  ├─ Import/      규칙표 파싱 · 내장 표 · 소스 폴더 검사
│  ├─ Pipeline/    임포트 스텝 (Sprite → RuleTile → Palette → Scene)
│  ├─ Settings/    ProjectSettings 에 저장되는 설정
│  ├─ UI/          메인 EditorWindow
│  ├─ Menu/        CAT/TileMapMaker 메뉴
│  └─ Utility/     애셋 경로 유틸
└─ Tests/Editor/   EditMode 테스트
```

모든 타입은 `CAT.TileMapMaker.Editor` 네임스페이스 아래에 있습니다.

---

## 라이선스

MIT — [LICENSE.md](LICENSE.md)
