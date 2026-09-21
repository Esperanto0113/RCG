# 도트 작업실 — Unity 적용 완료

Canva에서 승인받은 v2 스타일을 실제 게임 UI에 적용했습니다.

- 플레이 영역: 안전 영역의 67.5%. 배경·카메라 구도를 조정해 빈 공간을 없앴습니다.
- 하단 탭: 상태 / 강화 / 장비 / 스킬. 많은 정보는 패널 내부에서 스크롤합니다.
- 우측 상단: 기존 추가 콘텐츠 메뉴. 던전·설정의 연결과 기존 준비 중 화면을 유지했습니다.
- 스킬: 하단 탭에서 세 계열과 포인트를 보고 전체 39개 노드 트리를 엽니다. 상세 설명을 접거나 펼칠 수 있습니다.
- 픽셀 표현: 승인 시안의 PNG 스프라이트, 9-slice 테두리, Point 필터, NeoDunggeunmo 한글 비트맵 폰트. 폰트 라이선스 포함.
- 개발자 기능: Editor/Development Build에서 추가 콘텐츠 메뉴 또는 F8로 접근합니다.
- 예약 작업 `ui`: 사용자 요청으로 삭제했습니다.
- 구형 UI 정리: 기존 메뉴·정보·강화·장비 창과 전용 편집 도구를 씬에서 제거하고, 초상화·시작 장비·강화 비용을 새 UI와 플레이어 데이터로 이전했습니다.

[저장된 Canva 시안](https://www.canva.com/d/Fk_41KVIC-hm0lZ)

## 검증

초기 UI 적용본은 Unity 6000.5.0f1에서 컴파일 및 Play Mode 검증을 완료했습니다. 이후 구형 UI 정리본은 생성된 Unity C# 프로젝트 기준으로 런타임·에디터 어셈블리 컴파일을 다시 확인했습니다. Unity 배치 Play Mode 재검증은 현재 계정 사용 한도 때문에 실행이 보류된 상태입니다.

- PixelWorkshopValidation: 145개 검사 통과. 네 탭, 포인트 강화 3종, 골드 강화 8종, 장비 장착·해제·강화, 스킬 해금·장착·해제, 콘텐츠 메뉴 연결을 확인했습니다. 기존 StarterSkillsValidation도 포함합니다.
- SkillWindowValidation: 126개 검사 통과. 스킬 트리 동작, 화면 크기별 배치, 잘린 글자, 반복 열기 및 팝업 전환을 확인했습니다.
- 아래 이미지는 테스트 후 SampleScene을 새로 불러와 게임 상태를 초기화한 다음 렌더링했습니다. 자동 실행 환경에서 실제 게임 카메라와 UI 카메라를 각각 렌더링해 합성한 실행 화면입니다.
- 실제 휴대폰에서의 터치 검증 및 기기 빌드는 이번 작업에 포함하지 않았습니다.

## 적용 화면

### 상태

![상태](/Users/tung/RCG_Project/RCG/Docs/Design/ui-exploration-2026-09-18/unity-applied-2026-09-19/status.png)

### 강화

![강화](/Users/tung/RCG_Project/RCG/Docs/Design/ui-exploration-2026-09-18/unity-applied-2026-09-19/upgrade.png)

### 장비

![장비](/Users/tung/RCG_Project/RCG/Docs/Design/ui-exploration-2026-09-18/unity-applied-2026-09-19/equipment.png)

### 스킬

![스킬](/Users/tung/RCG_Project/RCG/Docs/Design/ui-exploration-2026-09-18/unity-applied-2026-09-19/skills.png)

### 추가 콘텐츠 메뉴

![추가 콘텐츠 메뉴](/Users/tung/RCG_Project/RCG/Docs/Design/ui-exploration-2026-09-18/unity-applied-2026-09-19/menu.png)

### 스킬 트리

![스킬 트리](/Users/tung/RCG_Project/RCG/Docs/Design/ui-exploration-2026-09-18/unity-applied-2026-09-19/skill-tree.png)
