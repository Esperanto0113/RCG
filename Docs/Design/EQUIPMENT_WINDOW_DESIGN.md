# 장비 창 설계

## 목표

장비 창은 플레이어가 얻은 청소 장비를 보고, 장착하고, 현재 성장 방향을 이해하는 화면이다.

1차 목표는 복잡한 강화/분해보다 다음 기능을 먼저 완성하는 것이다.

```text
보유 장비 보기
장비 4슬롯 확인
장비 상세 보기
장착 / 해제
장비 스탯이 플레이어 최종 스탯에 반영되는 것 확인
```

## 현재 코드 기준

이미 있는 장비 슬롯:

```text
CleaningTool = 청소도구
Detergent = 세제
Gloves = 장갑
Workwear = 작업복
```

이미 있는 등급:

```text
Common
Uncommon
Rare
Epic
Legendary
```

이미 있는 장비 스탯:

```text
AttackPower
AttackSpeed
MaxHP
Defense
HPRegen
CriticalChance
CriticalDamage
ArmorIgnoreRate
```

장비 데이터는 `EquipmentData`, 플레이어가 가진 장비는 `OwnedEquipment`, 장착 관리는 `EquipmentManager`가 맡는다.

## 화면 구조

장비 창은 기존 `itemPanel` 안에 들어가는 것이 가장 자연스럽다.

```text
┌──────────────────────┐ ┌──────────────────────────────┐
│ 장착 장비             │ │ 인벤토리                      │
├──────────────────────┤ ├──────────────────────────────┤
│ [청소도구]   [세제]   │ │ [전체][도구][세제][장갑][복장] │
│                      │ │                              │
│ [장갑]       [작업복] │ │ [ ] [ ] [ ] [ ]              │
│                      │ │ [ ] [ ] [ ] [ ]              │
│ 선택 장비 요약        │ │ [ ] [ ] [ ] [ ]              │
│ - 이름 / 옵션 / 등급  │ │                              │
│                      │ │ 8 / 25        [장착] [해제]   │
└──────────────────────┘ └──────────────────────────────┘
```

최종 기준은 왼쪽 장착 슬롯, 오른쪽 인벤토리다. 참고 이미지는 구조만 가져오고, 장비 부위는 현재 코드의 4슬롯만 사용한다.

```text
왼쪽: 장착 중인 4슬롯 + 선택 장비 요약
오른쪽: 필터 + 보유 장비 그리드 + 장착/해제 버튼
```

미리보기:

```text
Docs/Design/equipment_window_left_right_mockup.png
```

## 장착 슬롯

왼쪽 패널의 슬롯은 2x2 그리드로 배치한다.

```text
청소도구 | 세제
장갑     | 작업복
```

각 슬롯 표시:

```text
슬롯 이름
장비 아이콘
장비 이름
등급 색 테두리
강화 레벨
```

비어 있는 경우:

```text
아이콘: 흐린 + 또는 슬롯 기본 그림
문구: 비어 있음
```

추천 아이콘:

```text
청소도구: tool_old_broom_unified_128
세제: detergent_cheap_lemon_unified_128
장갑: gloves_thin_rubber_unified_128
작업복: workwear_faded_apron_unified_128
```

## 상세 패널

장비를 누르면 왼쪽 아래 요약 패널에 표시한다. 처음에는 상세 팝업을 따로 열지 않고, 장착 화면 안에서 바로 읽히게 한다.

표시 정보:

```text
장비 이름
등급
슬롯
설명
강화 레벨
옵션 목록
```

왼쪽 아래 요약 패널은 공간이 작으므로 1차에서는 아래 정보만 우선 표시한다.

```text
선택: 낡은 빗자루
청소력 +5 / 일반
```

나중에 장비 옵션이 늘어나면 장비 카드를 길게 누르거나 `상세` 버튼을 눌러 별도 팝업을 띄운다.

옵션 표시 예시:

```text
청소력 +5
오염 관통 +1%
완벽 청소 확률 +0.5%
방어력 +2
회복력 +0.2/s
```

현재 코드 스탯명을 화면에 그대로 쓰지 말고 청소 게임 용어로 바꾼다.

```text
AttackPower -> 청소력
AttackSpeed -> 작업속도
MaxHP -> 체력
Defense -> 오염 저항
HPRegen -> 회복력
CriticalChance -> 완벽 청소 확률
CriticalDamage -> 완벽 청소 효과
ArmorIgnoreRate -> 찌든 때 관통
```

## 버튼

상세 패널 아래에 버튼을 둔다.

