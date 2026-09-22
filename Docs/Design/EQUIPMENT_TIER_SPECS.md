# 장비 1~10단계 스펙 v1

초기 밸런스안이며 실전 난이도에 따른 튜닝은 별도입니다. 기존 1단계 4종의 수치는 유지합니다.

- `equipmentTier`: 아트와 스펙의 1~10단계. 기존 `grade` 5등급과 독립적입니다.
- 호환용 grade: 2=Uncommon, 3=Rare, 4=Epic, 5~10=Legendary. 기존 합성 체계는 변경하지 않습니다.
- 신규 36종은 TierSpecs 폴더에 저장하며 icon과 synthesisResult는 비웁니다.
- 드롭 풀, 시작 인벤토리, 씬, 프리팹에는 연결하지 않습니다. minStage는 향후 드롭 연결 시 사용할 초기 조건입니다.
- 공격속도는 초당 공격 횟수 가산, 재생은 HP/초, 치명타와 방어 무시는 퍼센트포인트 가산입니다.
- 강화는 기존 방식인 기본 옵션 × (1 + 강화 레벨 × 0.1)을 사용합니다. 치명타 확률·방어 무시는 기존 PlayerStats에서 최종 100으로 제한됩니다.

| 단계 | 최소 스테이지 | 도구: 공격력 / 치피 | 세제: 관통 / 치확 | 장갑: 방어 / 재생 / 공속 | 작업복: HP / 방어 |
|---|---|---|---|---|---|
| 1 | 1 | 5 / 0%p | 1%p / 0.5%p | 2 / 0.2 / 0 | 30 / 0 |
| 2 | 5 | 12 / 0%p | 2%p / 1%p | 4 / 0.4 / 0 | 70 / 0 |
| 3 | 10 | 24 / 3%p | 3.5%p / 1.5%p | 7 / 0.7 / 0.02 | 140 / 1 |
| 4 | 20 | 42 / 6%p | 5%p / 2.5%p | 11 / 1.1 / 0.04 | 250 / 2 |
| 5 | 35 | 68 / 10%p | 7%p / 3.5%p | 16 / 1.6 / 0.07 | 410 / 4 |
| 6 | 55 | 105 / 15%p | 9.5%p / 5%p | 23 / 2.3 / 0.1 | 640 / 7 |
| 7 | 80 | 160 / 21%p | 12.5%p / 6.5%p | 32 / 3.2 / 0.14 | 960 / 11 |
| 8 | 110 | 235 / 28%p | 16%p / 8%p | 44 / 4.4 / 0.19 | 1400 / 16 |
| 9 | 150 | 340 / 36%p | 20%p / 10%p | 59 / 5.9 / 0.25 | 2000 / 23 |
| 10 | 200 | 480 / 45%p | 25%p / 12%p | 78 / 7.8 / 0.32 | 2800 / 32 |

## 개별 장비

검증: Unity 6000.5.0f1 별도 복사본에서 1,997개 검사 통과. 신규 36종의 옵션·분류·이미지 미참조, 장착/강화/해제의 최종 능력치, 재계산 시 중복 누적 방지, 체력 비율 유지, 기존 5등급 합성을 확인했습니다. 재실행 진입점은 `EquipmentTierSpecsValidation.Run`입니다. 전투 난이도나 드롭 빈도에 대한 밸런스 검증은 아직 하지 않았습니다.

