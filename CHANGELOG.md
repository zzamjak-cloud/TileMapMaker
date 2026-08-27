# Changelog

이 프로젝트의 모든 주요 변경 사항을 기록합니다.
형식은 [Keep a Changelog](https://keepachangelog.com/ko/1.1.0/) 를 따르며
[Semantic Versioning](https://semver.org/lang/ko/) 을 사용합니다.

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
