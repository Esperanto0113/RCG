# 도트 UI 아이콘 적용

2026-10-15 사용자 요청에 따라 스킬을 제외한 공통 아이콘 13종과 자격증 17종, 총 30종을 Unity Resources에 적용했습니다.

- 골드: 사용자 승인한 수정안 03의 둥근 동전과 얇은 옆면.
- 강화: 마지막으로 검토한 위쪽 꺾쇠 두 개. 망치 후보는 사용하지 않았습니다.
- 설정: 하나로 이어진 회색 톱니바퀴.
- 나머지 27종: 검토본 03의 상태·장비·메뉴·퀘스트·잠금·승급 아이콘 및 자격증.

`Assets/_Project/Resources/UI/PixelWorkshop/`의 해당 PNG만 교체했습니다. 기존 파일명·이미지 크기와 `.meta`의 GUID를 그대로 유지하여 기존 UI 참조를 사용합니다. 30개 가져오기 설정은 Sprite, Point 필터, mipmap 비활성화, 기본 압축 없음이며 활성화된 플랫폼 덮어쓰기가 없습니다.

스킬 전용 아이콘 `px-skill`, `px-sweep`, `px-wipe`, `px-spray`, 패널 프레임, 캐릭터·장비·펫 그림, 씬·데이터·게임 로직은 변경하지 않았습니다. 공통 골드·상태·강화·잠김 아이콘을 재사용하는 패시브 노드나 스킬 빈칸에도 동일한 새 공통 그림이 표시됩니다.

## 원본 보관과 복원

교체 전 PNG 30개와 `.meta` 30개를 Assets 밖의 `Trash/ui-icons-before-2026-10-15/`에 복사해 보관했습니다. `backup-manifest.json`에는 원본·적용본 해시와 대응 경로가 있습니다. 되돌릴 때는 해당 폴더의 PNG를 기존 Resources 경로로 복사하면 됩니다. 적용 시 `.meta`는 변경하지 않았습니다.

`application.json`은 실제 적용한 원본의 경로, 최종 해시, 기존 해시 및 메타 해시를 기록합니다. 강화는 검토본 03의 망치 PNG 대신 `../ui-upgrade-chevron-2026-10-15/png/px-upgrade.png`를 선택했습니다. 과거 시안 폴더와 ZIP은 당시의 검토 기록이며 최종 적용 목록은 이 파일이 기준입니다.

## 검증

적용한 30개 PNG가 선택한 제작본과 일치하고 모든 기존 메타 파일, 제외한 스킬·프레임 파일이 그대로인지 확인했습니다. Unity 6000.5.0f1의 기존 `WorkshopRefreshValidation.Run` 검사 **361개 통과, 종료 코드 0**. 실제 렌더링 결과에서 동전·강화 탭·상태·장비·잠금·자격증 표시를 확인했습니다.

실행은 `/private/tmp/rcg-ui-refresh-20261014` 복제본에서 진행했습니다. 사용자 플레이 저장은 사용하지 않았습니다. [플레이 화면](runtime/play.png), [강화 화면](runtime/upgrade-gold.png), [승급 화면](runtime/promotion.png)과 프로필·스킬 화면을 `runtime/`에 보관했습니다. `validation-results.txt`는 실행 결과와 자산 비교 기록입니다. 전체 로그는 `/tmp/rcg-icons-20261015-unity.log`입니다.

복제본 Unity 검색 인덱스의 기존 `UnityEditor.Search.SearchDatabase` 시작 예외가 한 번 기록되었습니다. 프로젝트 C# 컴파일 오류와 UI 검증 실패는 없으며 모든 캡처가 생성되었습니다.