```text
장착
해제
```

1차에서는 강화 버튼은 비활성 또는 미표시한다.

```text
강화
분해
잠금
```

이 셋은 나중에 장비 성장 구조가 정해진 뒤 붙인다.

## 보유 장비 목록

보유 장비는 오른쪽 패널에 그리드로 표시한다.

각 장비 카드:

```text
아이콘
등급 테두리
장비 이름 1줄
강화 레벨
장착 중 표시
```

필터:

```text
전체
청소도구
세제
장갑
작업복
```

현재 추천 그리드:

```text
4열 x 3행 표시
아래로 스크롤
하단에 보유 수량 표시: 8 / 25
```

정렬은 1차에서 만들지 않아도 된다. 나중에 필요하면 다음 순서로 붙인다.

```text
등급 높은 순
스테이지 높은 순
강화 높은 순
최근 획득 순
```

## 등급 색

기존 장비 등급을 UI 색으로 통일한다.

```text
Common: 흰색 / 연회색
Uncommon: 초록
Rare: 파랑
Epic: 보라
Legendary: 주황
```

현재 1스테이지 장비는 전부 Common이므로 처음에는 연회색 테두리만 있어도 된다.

## 사용할 UI 에셋

이미 받은 Kenney 선별본을 우선 사용한다.

```text
Assets/_Project/Art/UI/KenneySelected/Panels/panel_beigeLight.png
Assets/_Project/Art/UI/KenneySelected/Panels/panel_beige.png
Assets/_Project/Art/UI/KenneySelected/Panels/panelInset_beige.png

Assets/_Project/Art/UI/KenneySelected/Buttons/buttonLong_beige.png
Assets/_Project/Art/UI/KenneySelected/Buttons/buttonLong_blue.png
Assets/_Project/Art/UI/KenneySelected/Buttons/buttonSquare_blue.png

Assets/_Project/Art/UI/KenneySelected/Icons/checkmark.png
Assets/_Project/Art/UI/KenneySelected/Icons/cross.png
Assets/_Project/Art/UI/KenneySelected/Icons/plus.png
```

버튼 규칙:

```text
장착: buttonLong_blue
해제: buttonLong_beige
닫기/취소: buttonSquare_grey 또는 cross icon
```

## 1차 구현 범위

처음 만들 장비 창은 이 정도면 충분하다.

```text
EquipmentWindowUI
- EquipmentManager 참조
- 슬롯 4개 갱신
- 인벤토리 목록 갱신
- 장비 선택 처리
- 장착/해제 버튼 처리

EquipmentSlotView
- 슬롯 이름
- 장비 아이콘
- 장비 이름
- 등급 테두리

EquipmentInventoryItemView
- 보유 장비 카드 표시
- 클릭 시 상세 패널에 전달

EquipmentDetailPanel
- 선택 장비 상세 정보 표시
- 장착/해제 버튼 표시
```

1차에서는 저장, 강화, 분해, 정렬은 하지 않는다.

## 빈 상태

보유 장비가 없을 때:

```text
아직 장비가 없습니다
오염물을 청소하거나 보스를 클리어하면 장비를 얻을 수 있습니다
```

장비를 선택하지 않았을 때:

```text
장비를 선택해 주세요
```

아이콘이 없는 장비:

```text
슬롯 기본 아이콘 표시
```

## 연결 흐름

장비 카드 클릭:

```text
EquipmentInventoryItemView 클릭
-> EquipmentWindowUI.SelectEquipment(ownedEquipment)
-> EquipmentDetailPanel.Refresh(ownedEquipment)
```

장착 버튼:

```text
EquipmentManager.Equip(selectedEquipment)
-> EquipmentWindowUI.RefreshAll()
-> UIManager.RefreshStatsUI()
```

해제 버튼:

```text
EquipmentManager.Unequip(selectedEquipment.data.slot)
-> EquipmentWindowUI.RefreshAll()
-> UIManager.RefreshStatsUI()
```

## 다음 작업

다음 단계는 실제 UI 프리팹 또는 씬 오브젝트를 만들고, 위 구조에 맞는 스크립트를 붙이는 것이다.

추천 순서:

```text
1. itemPanel 안에 장비 창 레이아웃 만들기
2. 장착 슬롯 4개 배치
3. 상세 패널 배치
4. 보유 장비 그리드 배치
5. EquipmentWindowUI 스크립트 작성
6. 1스테이지 장비 4개에 icon Sprite 연결
7. Unity에서 장착/해제 테스트
```
