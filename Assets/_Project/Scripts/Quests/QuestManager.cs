using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerStats))]
public sealed partial class QuestManager : MonoBehaviour
{
    static QuestManager instance;
    public static QuestManager Instance {get {if(instance==null)instance=FindAnyObjectByType<QuestManager>();return instance;}}
    public event Action Changed;
    public string LastError {get;private set;}
    public string LastNotice=>progress?.Notice;
    [Tooltip("던전 구현 후 활성화. 현재 기간의 대체 과제는 초기화까지 유지됩니다.")]
    public bool dungeonAvailable;
    [Min(1)] public float baselineStageSeconds=180;
    public bool persist=true;
    public string SavePathOverride;
    public long Sparkles=>Ensure()?progress.Data.sparkle:0;
    public int DungeonTickets=>Ensure()?progress.Data.tickets:0;
    public double IdleHoursAvailable=>Ensure()?Math.Min(12,progress.Data.idleSeconds/3600):0;
    public int IdleRewardStage=>Ensure()?progress.Data.highestStage:1;
    // A new login/resume can announce rewards once without polling a notification every frame.
    public int IdleRewardSession {get;private set;}
    public QuestReward PreviewIdleReward()=>Ensure()&&progress.Data.idleSeconds>=60
        ? BaselineReward(progress.Data.highestStage,IdleHoursAvailable) : new QuestReward();
    public bool HasClaimableRewards
    {
        get
        {
            if(!Ensure())return false;
            foreach(QuestPeriod period in Enum.GetValues(typeof(QuestPeriod)))
                if(GetQuests(period).Exists(q=>q.complete&&!q.claimed)||GetMilestones(period).Exists(m=>m.unlocked&&!m.claimed))return true;
            foreach(SkillCategory c in Enum.GetValues(typeof(SkillCategory))) if(GetAchievements(c).Exists(a=>a.complete))return true;
            return false;
        }
    }
    PlayerStats player;
    QuestProgress progress;
    bool initialized,blocked,dirty,offline;
    float saveTimer,clockTimer,notifyTimer;
    long suspendedAt;
    string PathToSave=>string.IsNullOrEmpty(SavePathOverride)?Path.Combine(Application.persistentDataPath,"quest_progress.json"):SavePathOverride;
    bool CanPersist=>persist&&(!Application.isBatchMode||!string.IsNullOrEmpty(SavePathOverride));
    DateTime UtcNow=>DateTime.UtcNow;
    PlayerSkillManager Skills=>GetComponent<PlayerSkillManager>();
    bool SkillsAvailable
    {
        get
        {
            var skills=Skills;if(skills==null||!skills.EnsureInitialized()||skills.catalog==null)return false;
            foreach(var data in skills.catalog.skills)if(skills.IsUnlocked(data.skillId))return true;
            return false;
        }
    }
    void Awake(){instance=this;player=GetComponent<PlayerStats>();}
    void Start()=>Ensure();
    public bool Ensure()
    {
        if(initialized)return !blocked;
        initialized=true;player=GetComponent<PlayerStats>();
        QuestSaveData data=null;
        if(CanPersist&&(File.Exists(PathToSave)||File.Exists(PathToSave+".bak")))
        {
            foreach(var path in new[]{PathToSave,PathToSave+".bak"})
                try
                {
                    if(!File.Exists(path))continue;
                    var candidate=JsonUtility.FromJson<QuestSaveData>(File.ReadAllText(path));
                    if(candidate!=null&&candidate.version>1)break;
                    if(!Valid(candidate))continue;
                    if(path!=PathToSave&&File.Exists(PathToSave)) File.Copy(PathToSave,PathToSave+".invalid-"+UtcNow.Ticks);
                    data=candidate;break;
                }
                catch(Exception e){Debug.LogWarning("[Quest] 저장 읽기 실패: "+e.Message);}
            if(data==null){blocked=true;LastError="퀘스트 저장을 읽을 수 없어 원본을 보호 중입니다.";}
        }
        progress=new QuestProgress(data);
        if(blocked)return false;
        if(data!=null)
        {
            if(!string.IsNullOrEmpty(data.playerJson))
            {
                JsonUtility.FromJsonOverwrite(data.playerJson,player);
                GetComponent<EquipmentManager>()?.RefreshEquipmentStats();
                if(player.currentHP<=0)player.currentHP=player.GetFinalMaxHP();
            }
            if(data.lastSeenUtcTicks>0)
                data.idleSeconds=Math.Min(43200,data.idleSeconds+Math.Max(0,(UtcNow.Ticks-data.lastSeenUtcTicks)/(double)TimeSpan.TicksPerSecond));
        }
        RefreshClock();
        ApplyPending();dirty=true;SaveNow();IdleRewardSession++;return true;
    }
    static bool FiniteNonnegative(double value)=>value>=0&&!double.IsNaN(value)&&!double.IsInfinity(value);
    static bool ValidCounters(List<QuestCounter> counters)
    {
        if(counters==null)return false;
        var ids=new HashSet<string>();
        foreach(var counter in counters)
            if(counter==null||string.IsNullOrEmpty(counter.id)||!ids.Add(counter.id)||!FiniteNonnegative(counter.value))return false;
        return true;
    }
    static bool ValidPeriod(QuestPeriodProgress state,QuestPeriod period)
    {
        if(state==null||!ValidCounters(state.counters)||state.claimedTasks==null||state.milestones==null||state.loginDays==null||state.idleDays==null||state.fullDays==null)return false;
        var ids=new HashSet<string>();var tasks=QuestDefinitions.Tasks(period,state.skills,state.dungeon);
        foreach(string id in state.claimedTasks)if(!ids.Add(id)||!tasks.Exists(t=>t.id==id))return false;
        var thresholds=new HashSet<int>();
        foreach(var milestone in state.milestones)
        {
            if(milestone==null||Array.IndexOf(QuestDefinitions.Thresholds,milestone.threshold)<0||!thresholds.Add(milestone.threshold)||state.Activity<milestone.threshold)return false;
            var reward=milestone.reward;
            if(reward==null||!FiniteNonnegative(reward.gold)||!FiniteNonnegative(reward.experience)||reward.tickets<0||reward.sparkle<0)return false;
        }
        return true;
    }
    [Serializable] sealed class PlayerSnapshotCheck { public int level; public float gold,currentExp,maxExp; }
    static bool Valid(QuestSaveData d)
    {
        if(d==null||d.version!=1||!ValidPeriod(d.daily,QuestPeriod.Daily)||!ValidPeriod(d.weekly,QuestPeriod.Weekly)||
            !ValidCounters(d.lifetime)||d.achievementReceipts==null||d.sparkle<0||d.tickets<0||d.highestStage<1||d.highestStage>3000||
            !FiniteNonnegative(d.idleSeconds)||d.idleSeconds>43200||!FiniteNonnegative(d.pendingGold)||!FiniteNonnegative(d.pendingExperience)||
            d.lastUtcTicks<0||d.lastUtcTicks>DateTime.MaxValue.Ticks||d.lastSeenUtcTicks<0||d.lastSeenUtcTicks>DateTime.MaxValue.Ticks)return false;
        var validReceipts=new HashSet<string>();var seen=new HashSet<string>();
        foreach(var definition in QuestDefinitions.Achievements)
            for(int i=0;i<definition.targets.Length;i++)validReceipts.Add(QuestProgress.Receipt(definition,i));
        foreach(string receipt in d.achievementReceipts)if(!validReceipts.Contains(receipt)||!seen.Add(receipt))return false;
        if(!string.IsNullOrEmpty(d.playerJson))
        {
            try
            {
                var player=JsonUtility.FromJson<PlayerSnapshotCheck>(d.playerJson);
                if(player==null||player.level<1||!FiniteNonnegative(player.gold)||!FiniteNonnegative(player.currentExp)||!FiniteNonnegative(player.maxExp)||player.maxExp<=0)return false;
            }
            catch{return false;}
        }
        return true;
    }
    void Update()
    {
        if(!Ensure()||offline)return;
        clockTimer+=Time.unscaledDeltaTime;saveTimer+=Time.unscaledDeltaTime;notifyTimer+=Time.unscaledDeltaTime;
        if(clockTimer>=1){clockTimer=0;RefreshClock();}
        if(notifyTimer>=.5f){notifyTimer=0;Changed?.Invoke();}
        if(saveTimer>=5){saveTimer=0;if(dirty)SaveNow();else if(CanPersist){dirty=true;SaveNow();}}
    }
    void RefreshClock()
    {
        string previous=progress.Data.daily.key;
        string previousWeek=progress.Data.weekly.key;
        DateTime utc=UtcNow;
        bool rollover=previous!=QuestProgress.DayKey(utc)||previousWeek!=QuestProgress.WeekKey(utc);
        progress.Advance(utc,rollover&&SkillsAvailable,dungeonAvailable,BaselineReward);
        if(previous!=progress.Data.daily.key||previousWeek!=progress.Data.weekly.key)
        {ApplyPending();dirty=true;Changed?.Invoke();}
    }
    public int Activity(QuestPeriod period)=>Ensure()?progress.Period(period).Activity:0;
    public List<QuestRowView> GetQuests(QuestPeriod period)=>Ensure()?progress.GetQuests(period):new List<QuestRowView>();
    public List<QuestMilestoneView> GetMilestones(QuestPeriod period)=>Ensure()?progress.GetMilestones(period):new List<QuestMilestoneView>();
    public List<AchievementRowView> GetAchievements(SkillCategory category)=>Ensure()?progress.GetAchievements(category):new List<AchievementRowView>();
    public TimeSpan TimeUntilReset(QuestPeriod period)=>QuestProgress.UntilReset(period,new DateTime(Math.Max(UtcNow.Ticks,progress?.Data.lastUtcTicks??0),DateTimeKind.Utc));
    public bool ClaimQuest(QuestPeriod period,string id)=>Transaction(()=>progress.ClaimQuest(period,id,BaselineReward));
    public bool ClaimMilestone(QuestPeriod period,int threshold)=>Transaction(()=>progress.ClaimMilestone(period,threshold));
    public bool ClaimIdleReward()=>Transaction(()=>progress.ClaimIdle(BaselineReward));
    public void ClaimAll(QuestPeriod period)
    {
        foreach(var row in GetQuests(period))if(row.complete&&!row.claimed)ClaimQuest(period,row.id);
        foreach(var row in GetMilestones(period))if(row.unlocked&&!row.claimed)ClaimMilestone(period,row.threshold);
    }
    bool Transaction(Func<bool> action)
    {
        if(!Ensure())return false;
        RefreshClock();string before=JsonUtility.ToJson(progress.Data),beforePlayer=JsonUtility.ToJson(player);
        if(!action())return false;
        ApplyPending();dirty=true;
        if(!SaveNow()){progress=new QuestProgress(JsonUtility.FromJson<QuestSaveData>(before));JsonUtility.FromJsonOverwrite(beforePlayer,player);Changed?.Invoke();return false;}
        Changed?.Invoke();return true;
    }
    public bool ClaimAchievement(string id)
    {
        if(!Ensure()||Skills==null)return false;
        RefreshClock();string receipt=progress.ClaimableReceipt(id,out var definition);
        if(receipt==null)return false;
        // Skill save stores the same receipt. A crash between these saves retries without duplicate points.
        if(!Skills.GrantAchievementPoints(definition.category,definition.points,receipt)){LastError=Skills.LastProgressError;return false;}
        return Transaction(()=>{progress.Data.achievementReceipts.Add(receipt);return true;});
    }
    void ApplyPending()
    {
        var data=progress.Data;
        player.gold+=Finite(data.pendingGold); // Fixed rewards deliberately bypass gold acquisition bonuses.
        if(data.pendingExperience>0)player.AddFixedExp(Finite(data.pendingExperience));
        data.pendingGold=data.pendingExperience=0;
    }
    static float Finite(double value)=>(float)Math.Min(1e30,Math.Max(0,value));
    public QuestReward BaselineReward(int highestStage,double hours)
    {
        int chapter=(highestStage-1)/200+1,stage=(highestStage-1)%200+1;
        double offset=ChapterProgress.ScalingOffset(chapter,stage);
        var manager=StageManager.Instance;var spawner=manager!=null?manager.enemySpawner:null;
        var enemy=spawner!=null&&spawner.EnemyPrefab!=null?spawner.EnemyPrefab.GetComponent<EnemyStats>():null;
        double growth=spawner!=null?spawner.rewardGrowthPerStage:1.06;
        double multiplier=Math.Pow(growth,offset);
        double gold=(enemy!=null?enemy.rewardGold:3)*multiplier*100;
        double exp=(enemy!=null?enemy.rewardExp:5)*multiplier*100;
        gold+=(manager!=null?manager.baseStageClearGold:100)*Math.Pow(manager!=null?manager.stageClearGoldGrowth:1.15,offset);
        exp+=(manager!=null?manager.baseStageClearExp:300)*Math.Pow(manager!=null?manager.stageClearExpGrowth:1.15,offset);
        double cycles=Math.Max(0,hours)*3600/Math.Max(1,baselineStageSeconds);
        return new QuestReward {gold=Math.Min(1e30,Math.Floor(gold*cycles)),experience=Math.Min(1e30,Math.Floor(exp*cycles))};
    }
    public void Report(string metric,double amount=1)
    {if(!Ensure()||amount<=0)return;RefreshClock();progress.Report(metric,amount);dirty=true;}
    public void ReportAchievement(string metric,double amount=1,bool maximum=false)
    {if(!Ensure())return;progress.Achievement(metric,amount,maximum);dirty=true;}
    public void ReportStageClear(int chapter,int stage,bool normal)
    {if(!Ensure()||!normal)return;progress.Data.highestStage=Math.Max(progress.Data.highestStage,(Math.Max(1,chapter)-1)*200+stage);dirty=true;}
    public void ReportDungeonEntered()=>Report("dungeon_enter");
    public void ReportDungeonCleared()=>Report("dungeon_clear");
    public bool TrySpendDungeonTicket()=>Transaction(()=>{if(progress.Data.tickets<=0)return false;progress.Data.tickets--;return true;});
    public bool TrySpendSparkles(int amount)=>amount>0&&Transaction(()=>{if(progress.Data.sparkle<amount)return false;progress.Data.sparkle-=amount;return true;});
    public bool SaveNow()
    {
        if(!initialized||blocked)return false;
        progress.Data.playerJson=JsonUtility.ToJson(player);progress.Data.lastSeenUtcTicks=UtcNow.Ticks;
        if(!CanPersist){dirty=false;return true;}
        try
        {
            string directory=Path.GetDirectoryName(PathToSave);if(!string.IsNullOrEmpty(directory))Directory.CreateDirectory(directory);
            File.WriteAllText(PathToSave+".tmp",JsonUtility.ToJson(progress.Data,true));
            if(File.Exists(PathToSave))File.Replace(PathToSave+".tmp",PathToSave,PathToSave+".bak");else File.Move(PathToSave+".tmp",PathToSave);
            dirty=false;LastError=null;return true;
        }
        catch(Exception error){LastError="퀘스트 저장 실패: "+error.Message;Debug.LogWarning(LastError);return false;}
    }
    void OnApplicationPause(bool paused)=>Suspend(paused);
    // Losing desktop focus can leave auto-combat running; only suspension/relaunch earns offline time.
    void OnApplicationFocus(bool focused){if(!focused&&initialized&&!blocked)SaveNow();}
    void Suspend(bool value)
    {
        if(!initialized||blocked||value==offline)return;
        if(value){offline=true;suspendedAt=UtcNow.Ticks;SaveNow();}
        else {offline=false;progress.Data.idleSeconds=Math.Min(43200,progress.Data.idleSeconds+Math.Max(0,(UtcNow.Ticks-suspendedAt)/(double)TimeSpan.TicksPerSecond));RefreshClock();SaveNow();IdleRewardSession++;}
    }
    void OnApplicationQuit(){if(initialized&&!blocked)SaveNow();}
    void OnDestroy(){if(instance==this)instance=null;}
}
