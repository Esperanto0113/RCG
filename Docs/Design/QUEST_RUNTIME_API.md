# 퀘스트 UI 연결 계약

기능 파일은 메인 작업 소유. UI 작업은 `QuestWindowUI.cs`, `ContentMenuUI.cs` 및 시각 리소스를 담당합니다. 브랜치 SKILL.

## 공개 API (전역 네임스페이스)

- `QuestManager.Instance` : 플레이어에 자동 생성되는 컴포넌트. 없으면 UI에서 player.gameObject.AddComponent<QuestManager>() 가능.
- `event Action Changed` : 진행/수령/기간 변경. UI는 구독 해제도 처리.
- `string LastError`, `string LastNotice` : 저장 실패 및 초기화 자동 지급 안내.
- `long Sparkles`, `int DungeonTickets` : 반짝/던전 입장권 잔액.
- `int Activity(QuestPeriod period)` : Daily/Weekly 0~100.
- `List<QuestRowView> GetQuests(QuestPeriod period)` : id,title,description,progress(double),target(double),claimed(bool),complete(bool),activity(int).
- `List<QuestMilestoneView> GetMilestones(QuestPeriod period)` : threshold(int),description(string),unlocked(bool),claimed(bool).
- `List<AchievementRowView> GetAchievements(SkillCategory category)` : id,title,description,progress(double),target(double),tier(int, 1부터),tierCount(int),points(int),complete(bool),claimed(bool). 완료한 모든 단계 수령 시 claimed=true.
- `bool ClaimQuest(QuestPeriod period,string id)`, `bool ClaimMilestone(QuestPeriod period,int threshold)`, `bool ClaimAchievement(string id)`, `void ClaimAll(QuestPeriod period)`.
- `TimeSpan TimeUntilReset(QuestPeriod period)` : 매일 04:00 KST / 월요일 04:00 KST.
- `double IdleHoursAvailable`, `bool ClaimIdleReward()` : 일반 방치 수당(최대 12시간, 최소 1분). 퀘스트 화면 하단 수령 버튼 포함해주세요. 퀘스트 시간보상은 이 버튼과 별개.
- `bool HasClaimableRewards` : 메뉴 알림 점 등 사용.

열거형 `QuestPeriod { Daily, Weekly }`, `SkillCategory { Sweep, Wipe, Spray }`.
개별 과제 완료 후 수령하면 활약도 10. 12개 중 10개로 100 달성. 보상 단계 25/50/75/100. 25/75는 실제 30/80에서 해금됨.
모두 수령은 완료 과제와 해금된 단계 보상 수령. 업적 포인트는 해당 분류 전용, 일일/주간에는 포인트 없음.
반짝 초안: 일일 75=10,100=20 / 주간 75=30,100=60. 추후 조정 가능.
업적의 tier가 다음 목표 단계이며, 이미 얻은 단계를 반복 수령하지 않습니다. 24개 업적 계열(각 분류 8개).

UI는 전체 화면 팝업 또는 현재 ContentPopup 규칙을 유지하고 기존 하단 탭/메뉴/전투 일시정지 동작을 존중하세요. 클래스/API 구현 전에는 이 계약 기준으로 작업 가능.
