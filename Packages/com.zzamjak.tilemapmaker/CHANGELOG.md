# Changelog

이 프로젝트의 모든 주요 변경 사항을 기록합니다.
형식은 [Keep a Changelog](https://keepachangelog.com/ko/1.1.0/) 를 따르며
[Semantic Versioning](https://semver.org/lang/ko/) 을 사용합니다.

## [0.2.1] - 2026-08-28

### Fixed
- `author.name` 을 `zzamjak-cloud` 에서 `zzamjak` 으로 수정. Unity Package Manager 가
  author 이름으로 패키지를 묶기 때문에, 다른 `com.zzamjak.*` 패키지들과 같은 그룹으로
  표시되지 않고 별도 그룹으로 떨어지는 문제가 있었다.

## [0.2.0] - 2026-08-27

### Changed
- 소스 / 저장 폴더 UI 를 **드래그 앤 드롭 + 폴더 아이콘 버튼** 단일 필드로 교체.
  용도가 불분명했던 라벨 입력 칸과 등록 목록, `+ 저장 폴더 등록` / `Project 창 선택 폴더 등록`
  두 버튼을 없앴다. 경로 직접 입력도 가능하다.
- `Pixels Per Unit` 기본값을 100 으로 변경(기존 0 = 가이드 권장값 사용).
- Tile Palette 와 씬 Grid 의 `cellSize` 를 `타일 픽셀 ÷ PPU` 로 자동 계산.
  PPU 100 + 128px 타일에서 타일이 겹치는 문제를 방지한다.

### Removed
- `타일셋 폴더명으로 한 단계 더 묶기` 옵션. 저장 폴더에 지정한 위치가 곧 생성 위치다.
- `tilesheet.png` 슬라이싱 모드. `tiles/` 에 이미 개별 PNG 가 있어 불필요했다.
  이에 따라 `com.unity.2d.sprite` 의존성과 `Unity.2D.Sprite.Editor` 어셈블리 참조도 제거.

### Fixed
- `tiles/` 폴더가 없을 때 명확한 오류 메시지를 표시한다.

## [0.1.0] - 2026-08-27

### Added
- StyleStudio 타일셋 폴더를 자동으로 Unity 타일맵으로 구성하는 임포트 파이프라인
- `IMPORT_GUIDE.txt` 규칙표 파서 및 blob-47 내장 폴백 표
- 타일맵 전용 스프라이트 임포트 설정 일괄 적용 (FullRect / Extrude 0 / Clamp / mipmap off)
- `tilesheet.png` 그리드 슬라이싱 모드 (ISpriteEditorDataProvider)
- Rule Tile 자동 생성 (변형 타일 Random 출력 그룹핑, 256 이웃 조합 커버리지 검증 포함)
- `tile_base.png` 기반 Base Tile 생성
- Tile Palette 프리팹 + GridPalette 서브 애셋 생성
- 씬 `Grid / Ground / Terrain` 자동 구성 및 CompositeCollider2D 옵션
- 소스 폴더 / 리소스 저장 폴더 다중 등록 UI
- `CAT/TileMapMaker` 상단 메뉴
- 실패 시 생성 애셋 자동 롤백
- 파서 및 규칙 커버리지 EditMode 테스트
