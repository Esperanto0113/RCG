using System;
using System.Linq;

public static class QuestDomainChecks
{
    static int checks;
    static void Check(bool value,string text){if(!value)throw new Exception(text);checks++;}
    static DateTime Utc(string value)=>DateTime.Parse(value,null,System.Globalization.DateTimeStyles.AdjustToUniversal|System.Globalization.DateTimeStyles.AssumeUniversal);
    static QuestReward Reward(int stage,double hours)=>new QuestReward {gold=stage*hours*100,experience=stage*hours*200};
    public static int Run()
    {
        var now=Utc("2026-10-05T18:59:59Z"); // Tuesday 03:59:59 KST
        Check(QuestProgress.DayKey(now)=="2026-10-05","Before daily04 remains previous day");
        Check(QuestProgress.DayKey(now.AddSeconds(1))=="2026-10-06","Daily04 flips key");
        var sunday=Utc("2026-10-04T18:59:59Z");
        Check(QuestProgress.WeekKey(sunday)=="2026-09-28","Monday03:59 remains old week");
        Check(QuestProgress.WeekKey(sunday.AddSeconds(1))=="2026-10-05","Monday04 resets week");
        Check(QuestProgress.UntilReset(QuestPeriod.Daily,now).TotalSeconds==1,"Daily countdown");
        Check(QuestProgress.UntilReset(QuestPeriod.Weekly,sunday).TotalSeconds==1,"Weekly countdown");
        var q=new QuestProgress();q.Advance(now,false,false,Reward);
        Check(q.GetQuests(QuestPeriod.Daily).Count==12&&q.GetQuests(QuestPeriod.Weekly).Count==12,"12 tasks per period");
        Check(q.GetQuests(QuestPeriod.Daily).Single(x=>x.id=="skills").description.Contains("대체"),"Locked skills fallback");
        Check(q.GetQuests(QuestPeriod.Daily).Single(x=>x.id=="dungeon_enter").description.Contains("대체"),"Dungeon fallback");
        Check(!q.ClaimQuest(QuestPeriod.Daily,"kills",Reward)&&!q.ClaimQuest(QuestPeriod.Daily,"unknown",Reward),"Unfinished and unknown rejected");
        q.Report("kills",3000);q.Report("groups",50);q.Report("combat",4000);q.Report("growth",5);q.Report("equipment");q.Report("elite",10);q.ReportIdleDay();
        var tasks=q.GetQuests(QuestPeriod.Daily);
        q.Data.highestStage=2;
        foreach(var task in tasks)
        {
            Check(task.complete,"Daily objective reachable: "+task.id);
            Check(q.ClaimQuest(QuestPeriod.Daily,task.id,Reward),"First claim: "+task.id);
            Check(!q.ClaimQuest(QuestPeriod.Daily,task.id,Reward),"Repeated claim rejected: "+task.id);
        }
        Check(q.Period(QuestPeriod.Daily).Activity==100,"Activity capped for12claims");
        Check(q.Data.weekly.counters.Single(x=>x.id=="dailies").value==12,"Weekly daily completions count");
        Check(q.Data.weekly.counters.Single(x=>x.id=="full_days").value==1,"100activity day counts once");
        Check(q.Period(QuestPeriod.Daily).milestones.Count==4,"Four milestones once");
        q.Data.highestStage=999;
        foreach(int threshold in QuestDefinitions.Thresholds)
        {
            Check(q.ClaimMilestone(QuestPeriod.Daily,threshold),"Milestone first claim");
            Check(!q.ClaimMilestone(QuestPeriod.Daily,threshold),"Milestone no duplicates");
        }
        Check(q.Data.pendingGold==2700&&q.Data.pendingExperience==4800,"Milestone reward freezes stage2,12h idle plus1.5h gold");
        Check(q.Data.sparkle==30&&q.Data.tickets==1,"Daily sparkle and tickets");
        q.Advance(now,true,true,Reward);
        Check(q.GetQuests(QuestPeriod.Daily).Single(x=>x.id=="skills").description.Contains("대체"),"Fallback frozen until reset");
        q.Advance(now.AddSeconds(1),true,true,Reward);
        Check(q.Period(QuestPeriod.Daily).Activity==0,"Daily reset activity");
        Check(q.Data.sparkle==30&&q.Data.tickets==1,"Wallet survives reset");
        Check(!q.GetQuests(QuestPeriod.Daily).Single(x=>x.id=="skills").description.Contains("대체"),"Feature readiness applies next day");
        Check(q.GetQuests(QuestPeriod.Weekly).Single(x=>x.id=="login").progress==2,"Distinct days tracked");
        q.Advance(now.AddSeconds(2),true,true,Reward);
        Check(q.GetQuests(QuestPeriod.Weekly).Single(x=>x.id=="login").progress==2,"Same day login no duplicate");
        q.Advance(now.AddDays(-5),true,true,Reward);
        Check(q.Period(QuestPeriod.Daily).key=="2026-10-06","Clock rollback cannot reset/farm login");
        q.ReportAchievementForTests();
        var definition=QuestDefinitions.Achievements.Single(x=>x.id=="sweep_casts");
        Check(q.ClaimableReceipt("sweep_casts",out _)=="achievement:sweep_casts:0","Achievement first tier ready");
        q.Data.achievementReceipts.Add(QuestProgress.Receipt(definition,0));
        Check(q.ClaimableReceipt("sweep_casts",out _)==null,"Receipt prevents repeated tier");
        q.Achievement("sweep_casts",90);
        Check(q.GetAchievements(SkillCategory.Sweep).First(x=>x.id=="sweep_casts").tier==2,"Next tier visible");
        Check(q.ClaimableReceipt("sweep_casts",out _)!=null,"Next tier earned");
        Check(QuestDefinitions.Achievements.Count==24,"24 achievement families");
        foreach(SkillCategory category in Enum.GetValues(typeof(SkillCategory)))
            Check(QuestDefinitions.Achievements.Where(x=>x.category==category).Sum(x=>x.points*x.targets.Length)+1>=SkillTreeDefinition.PointsToMaxTree(category),"Point supply covers tree: "+category);
        double before=QuestProgress.Value(q.Data.lifetime,"sweep_casts");q.Achievement("sweep_casts",double.NaN);q.Achievement("sweep_casts",-5);
        Check(QuestProgress.Value(q.Data.lifetime,"sweep_casts")==before,"Invalid reports ignored");
        q.Achievement("sweep_multi",10,true);q.Achievement("sweep_multi",3,true);
        Check(QuestProgress.Value(q.Data.lifetime,"sweep_multi")==10,"One-cast maximum never accumulates");
        var rollover=new QuestProgress();rollover.Advance(sunday,false,false,Reward);
        foreach(var task in rollover.GetQuests(QuestPeriod.Daily).Take(3)) {rollover.Report(task.id=="kills"?"kills":"groups",100);rollover.ClaimQuest(QuestPeriod.Daily,task.id,Reward);}
        Check(rollover.Period(QuestPeriod.Daily).Activity==30,"25threshold earned at30");
        rollover.Advance(sunday.AddSeconds(1),false,false,Reward);
        Check(rollover.Data.pendingGold==50&&rollover.Notice!=null,"Earned unclaimed reward auto settles");
        rollover.Advance(sunday.AddDays(14),false,false,Reward);
        Check(rollover.Data.pendingGold==50,"No absent-day reward fabrication");
        var idle=new QuestProgress();idle.Advance(now,false,false,Reward);idle.Data.idleSeconds=59;
        Check(!idle.ClaimIdle(Reward),"Idle minimum1minute");idle.Data.idleSeconds=43200;
        Check(idle.ClaimIdle(Reward)&&!idle.ClaimIdle(Reward),"Idle claimed once");
        Check(idle.Data.pendingGold==1200&&idle.Data.pendingExperience==2400,"12h idle cap reward");
        var week=new QuestProgress();week.Advance(now,false,false,Reward);
        foreach(var task in week.GetQuests(QuestPeriod.Weekly))week.Report(task.id=="idle"?"idle_days":task.id=="full_days"?"full_days":task.id=="dailies"?"dailies":task.id=="login"?"login":QuestDefinitions.Tasks(QuestPeriod.Weekly,false,false).Find(x=>x.id==task.id).metric,100000);
        foreach(var task in week.GetQuests(QuestPeriod.Weekly))Check(week.ClaimQuest(QuestPeriod.Weekly,task.id,Reward),"Weekly claim: "+task.id);
        foreach(int threshold in QuestDefinitions.Thresholds)week.ClaimMilestone(QuestPeriod.Weekly,threshold);
        Check(week.Data.tickets==3&&week.Data.sparkle==90&&week.Data.pendingGold==3900&&week.Data.pendingExperience==7200,"Weekly totals3tickets90sparkles3hgold36hidle");
        return checks;
    }
    static void ReportAchievementForTests(this QuestProgress q)=>q.Achievement("sweep_casts",10);
}
