# 챕터 고유 원화와 프레임 애니메이션

**원화 137/137개, 캐릭터 프레임 시트 91/91종 적용 완료.** 튜토리얼부터 창세 챕터까지 포함한다.

- 원화: 몬스터 91종, 일반전·챕터 보스전·승급전 배경 46종.
- 새 애니메이션: 캐릭터별 대기·공격·피격·사망 각 4프레임, 총 1,456개 재생 프레임. 사망의 마지막 프레임은 완전히 투명한 종료 프레임이다.
- 각 캐릭터 원화를 참조해 내장 `image_gen`으로 개별 생성했다. 원본 PNG는 수정 없이 프로젝트에 복사했다.
- [원화 제작 목록·프롬프트](manifest.json) · [애니메이션 제작 목록·프롬프트](animation-manifest.json)

## 미리보기

로컬 HTTP 서버에서 [원화 갤러리](gallery.html), [동작 미리보기](animations.html), [원본 프레임 시트](sheets.html)를 연다. 동작 미리보기는 게임과 동일한 기준점·시간 설정을 사용하며, 일시정지와 프레임 단위 확인을 지원한다.

## 게임 연결

- 원화: `Assets/_Project/Resources/ChapterArt/Monsters/chNN-role.png`
- 배경: `Assets/_Project/Resources/ChapterArt/Backgrounds/chNN-role.png`
- 프레임: `Assets/_Project/Resources/ChapterArt/Animations/chNN-role_sheet.png` 및 동일 키의 JSON.
- `ChapterArtLibrary`가 챕터와 전투 종류에 맞는 원화를 선택하고, `EnemySpriteAnimator`와 `ChapterFrameAnimation`이 새 프레임을 재생한다.
- 대기 0.96초, 공격 0.68초(타격 0.24초), 피격 0.12초, 사망 0.24초. 전투 루트와 충돌체는 애니메이션 때문에 이동하지 않는다.
- 프레임 경계를 넘어 뻗는 무기·날개는 알파 연결 영역을 분석한 Sprite 메시로 분리한다. PNG 픽셀은 변경하지 않는다. 메시 적용은 실제 플레이 루프에서 수행한다.
- 챕터 전환 시 이전 챕터의 시트와 Sprite 캐시를 해제한다.
- Point 필터와 무압축을 사용한다. 원화 수입 최대 512px, 배경·프레임 시트 최대 4096px이며 원본 파일 해상도는 보존한다.

## 검증

- 원화 137개: 알파·해상도·중복 검사 통과.
- 시트 91개 / 1,456프레임: 실제 알파, 생성 원본과의 동일성, 프레임·메시 범위, 사망 종료 프레임, 클립 시간 검사 통과.
- 런타임·에디터 C# 컴파일 및 진행 규칙 12,247개 검사 통과.
- Unity Play Mode: 91종의 정밀 메시 적용, 대기·타격·피격·사망, 고정 루트, 캐시 해제 후 재로딩 검사 통과.
- 실제 전투 46개 장면에서 전용 배경과 새 프레임 사용 확인, 화면 캡처 완료.
- 실제 처치, 도전 버튼, 패배 후 재도전, 승급 후 챕터 이동, 몬스터 중복 생성 방지 검사 통과.
- 테스트 복사본의 기존 Unity 검색 인덱스 초기화 예외는 게임 검사와 무관하며, 위 검사는 종료 코드 0으로 완료됐다.

검사 도구: `check_chapter_art_files.py`, `check_chapter_animation_files.py`, `run_chapter_checks.py`. Unity 배치 검사: `ChapterFrameAnimationValidation.Run`, `ChapterArtShowcaseValidation.RunFrames` (별도 프로젝트 복사본에서 `-quit` 없이 실행).

[검증 기록](validation.json) · [창세 승급전](runtime/ch15-promotion.png) · [천계 승급전](runtime/ch12-promotion.png) · [제국 승급전](runtime/ch08-promotion.png)
