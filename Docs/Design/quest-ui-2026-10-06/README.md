# 퀘스트·업적 UI

2026-10-13 변경: 일반 방치 보상은 접속 시 자동 표시하는 독립 창으로 분리되었습니다. 별도 메뉴 항목은 없으며 퀘스트 하단에는 모두 수령 버튼만 남습니다. 아래는 10월 8일 구현 기록이며 최신 화면은 [방치 보상 분리 작업](../idle-reward-2026-10-13/README.md)을 참조하세요.

브랜치: SKILL. 기존 도트 작업실 프레임, NeoDunggeunmo 한글 폰트 및 ContentPopupUI를 사용합니다.

- Canva 시안: https://www.canva.com/d/mRYmB1X_U-qpOo5 (`DAHXM3PiMWI`, 일일·주간·업적 3페이지).
- Canva 제작 방식: 현재 게임 UI를 검토해 직접 구성한 벡터 PDF를 Canva 플러그인으로 편집 가능한 디자인으로 가져왔습니다. 시안 수치는 설명용 예시이며, Unity 화면은 QuestManager의 실제 데이터를 표시합니다.
- UI 소유 파일: `Assets/_Project/Scripts/UI/QuestWindowUI.cs`, `ContentMenuUI.cs`.
- 런타임 계약: `Docs/Design/QUEST_RUNTIME_API.md`. Quest 기능·저장·전투 코드는 이 작업에서 수정하지 않습니다.
- 메뉴에서 퀘스트·업적 진입, 일일·주간 12개 과제, 4개 활약도 단계 상세/수령, 전체 수령, 계열 업적/스킬 포인트, 잔액/리셋 시간, 일반 방치 수당 수령을 연결합니다.
- 검증 진입점: `QuestWindowValidation.Run` (Unity batchmode, GPU 사용, `-quit` 생략). 배치 모드에서 실제 사용자 저장을 사용하지 않는 Manager의 설정을 따릅니다.

2026-10-08 완료: UI 작성 및 실제 API 통합, 실행 검증 완료. 진입 경로는 **우측 상단 메뉴 → 퀘스트 · 업적**입니다.

일일·주간 보상 패널과 하단 버튼 주변 여백을 줄여 첫 화면에 과제 목록이 더 보이도록 조정했습니다. 버튼 높이는 논리 좌표 기준 최소 44를 유지하며, 전체 보드는 세로로 스크롤됩니다. 하단 방치 수당·모두 수령 버튼은 고정됩니다.

## 실제 Unity 화면

캡처에는 검증용 메모리 데이터를 사용했습니다. 레벨·잔액·진행도는 사용자 저장 상태가 아닙니다. Canva 3페이지는 디자인 시안이며, 최종 구현의 간격과 방치 수당 버튼은 아래 Unity 캡처가 기준입니다.

- [일일 수령 중](runtime/daily-ready.png), [일일 전체 수령 후](runtime/daily.png), [목록 최하단](runtime/daily-bottom.png)
- [주간](runtime/weekly.png)
- [쓸기 업적](runtime/achievements-sweep.png), [닦기 업적](runtime/achievements-wipe.png), [뿌리기 업적](runtime/achievements-spray.png)

## 검증 결과

Unity 6000.5.0f1, `QuestWindowValidation.Run`: **786개 검사 통과, 종료 코드 0**. 이전 470개 검사에서 개별 수령·방치 수당·단계별 상세·여러 업적 단계 수령 검사를 추가했습니다. 숫자는 각 화면의 텍스트 검사도 포함합니다.

- 메뉴 항목 1개, 재진입 시 UI 재사용, 일일·주간 각 12개 과제.
- 개별 3개 수령으로 활약도 30, 선택한 25단계 보상 수령, 전체 수령으로 활약도 100 및 일일 반짝 30·입장권 1장.
- 이미 받은 보상과 방치 수당의 중복 수령 비활성화, 실제 방치 수당 지급 후 누적 시간 초기화.
- 쓸기 업적의 완료된 2개 단계를 한 번에 수령, 쓸기·닦기·뿌리기 전환.
- 단계별 보상 설명과 한국어 텍스트 잘림, 650×840·360×620·908×380 콘텐츠 영역의 스크롤 및 가로 넘침 검사.

결과: [검사 기록](validation-results.txt), [검증 소스 SHA-256](validated-source-sha256.json).

검증 복제본은 `/private/tmp/rcg-quest-ui-final-20261008`, 전체 로그는 `/tmp/rcg-quest-ui-final-20261008.log`입니다. 복제본의 Assets/Packages/ProjectSettings/Library에서 실행했고 원본에는 결과 PNG와 검사 기록만 복사했습니다. 배치 모드이며 SavePathOverride를 지정하지 않아 사용자 저장을 읽거나 쓰지 않습니다. 실행 중 Unity Editor의 QuickSearch 인덱스 시작 코드에서 `ArgumentOutOfRangeException`이 1회 발생했으나 프로젝트 스크립트 예외·컴파일 오류는 없었고 UI 검사는 모두 완료됐습니다. 편집기 검색 인덱스 문제는 이번 UI 변경 범위 밖입니다.

## 기존 폰트 변경 확인

`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset`의 기존 변경은 임의로 되돌리거나 정리하지 않았습니다. 이전 `/tmp/rcg-quest-ui-validation.log`의 7350행에 `Clearing [LiberationSans SDF - Fallback] dynamic font asset data.`가 기록되어 있으며, `QuestWindowValidation.Finish` → Unity 종료 → TMP 콜백 스택과 7368행 재임포트 기록이 이어집니다. 앞선 원본 프로젝트 검증 종료에서 TMP가 파일을 갱신한 근거입니다. 현재 diff에는 Unity 직렬화 버전/필드 변경 및 빈 아틀라스 초기화가 포함되어 있고, 모든 diff가 그 실행에서 처음 생겼는지까지는 이전 파일 스냅샷이 없어 단정하지 않습니다.

브랜치 SKILL을 유지했으며 커밋하지 않았습니다. 퀘스트 저장·전투 처리 및 스킬 기능 파일은 이 UI 작업에서 수정하지 않았습니다.
