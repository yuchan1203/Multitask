# 작업 내역서: SVG 스프라이트 Inspector 안내 문구 조사

- 완료 시각: 2026-10-27 18:16:42 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: 스프라이트 클릭 시 "The Vector Graphics package (com.unity.vectorgraphics) is required for this asset type." 문구 설명
- 상태: 완료 (조사만)

## 결정

- 변경 없음. 패키지 설치 여부는 사용자 결정으로 남겼다.

## 변경 내용

- 이 작업 내역서 추가.

## 검증

- `Packages/manifest.json`에는 내장 모듈 `com.unity.modules.vectorgraphics` 1.0.0만 있고 `com.unity.vectorgraphics` 패키지는 없다.
- SVG `.meta`는 `ScriptedImporter`, `svgType: 1`(Textured Sprite)로 정상 임포트 설정을 갖고 있고, 그동안 EditMode/PlayMode 테스트에서 스프라이트가 정상 로드됐다.
- 결론: 임포트·실행은 내장 모듈이 처리하고, SVG 임포트 설정 Inspector 화면은 별도 패키지에 있어 미설치 시 안내 문구만 보인다.

## 남은 위험과 다음 작업

- SVG 임포트 설정을 에디터에서 바꾸려면 Package Manager로 `com.unity.vectorgraphics`를 설치해야 한다. 설치 후 `RuntimeSvgAssets_UseTexturedSpriteUiImportPolicy` 테스트로 설정 유지 확인 권장.

## Git

- HEAD `d9b0764`. 커밋하지 않음.
