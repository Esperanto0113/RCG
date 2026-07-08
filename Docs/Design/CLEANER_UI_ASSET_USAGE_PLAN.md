# 청소부 성장 게임 기본 UI 에셋 적용 계획

## 목적

장비 아이콘 작업은 잠시 미루고, 먼저 게임 전체에 반복해서 쓰일 기본 UI 에셋을 정리한다.

현재 게임은 청소부가 반지하에서 시작해 더 좋은 장소로 올라가는 성장형 방치 게임이므로, UI는 너무 판타지스럽거나 화려한 방향보다 다음 느낌을 목표로 한다.

- 현실적인데 귀여운 청소 게임
- 작은 모바일 화면에서 바로 읽히는 버튼과 수치
- 초반 반지하 분위기와 맞는 베이지/브라운/블루 중심
- 장비/뽑기/상점이 생겨도 확장 가능한 RPG식 패널 구조

## 다운로드한 에셋

모두 Kenney CC0 에셋이다. 개인/상업 프로젝트에 사용 가능하며 크레딧은 필수가 아니지만, 릴리즈 크레딧에 `Kenney / kenney.nl`을 적어두면 좋다.

원본 위치:

```text
Assets/ThirdParty/Kenney/UI/
```

다운로드한 패키지:

```text
ui-pack
- 기본 버튼, 체크박스, 슬라이더, 별, 화살표, 효과음, 폰트
- 430개 파일

ui-pack-rpg-expansion
- RPG 스타일 버튼, 패널, 인셋 패널, 진행 바, 체크/닫기 아이콘
- 85개 파일

game-icons
- 설정, 홈, 저장, 장바구니, 휴지통, 플러스, 체크, 닫기, 트로피 등 공통 아이콘
- 105개 파일

game-icons-expansion
- 추가 공통 아이콘
- 60개 파일
```

전체 PNG 수:

```text
2175
```

## 선별본 위치

Unity에서 바로 고르기 쉽도록 자주 쓸 것만 따로 복사했다.

```text
Assets/_Project/Art/UI/KenneySelected/
```

구성:

```text
Buttons
- buttonLong_beige / pressed
- buttonLong_blue / pressed
- buttonLong_brown / pressed
- buttonSquare_blue / pressed
- buttonSquare_grey / pressed

Panels
- panel_beigeLight
- panel_beige
- panel_brown
- panel_blue
- panelInset_beige
- panelInset_beigeLight

Bars
- barBack_horizontalLeft / Mid / Right
- barRed_horizontalLeft / Mid / Right
- barGreen_horizontalLeft / Mid / Right
- barBlue_horizontalLeft / Mid / Right
- barYellow_horizontalLeft / Mid / Right

Icons
- gear
- home
- save
- shoppingCart
- trashcan
- plus
- minus
- checkmark
- cross
- trophy
- star
- information
- warning
- audioOn
- audioOff

Sounds
- click-a
- click-b
- tap-a
- switch-a
```

## 현재 게임에 적용할 방식

### 1. 기본 버튼

추천:

```text
일반 강화 버튼: buttonLong_beige
중요 버튼: buttonLong_blue
위험/초기화 버튼: buttonLong_brown 또는 buttonSquare_grey
작은 아이콘 버튼: buttonSquare_blue
```

현재 `UIManager`의 골드 강화 버튼과 자유 스탯 버튼에 먼저 적용한다.

```text
공격력 강화 -> 청소력 강화
공격속도 강화 -> 작업속도 강화
회복 강화 -> 체력 회복 강화
치명타 강화 -> 완벽 청소 확률 강화
오염 관통 강화 -> 찌든 때 관통 강화
```

버튼에는 텍스트만 넣지 말고, 왼쪽에 `plus` 아이콘을 붙이면 강화 버튼이라는 의미가 바로 읽힌다.

### 2. 패널

추천:

```text
상단 HUD 배경: panel_beigeLight
스탯/강화 영역: panel_beige
중요 팝업: panel_brown
선택/강조 영역: panel_blue
작은 수치칸: panelInset_beige
```

현재 화면을 크게 나누면 다음 구조가 좋다.

```text
상단: 레벨, 골드, HP
중앙: 현재 청소 장소 / 오염물 / 진행 상태
하단: 강화 버튼 묶음
우상단: 설정 버튼
```

### 3. 게이지 바

추천:

```text
HP: red
경험치: blue
청소 진행도: green
골드/보상 진행도: yellow
```

`barBack_horizontalLeft/Mid/Right`를 배경으로 깔고, 색상 바도 `Left/Mid/Right` 세 조각으로 구성한다. 단순 구현을 먼저 할 때는 Unity `Image.Type = Sliced`로 테스트하고, 깨지면 세 조각 Image로 나누는 방식이 좋다.

### 4. 공통 아이콘

추천 매핑:

```text
gear -> 설정
home -> 시작 화면/장소 선택
save -> 저장 표시
shoppingCart -> 상점/뽑기/구매
trashcan -> 폐기/초기화
plus -> 강화
minus -> 감소
checkmark -> 확인/장착
cross -> 닫기/취소
trophy -> 보스 클리어/장소 승급
star -> 등급/평판
information -> 도움말
warning -> 재화 부족/위험 안내
audioOn/audioOff -> 사운드 설정
```

## 청소부 게임 톤에 맞게 피할 것

이번에는 기본 UI만 정리하는 단계라 아래는 당장 쓰지 않는다.

```text
cursorSword
cursorGauntlet
판타지 무기 느낌이 강한 아이콘
과하게 RPG스러운 금색 장식
```

우리 게임은 장비가 빗자루, 세제, 장갑, 작업복이므로 UI만 RPG 구조를 빌리고, 시각 언어는 생활감 있는 청소 게임 쪽으로 유지한다.

## Unity 임포트 권장값

PNG는 Unity에서 다음 기준으로 맞춘다.

```text
Texture Type: Sprite (2D and UI)
Sprite Mode: Single
Mesh Type: Full Rect
Filter Mode: Point 또는 Bilinear
Compression: None
Generate Mip Maps: Off
```

픽셀 느낌을 살릴 때는 `Point`, 부드러운 UI 버튼 느낌을 살릴 때는 `Bilinear`를 쓴다. 이 프로젝트는 기존 캐릭터/맵이 도트 느낌이 있으므로 버튼/아이콘은 우선 `Point`로 테스트한다.

## 적용 우선순위

1. 시작 화면 버튼 교체
2. 게임 화면 상단 HUD 패널 적용
3. HP/경험치/청소 진행도 바 추가 또는 교체
4. 강화 버튼에 long button + plus icon 적용
5. 설정/닫기/확인 아이콘 버튼 정리
6. 이후 장비 UI가 생기면 같은 패널/버튼 규칙을 재사용

## 다음 작업 제안

가장 먼저 할 작업은 `SampleScene`의 기존 Text/Button UI를 선별본 에셋으로 갈아입히는 것이다.

추천 첫 구현:

```text
1. Canvas 안에 상단 HUD 패널 배치
2. HP 텍스트 옆에 red bar 추가
3. Gold/Level/Point를 panelInset 안에 정렬
4. 강화 버튼 6개를 buttonLong_beige로 교체
5. 설정 버튼을 우상단 buttonSquare_blue + gear 아이콘으로 추가
```

이 작업은 게임 로직을 건드리지 않고 시각 품질만 올릴 수 있어서 안전하다.
