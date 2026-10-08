using System;
using System.Collections.Generic;

[Serializable] public sealed class QuestCounter { public string id; public double value; }
[Serializable] public sealed class QuestReward
{
    public double gold, experience;
    public int tickets, sparkle;
}
[Serializable] public sealed class QuestMilestone
{
    public int threshold;
    public QuestReward reward;
    public bool claimed;
}
[Serializable] public sealed class QuestPeriodProgress
{
    public string key;
    public bool skills, dungeon;
    public List<QuestCounter> counters=new List<QuestCounter>();
    public List<string> claimedTasks=new List<string>();
    public List<string> loginDays=new List<string>(), idleDays=new List<string>(), fullDays=new List<string>();
    public List<QuestMilestone> milestones=new List<QuestMilestone>();
    public int Activity=>Math.Min(100,claimedTasks.Count*10);
}
[Serializable] public sealed class QuestSaveData
{
    public int version=1;
    public long lastUtcTicks, lastSeenUtcTicks, sparkle;
    public int tickets, highestStage=1;
    public double idleSeconds, pendingGold, pendingExperience;
    public string playerJson;
    public QuestPeriodProgress daily=new QuestPeriodProgress(), weekly=new QuestPeriodProgress();
    public List<QuestCounter> lifetime=new List<QuestCounter>();
    public List<string> achievementReceipts=new List<string>();
}