| 단계 | 이름 | 데이터 파일 |
|---|---|---|
| 2 | 튼튼한 빗자루 | Assets/_Project/Data/Equipment/TierSpecs/tool_sturdy_broom.asset |
| 2 | 산뜻한 다목적 세제 | Assets/_Project/Data/Equipment/TierSpecs/detergent_multipurpose.asset |
| 2 | 두꺼운 고무장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_thick_rubber.asset |
| 2 | 새 면 앞치마 | Assets/_Project/Data/Equipment/TierSpecs/workwear_cotton_apron.asset |
| 3 | 넓은 바닥솔 | Assets/_Project/Data/Equipment/TierSpecs/tool_wide_floor_brush.asset |
| 3 | 고농축 얼룩 세제 | Assets/_Project/Data/Equipment/TierSpecs/detergent_stain_concentrate.asset |
| 3 | 미끄럼 방지 장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_grip_rubber.asset |
| 3 | 방수 작업 앞치마 | Assets/_Project/Data/Equipment/TierSpecs/workwear_waterproof_apron.asset |
| 4 | 교체형 정밀 바닥솔 | Assets/_Project/Data/Equipment/TierSpecs/tool_modular_floor_brush.asset |
| 4 | 전문 탈지 세제 | Assets/_Project/Data/Equipment/TierSpecs/detergent_professional_degreaser.asset |
| 4 | 내화학 보호 장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_chemical_guard.asset |
| 4 | 강화 작업 조끼 | Assets/_Project/Data/Equipment/TierSpecs/workwear_reinforced_vest.asset |
| 5 | 전문가 광폭 브러시 | Assets/_Project/Data/Equipment/TierSpecs/tool_expert_wide_brush.asset |
| 5 | 프리미엄 농축 세제 | Assets/_Project/Data/Equipment/TierSpecs/detergent_premium_concentrate.asset |
| 5 | 전문가 보호 장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_expert_protection.asset |
| 5 | 전문가 작업복 | Assets/_Project/Data/Equipment/TierSpecs/workwear_expert_coverall.asset |
| 6 | 전동 회전 브러시 | Assets/_Project/Data/Equipment/TierSpecs/tool_motor_brush.asset |
| 6 | 강력 거품 세제 | Assets/_Project/Data/Equipment/TierSpecs/detergent_foam_power.asset |
| 6 | 충격 흡수 장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_shock_guard.asset |
| 6 | 고성능 작업복 | Assets/_Project/Data/Equipment/TierSpecs/workwear_utility_coverall.asset |
| 7 | 산업용 듀얼 브러시 | Assets/_Project/Data/Equipment/TierSpecs/tool_twin_rotor.asset |
| 7 | 산업용 정화 세제 | Assets/_Project/Data/Equipment/TierSpecs/detergent_industrial_purifier.asset |
| 7 | 중작업 보호 장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_heavy_duty.asset |
| 7 | 밀폐형 보호 작업복 | Assets/_Project/Data/Equipment/TierSpecs/workwear_sealed_suit.asset |
| 8 | 백금 정밀 브러시 | Assets/_Project/Data/Equipment/TierSpecs/tool_platinum_brush.asset |
| 8 | 백금 정화제 | Assets/_Project/Data/Equipment/TierSpecs/detergent_platinum_formula.asset |
| 8 | 백금 보호 장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_platinum_guard.asset |
| 8 | 백금 작업 슈트 | Assets/_Project/Data/Equipment/TierSpecs/workwear_platinum_suit.asset |
| 9 | 흑요석 정화 브러시 | Assets/_Project/Data/Equipment/TierSpecs/tool_obsidian_sweeper.asset |
| 9 | 흑요석 정화액 | Assets/_Project/Data/Equipment/TierSpecs/detergent_obsidian_elixir.asset |
| 9 | 흑요석 수호 장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_obsidian_guard.asset |
| 9 | 흑요석 수호 작업복 | Assets/_Project/Data/Equipment/TierSpecs/workwear_obsidian_guard.asset |
| 10 | 무지개 정화 빗자루 | Assets/_Project/Data/Equipment/TierSpecs/tool_prismatic_broom.asset |
| 10 | 무지개 만능 정화제 | Assets/_Project/Data/Equipment/TierSpecs/detergent_prismatic_formula.asset |
| 10 | 무지개 수호 장갑 | Assets/_Project/Data/Equipment/TierSpecs/gloves_prismatic_guard.asset |
| 10 | 무지개 청소왕 작업복 | Assets/_Project/Data/Equipment/TierSpecs/workwear_prismatic_master.asset |
