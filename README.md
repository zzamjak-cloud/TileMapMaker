# TileMapMaker

**CAT TileMapMaker** UPM 패키지의 개발용 저장소입니다.

레포지토리 루트는 Unity 개발 프로젝트이고, 배포되는 패키지는
[`Packages/com.zzamjak.tilemapmaker`](Packages/com.zzamjak.tilemapmaker) 에 임베디드 패키지로 들어 있습니다.

> 패키지 기능 설명 · 사용법 · 옵션은 **[패키지 README](Packages/com.zzamjak.tilemapmaker/README.md)** 를 보세요.

---

## 이 패키지를 사용하려면 (사용자)

Unity **Window > Package Manager > + > Install package from git URL...**

```
https://github.com/zzamjak-cloud/TileMapMaker.git?path=/Packages/com.zzamjak.tilemapmaker
```

버전 고정이 필요하면 뒤에 `#v0.1.0` 을 붙입니다.

OpenUPM:

```bash
openupm add com.zzamjak.tilemapmaker
```

---

## 이 저장소를 열려면 (개발자)

1. Unity **6000.0 (Unity 6)** 이상으로 저장소 루트(`TileMapMaker/`)를 프로젝트로 엽니다.
2. `Packages/manifest.json` 에 선언된 의존 패키지가 자동으로 설치됩니다.
3. Project 뷰 **Packages ▸ CAT TileMapMaker** 아래에서 코드를 바로 수정할 수 있습니다.

```
TileMapMaker/                              ← Unity 프로젝트 = 레포 루트
├─ Assets/                                 개발·테스트용 씬과 리소스
├─ ProjectSettings/
└─ Packages/
   ├─ manifest.json
   └─ com.zzamjak.tilemapmaker/            ← 배포되는 패키지
      ├─ package.json
      ├─ Editor/
      │  ├─ Import/     규칙표 파싱 · 내장 표 · 소스 폴더 검사
      │  ├─ Pipeline/   Sprite → RuleTile → Palette → Scene
      │  ├─ Settings/   ProjectSettings 에 저장되는 설정
      │  ├─ UI/         메인 EditorWindow
      │  ├─ Menu/       CAT/TileMapMaker 메뉴
      │  └─ Utility/
      ├─ Tests/Editor/  EditMode 테스트
      └─ README.md
```

모든 타입은 `CAT.TileMapMaker.Editor` 네임스페이스 아래에 있고,
에디터 메뉴는 `CAT/TileMapMaker/` 아래에 등록됩니다.

### 테스트 실행

`Packages/manifest.json` 의 `testables` 에 패키지가 등록되어 있으므로
**Window > General > Test Runner > EditMode** 에서 바로 실행할 수 있습니다.

### 릴리스

1. `Packages/com.zzamjak.tilemapmaker/package.json` 의 `version` 을 올립니다.
2. `Packages/com.zzamjak.tilemapmaker/CHANGELOG.md` 에 변경 사항을 기록합니다.
3. `vX.Y.Z` 태그를 만들어 푸시합니다.

---

## 라이선스

MIT — [LICENSE.md](Packages/com.zzamjak.tilemapmaker/LICENSE.md)
