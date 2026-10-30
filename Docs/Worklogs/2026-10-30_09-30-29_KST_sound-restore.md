# 작업 내역서: 음원 복원

- 완료 시각: 2026-10-30 09:30:29 KST
- 작업자: Claude Code (Opus 5.5)
- 요청: 다른 PC에서 복구한 `D:\06.Sounds`로 `Assets/06.Sounds` 음원을 복원(참조가 깨지지 않게)
- 상태: 완료

## 결정

- 참조 보존을 위해 `.meta`는 복사하지 않고 오디오 파일 27개만 복사했다.
- 복사 전 검증: D: 쪽 `.meta` 29개(폴더 2 + 파일 27)가 프로젝트와 바이트 단위로 같음(GUID 동일). 오디오 27개의 SHA-256이 저장소 LFS 포인터의 oid와 모두 일치(27/27) — 원래 커밋된 바로 그 파일.

## 변경 내용

- `Assets/06.Sounds/BGM` 7개, `Assets/06.Sounds/SFX` 20개를 LFS 포인터 텍스트에서 실제 음원으로 교체.
- Git 기준 내용 변경 없음: LFS clean 결과 포인터가 커밋과 같아 `git add` 후 스테이징된 변경 0. 실제 파일은 로컬 LFS 캐시(`.git/lfs/objects`)에 들어갔다.
- 이 작업 내역서 추가.

## 검증

Unity 6000.3.22f1 배치 모드.

- EditMode 137/137, PlayMode 9/9. 그동안 LFS 음원 때문에 실패하던 `CurrentGameAssets_HaveSingleMainSceneAndThirtyVariants`, `MainScene_UsesRoundedUiAndStartsReproducibleLegacyCombination`, `Music_UsesSymbolThemeForIntroAndResumesEachStageFromPausedPosition` 모두 통과.

## 남은 위험과 다음 작업

- 청감 확인(실제 재생 소리)은 하지 않았다.
- 원격 저장소의 LFS 객체 존재 여부는 확인하지 않았다. 다른 PC에서 클론 시 음원이 비면 이 PC에서 `git lfs push --all origin`으로 올릴 수 있다(사용자 판단).
- 작업 중 생긴 미추적 `.husky/post-checkout`, `post-commit`, `post-merge`, `pre-push`는 사용자 파일로 보고 건드리지 않았다.

## Git

- HEAD `d9b0764`. 이 작업 내역서만 main에 커밋. push하지 않음.