// Pure rules: period keys, progress, reward snapshots and receipts have no Unity dependency.
public sealed class QuestProgress
{
    public QuestSaveData Data {get; private set;}
    public string Notice {get; private set;}
    public QuestProgress(QuestSaveData data=null) { Data=data??new QuestSaveData(); }
    public static DateTime ResetDate(DateTime utc)=>utc.ToUniversalTime().AddHours(5).Date; // UTC+9 minus reset04:00
    public static string DayKey(DateTime utc)=>ResetDate(utc).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
    public static string WeekKey(DateTime utc)
    {
        DateTime date=ResetDate(utc);
        return date.AddDays(-((int)date.DayOfWeek+6)%7).ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
    }
    public static TimeSpan UntilReset(QuestPeriod period,DateTime utc)
    {
        DateTime date=ResetDate(utc);
        if(period==QuestPeriod.Daily) date=date.AddDays(1);
        else date=date.AddDays(7-((int)date.DayOfWeek+6)%7);
        return DateTime.SpecifyKind(date.AddHours(-5),DateTimeKind.Utc)-utc.ToUniversalTime();
    }
    public DateTime Advance(DateTime utc,bool skills,bool dungeon,Func<int,double,QuestReward> idleReward)
    {
        utc=utc.ToUniversalTime();
        if(utc.Ticks<Data.lastUtcTicks) utc=new DateTime(Data.lastUtcTicks,DateTimeKind.Utc);
        Data.lastUtcTicks=utc.Ticks;
        string day=DayKey(utc),week=WeekKey(utc);
        int paid=0;
        if(Data.daily.key!=day) {paid+=Settle(Data.daily);Data.daily=new QuestPeriodProgress {key=day,skills=skills,dungeon=dungeon};}
        if(Data.weekly.key!=week) {paid+=Settle(Data.weekly);Data.weekly=new QuestPeriodProgress {key=week,skills=skills,dungeon=dungeon};}
        Add(Data.daily.counters,"login",1,true);
        if(!Data.weekly.loginDays.Contains(day)) {Data.weekly.loginDays.Add(day);Add(Data.weekly.counters,"login",1);}
        if(paid>0) Notice=$"기간이 바뀌어 받지 않은 활약도 보상 {paid}개를 자동 지급했습니다.";
        return utc;
    }
    public QuestPeriodProgress Period(QuestPeriod period)=>period==QuestPeriod.Daily?Data.daily:Data.weekly;
    public static double Value(List<QuestCounter> counters,string id)=>counters.Find(c=>c.id==id)?.value??0;
    public static void Add(List<QuestCounter> counters,string id,double amount,bool maximum=false)
    {
        if(string.IsNullOrEmpty(id)||amount<0||double.IsInfinity(amount)||double.IsNaN(amount)) return;
        var entry=counters.Find(c=>c.id==id);
        if(entry==null) {entry=new QuestCounter {id=id};counters.Add(entry);}
        entry.value=maximum?Math.Max(entry.value,amount):Math.Min(1e12,entry.value+amount);
    }
    public void Report(string metric,double amount=1)
    {
        Add(Data.daily.counters,metric,amount);Add(Data.weekly.counters,metric,amount);
    }
    public void Achievement(string metric,double amount=1,bool maximum=false)=>Add(Data.lifetime,metric,amount,maximum);
    public List<QuestRowView> GetQuests(QuestPeriod period)
    {
        var state=Period(period);var rows=new List<QuestRowView>();
        foreach(var definition in QuestDefinitions.Tasks(period,state.skills,state.dungeon))
        {
            double progress=Value(state.counters,definition.metric);
            rows.Add(new QuestRowView {id=definition.id,title=definition.title,description=definition.description,progress=Math.Min(progress,definition.target),target=definition.target,complete=progress>=definition.target,claimed=state.claimedTasks.Contains(definition.id)});
        }
        return rows;
    }
    public bool ClaimQuest(QuestPeriod period,string id,Func<int,double,QuestReward> idleReward)
    {
        var state=Period(period);var row=GetQuests(period).Find(x=>x.id==id);
        if(row==null||!row.complete||row.claimed) return false;
        int before=state.Activity;
        state.claimedTasks.Add(id);
        if(period==QuestPeriod.Daily)
        {
            Add(Data.weekly.counters,"dailies",1);
            if(before<100&&state.Activity==100&&!Data.weekly.fullDays.Contains(state.key))
            {Data.weekly.fullDays.Add(state.key);Add(Data.weekly.counters,"full_days",1);}
        }
        foreach(int threshold in QuestDefinitions.Thresholds)
            if(before<threshold&&state.Activity>=threshold)
                state.milestones.Add(new QuestMilestone {threshold=threshold,reward=MilestoneReward(period,threshold,idleReward)});
        return true;
    }
    QuestReward MilestoneReward(QuestPeriod period,int threshold,Func<int,double,QuestReward> idleReward)
    {
        bool day=period==QuestPeriod.Daily;
        double fixedHours=threshold==25?(day?.5:3):day&&threshold==75?1:0;
        double idleHours=threshold==75?(day?3:12):threshold==100?(day?9:24):0;
        var fixedReward=idleReward(Data.highestStage,fixedHours);var idle=idleReward(Data.highestStage,idleHours);
        return new QuestReward {gold=fixedReward.gold+idle.gold,experience=idle.experience,
            tickets=threshold==50?1:!day&&threshold==75?2:0,
            sparkle=threshold==75?(day?10:30):threshold==100?(day?20:60):0};
    }
    void Credit(QuestReward reward)
    {
        Data.pendingGold+=reward.gold;Data.pendingExperience+=reward.experience;
        Data.tickets=(int)Math.Min(int.MaxValue,(long)Data.tickets+reward.tickets);
        Data.sparkle=Math.Min(long.MaxValue-reward.sparkle,Data.sparkle)+reward.sparkle;
    }
    int Settle(QuestPeriodProgress state)
    {
        int count=0;
        foreach(var milestone in state.milestones) if(!milestone.claimed) {Credit(milestone.reward);milestone.claimed=true;count++;}
        return count;
    }
    public bool ClaimMilestone(QuestPeriod period,int threshold)
    {
        var milestone=Period(period).milestones.Find(m=>m.threshold==threshold);
        if(milestone==null||milestone.claimed) return false;
        Credit(milestone.reward);milestone.claimed=true;return true;
    }
    public List<QuestMilestoneView> GetMilestones(QuestPeriod period)
    {
        var rows=new List<QuestMilestoneView>();
        foreach(int threshold in QuestDefinitions.Thresholds)
        {
            var milestone=Period(period).milestones.Find(m=>m.threshold==threshold);
            rows.Add(new QuestMilestoneView {threshold=threshold,description=QuestDefinitions.RewardDescription(period,threshold),unlocked=milestone!=null,claimed=milestone!=null&&milestone.claimed});
        }
        return rows;
    }
    public List<AchievementRowView> GetAchievements(SkillCategory category)
    {
        var rows=new List<AchievementRowView>();
        foreach(var definition in QuestDefinitions.Achievements)
        {
            if(definition.category!=category) continue;
            int tier=0;
            while(tier<definition.targets.Length&&Data.achievementReceipts.Contains(Receipt(definition,tier))) tier++;
            bool claimed=tier==definition.targets.Length;int index=Math.Min(tier,definition.targets.Length-1);
            double progress=Value(Data.lifetime,definition.metric),target=definition.targets[index];
            rows.Add(new AchievementRowView {id=definition.id,title=definition.title,description=string.Format(definition.description,target),progress=Math.Min(progress,target),target=target,tier=index+1,tierCount=definition.targets.Length,points=definition.points,complete=progress>=target&&!claimed,claimed=claimed});
        }
        return rows;
    }
    public static string Receipt(AchievementDefinition definition,int tier)=>"achievement:"+definition.id+":"+tier;
    public string ClaimableReceipt(string id,out AchievementDefinition definition)
    {
        definition=QuestDefinitions.Achievements.Find(a=>a.id==id);
        if(definition==null) return null;
        for(int i=0;i<definition.targets.Length;i++)
            if(!Data.achievementReceipts.Contains(Receipt(definition,i)))
                return Value(Data.lifetime,definition.metric)>=definition.targets[i]?Receipt(definition,i):null;
        return null;
    }
    public void ReportIdleDay()
    {
        if(!Data.daily.idleDays.Contains(Data.daily.key)) {Data.daily.idleDays.Add(Data.daily.key);Add(Data.daily.counters,"idle_days",1);}
        if(!Data.weekly.idleDays.Contains(Data.daily.key)) {Data.weekly.idleDays.Add(Data.daily.key);Add(Data.weekly.counters,"idle_days",1);}
    }
    public bool ClaimIdle(Func<int,double,QuestReward> reward)
    {
        if(Data.idleSeconds<60) return false;
        Credit(reward(Data.highestStage,Math.Min(12,Data.idleSeconds/3600)));Data.idleSeconds=0;ReportIdleDay();return true;
    }
}
