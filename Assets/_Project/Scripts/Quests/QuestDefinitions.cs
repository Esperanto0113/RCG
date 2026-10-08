using System;
using System.Collections.Generic;

public enum QuestPeriod { Daily, Weekly }
public sealed class QuestRowView
{
    public string id, title, description;
    public double progress, target;
    public bool claimed, complete;
    public int activity = 10;
}
public sealed class QuestMilestoneView
{
    public int threshold;
    public string description;
    public bool unlocked, claimed;
}
public sealed class AchievementRowView
{
    public string id, title, description;
    public double progress, target;
    public int tier, tierCount, points;
    public bool complete, claimed;
}
public sealed class QuestDefinition
{
    public string id, title, metric, description;
    public double target;
    public QuestDefinition(string id, string title, string metric, double target, string description)
    { this.id=id; this.title=title; this.metric=metric; this.target=target; this.description=description; }
}
public sealed class AchievementDefinition
{
    public string id, title, metric, description;
    public SkillCategory category;
    public double[] targets;
    public int points;
    public AchievementDefinition(string id, string title, SkillCategory category, string metric, double[] targets, string description, int points=2)
    { this.id=id; this.title=title; this.category=category; this.metric=metric; this.targets=targets; this.description=description; this.points=points; }
}
public static class QuestDefinitions
{
    public static readonly int[] Thresholds = {25,50,75,100};
    public static List<QuestDefinition> Tasks(QuestPeriod period, bool skills, bool dungeon)
    {
        bool day=period==QuestPeriod.Daily;
        var result=new List<QuestDefinition>();
        Action<string,string,string,double,string> add=(id,title,metric,target,text)=>result.Add(new QuestDefinition(id,title,metric,target,text));
        if(day)
        {
            add("login","오늘도 출근","login",1,"오늘 게임에 접속하기");
            add("kills","기본 청소","kills",100,"적 100마리 청소하기");
            add("groups","구역 정리","groups",1,"적 20마리 묶음 1회 청소하기");
            add("skills","청소 기술 연습",skills?"casts":"kills",skills?20:150,skills?"액티브 스킬 20회 사용하기":"적 150마리 청소하기 (기술 연습 대체)");
            add("combat","근무 시간","combat",300,"실제 전투 5분 참여하기");
            add("more_kills","추가 작업","kills",200,"적 200마리 청소하기");
            add("growth","실력 향상","growth",1,"골드 강화 또는 자유 스탯 1회 투자하기");
            add("equipment","장비 점검","equipment",1,"장비 획득 또는 착용 변경 1회 하기");
            add("idle","쉬는 동안 번 수당","idle_days",1,"일반 방치 수당 1회 받기");
            add("elite","까다로운 청소","elite",1,"정예 또는 보스 1마리 청소하기");
            add("dungeon_enter","특별 청소 출근",dungeon?"dungeon_enter":"kills",dungeon?1:250,dungeon?"던전에 실제로 1회 입장하기":"적 250마리 청소하기 (던전 입장 대체)");
            add("dungeon_clear","특별 청소 완료",dungeon?"dungeon_clear":"groups",dungeon?1:5,dungeon?"던전 1회 완료하기":"적 묶음 5회 청소하기 (던전 완료 대체)");
        }
        else
        {
            add("login","꾸준한 출근","login",3,"서로 다른 3일 접속하기");
            add("dailies","주간 업무 실적","dailies",30,"일일 과제 보상 30회 받기");
            add("full_days","성실한 청소부","full_days",3,"일일 활약도 100을 서로 다른 3일 달성하기");
            add("kills","대량 청소","kills",2000,"적 2,000마리 청소하기");
            add("groups","구역 담당자","groups",30,"적 묶음 30회 청소하기");
            add("skills","기술 숙련",skills?"casts":"kills",skills?200:2500,skills?"액티브 스킬 200회 사용하기":"적 2,500마리 청소하기 (기술 숙련 대체)");
            add("combat","주간 근무","combat",3600,"실제 전투 1시간 참여하기");
            add("growth","성장 투자","growth",5,"골드 강화 또는 자유 스탯 5회 투자하기");
            add("elite","어려운 작업","elite",10,"정예 또는 보스 10마리 청소하기");
            add("idle","방치 수당 정산","idle_days",3,"서로 다른 3일 일반 방치 수당 받기");
            add("dungeon_enter","특별 청소 참여",dungeon?"dungeon_enter":"kills",dungeon?3:3000,dungeon?"던전 3회 입장하기":"적 3,000마리 청소하기 (던전 입장 대체)");
            add("dungeon_clear","특별 청소 전문가",dungeon?"dungeon_clear":"groups",dungeon?3:40,dungeon?"던전 3회 완료하기":"적 묶음 40회 청소하기 (던전 완료 대체)");
        }
        return result;
    }
    public static string RewardDescription(QuestPeriod period,int threshold)
    {
        if(period==QuestPeriod.Daily)
            switch(threshold) {case 25:return "30분 기준 골드";case 50:return "던전 입장권 1장";case 75:return "1시간 기준 골드 + 3시간 방치 수당 + 반짝 10";case 100:return "9시간 방치 수당 + 반짝 20";}
        switch(threshold) {case 25:return "3시간 기준 골드";case 50:return "던전 입장권 1장";case 75:return "던전 입장권 2장 + 12시간 방치 수당 + 반짝 30";case 100:return "24시간 방치 수당 + 반짝 60";}
        return "";
    }
    public static readonly List<AchievementDefinition> Achievements=BuildAchievements();
    static List<AchievementDefinition> BuildAchievements()
    {
        var list=new List<AchievementDefinition>();
        Action<string,string,SkillCategory,string,double[],string,int> add=(id,title,c,m,t,desc,p)=>list.Add(new AchievementDefinition(id,title,c,m,t,desc,p));
        double[] counts={10,100,1000,5000,20000};
        double[] combo={1,5,20,50,100};
        var s=SkillCategory.Sweep;var w=SkillCategory.Wipe;var p=SkillCategory.Spray;
        add("sweep_casts","빗자루는 거들 뿐",s,"sweep_casts",counts,"쓸기 스킬 {0}회 사용",3);
        add("sweep_multi","한 번에 끝내자",s,"sweep_multi",new double[]{3,5,10,15,20},"한 번의 쓸기로 적 {0}마리 처치",3);
        add("sweep_group","먼지 하나 남기지 않고",s,"sweep_group",combo,"한 번의 쓸기로 20마리 묶음 전부 처치 {0}회",2);
        add("sweep_back","앞으로 받을 일 줄이기",s,"sweep_back",counts,"현재 교전 대상이 아닌 후방 적 처치 {0}회",2);
        add("sweep_chain","다음 분 들어오세요",s,"sweep_chain",new double[]{3,5,10,15,20},"연쇄 쓸기 한 번으로 적 {0}마리 처치",2);
        add("sweep_finish","뒷정리 담당",s,"sweep_finish",counts,"체력 20% 이하인 적을 쓸기로 마무리 {0}회",2);
        add("sweep_full","청소 시작과 동시에 종료",s,"sweep_full",new double[]{3,5,10,15,20},"쓸기 한 번으로 체력이 가득 찬 적 {0}마리 처치",2);
        add("sweep_wet","불리고 싹쓸이",s,"sweep_wet",counts,"불림을 소비한 쓸기로 적 처치 {0}회",2);
        add("wipe_casts","박박 닦는 장인",w,"wipe_casts",counts,"닦기 스킬 {0}회 사용",2);
        add("wipe_repeat","지워질 때까지",w,"wipe_repeat",combo,"같은 적에게 닦기 5회 이상 적중 후 처치 {0}회",1);
        add("wipe_stacks","묵은 때 전문가",w,"wipe_stacks",combo,"한 적에게 문지름 5중첩 만들기 {0}회",1);
        add("wipe_boss_dot","끝까지 문질렀다",w,"wipe_boss_dot",new double[]{5,10,30,60,120},"보스에게 문지름 5중첩을 끊김 없이 {0}초 유지",1);
        add("wipe_full_elite","한 번이면 충분해",w,"wipe_full_elite",combo,"체력이 가득 찬 정예를 닦기 한 번으로 처치 {0}회",1);
        add("wipe_execute","마지막 흔적까지",w,"wipe_execute",combo,"닦기 처형 효과로 정예 또는 보스 처치 {0}회",1);
        add("wipe_creation","쌓고 지우는 기술",w,"wipe_creation",combo,"세계창조 닦기로 문지름 5중첩 소비 후 처치 {0}회",1);
        add("wipe_armor","단단할수록 잘 닦인다",w,"wipe_armor",combo,"이전 닦기로 방어력을 낮춘 적을 다른 닦기로 처치 {0}회",2);
        add("spray_casts","분무기와 한몸",p,"spray_casts",counts,"뿌리기 스킬 {0}회 사용",2);
        add("spray_wet","불려놓으면 편하다",p,"spray_wet",counts,"뿌리기의 불림을 쓸기 또는 닦기로 소비 {0}회",2);
        add("spray_order","청소 순서의 정석",p,"spray_order",combo,"한 보스에게 불림→닦기를 5회 연계한 뒤 처치 {0}회",1);
        add("spray_weaken","약해진 틈을 노려라",p,"spray_weaken",combo,"뿌리기로 공격력을 낮춘 적의 공격을 버틴 뒤 처치 {0}회",1);
        add("spray_dew","이슬 한 방울의 여유",p,"spray_dew",combo,"태초의 이슬로 실제 회복 후 정예 또는 보스 처치 {0}회",1);
        add("spray_dot","스며들수록 강해진다",p,"spray_dot",combo,"뿌리기로 지속 피해를 높인 적을 문지름으로 처치 {0}회",1);
        add("spray_crit","결정적인 한 방 준비",p,"spray_crit",combo,"신성용해 뿌리기 강화 중 닦기 치명타로 정예 또는 보스 처치 {0}회",1);
        add("spray_creation","창세의 작업 순서",p,"spray_creation",combo,"창세의 첫물 강화 중 쓸기·닦기를 모두 적중한 뒤 적 처치 {0}회",1);
        return list;
    }
}
