using UnityEngine;

// Per-enemy evidence disappears with that enemy. Permanent totals live in quest_progress.json.
public sealed class QuestCombatTracker : MonoBehaviour
{
    public int wipeHits, wetWipes, creationMask;
    public bool weakenedHitSurvived, fiveCredited, repeatCredited, orderCredited;
    public float bossFiveSeconds;
    public string armorSkill;
}
public sealed class QuestSkillObservation
{
    public EnemyStats enemy;
    public QuestCombatTracker trace;
    public float health;
    public int stacks;
    public bool wet, armor, full, critical;
    public string armorSkill;
}
public sealed partial class QuestManager
{
    float dewWindow, divineWindow, creationWindow;
    ContentPopupUI combatPopup;
    bool dewHealed;
    public void ReportCast(SkillData data)
    {
        Report("casts");
        ReportAchievement(data.category==SkillCategory.Sweep?"sweep_casts":data.category==SkillCategory.Wipe?"wipe_casts":"spray_casts");
    }
    public void ReportSprayBuff(SkillData data)
    {
        if(data.skillId=="spray_frenzy") {dewWindow=data.effectDuration;dewHealed=false;}
        if(data.skillId=="spray_divine") divineWindow=data.effectDuration;
        if(data.skillId=="spray_creation") creationWindow=data.effectDuration;
    }
    public void TickSkillEvidence(float seconds,bool healed)
    {
        if(healed&&dewWindow>0)dewHealed=true;
        dewWindow=Mathf.Max(0,dewWindow-seconds);divineWindow=Mathf.Max(0,divineWindow-seconds);creationWindow=Mathf.Max(0,creationWindow-seconds);
        if(dewWindow<=0)dewHealed=false;
    }
    public void ClearSkillEvidence(){dewWindow=divineWindow=creationWindow=0;dewHealed=false;}
    public QuestSkillObservation Observe(EnemyStats enemy,SkillData data,bool critical)
    {
        if(enemy==null)return null;
        var trace=enemy.GetComponent<QuestCombatTracker>()??enemy.gameObject.AddComponent<QuestCombatTracker>();
        var fx=enemy.GetComponent<EnemySkillEffects>();
        var observation=new QuestSkillObservation {enemy=enemy,trace=trace,health=enemy.currentHP,full=enemy.currentHP>=enemy.maxHP,
            stacks=fx!=null?fx.WearCount:0,wet=fx!=null&&fx.WetRemaining>0,armor=fx!=null&&fx.ArmorReductionPercent>0,armorSkill=trace.armorSkill,critical=critical};
        if(fx==null||fx.WearCount<5){trace.bossFiveSeconds=0;trace.fiveCredited=false;}
        if(data.category==SkillCategory.Wipe)
        {
            trace.wipeHits++;
            if(observation.wet)trace.wetWipes++;
        }
        if(data.category!=SkillCategory.Spray&&observation.wet)ReportAchievement("spray_wet");
        if(creationWindow>0)trace.creationMask|=data.category==SkillCategory.Sweep?1:data.category==SkillCategory.Wipe?2:0;
        return observation;
    }
    public void ReportHit(SkillData data,QuestSkillObservation before,bool executed)
    {
        if(before==null||before.enemy==null)return;
        var enemy=before.enemy;var trace=before.trace;var fx=enemy.GetComponent<EnemySkillEffects>();
        if(data.category==SkillCategory.Wipe)
        {
            if(!enemy.IsDead&&data.armorReductionPercent>0)trace.armorSkill=data.skillId;
            if(fx!=null&&fx.WearCount==5&&!trace.fiveCredited){trace.fiveCredited=true;ReportAchievement("wipe_stacks");}
            if(fx==null||fx.WearCount<5)trace.fiveCredited=false;
            if(enemy.IsDead)
            {
                bool elite=enemy.isBoss||enemy.GetComponent<EliteMonster>()!=null;
                ReportPersistentKillEvidence(enemy,trace);
                if(before.full&&!enemy.isBoss&&elite)ReportAchievement("wipe_full_elite");
                if(executed&&elite)ReportAchievement("wipe_execute");
                if(data.consumeWear&&before.stacks>=5)ReportAchievement("wipe_creation");
                if(before.armor&&!string.IsNullOrEmpty(before.armorSkill)&&before.armorSkill!=data.skillId)ReportAchievement("wipe_armor");

                if(elite&&before.critical&&divineWindow>0)ReportAchievement("spray_crit");
            }
        }
        if(data.category==SkillCategory.Sweep&&enemy.IsDead)
        {
            if(before.health<=enemy.maxHP*.2f)ReportAchievement("sweep_finish");
            if(before.wet)ReportAchievement("sweep_wet");
            var controller=GetComponent<PlayerController>();
            if(controller!=null&&controller.CurrentTarget!=enemy)ReportAchievement("sweep_back");
        }
    }
    public void ReportSweepResult(SkillData data,int killed,int fullKilled,int groupAliveBefore)
    {
        if(data.category!=SkillCategory.Sweep)return;
        ReportAchievement("sweep_multi",killed,true);ReportAchievement("sweep_full",fullKilled,true);
        if(data.behavior==SkillBehavior.Chain)ReportAchievement("sweep_chain",killed,true);
        if(killed==20&&groupAliveBefore==20)ReportAchievement("sweep_group");
    }
    public void ReportKilled(EnemyStats enemy)
    {
        Report("kills");bool elite=enemy.isBoss||enemy.GetComponent<EliteMonster>()!=null;
        if(elite)Report("elite");
        var trace=enemy.GetComponent<QuestCombatTracker>();
        if(trace!=null)ReportPersistentKillEvidence(enemy,trace);
        if(trace!=null&&trace.weakenedHitSurvived)ReportAchievement("spray_weaken");
        if(trace!=null&&trace.creationMask==3&&creationWindow>0)ReportAchievement("spray_creation");
        if(elite&&dewHealed&&dewWindow>0)ReportAchievement("spray_dew");
    }
    void ReportPersistentKillEvidence(EnemyStats enemy,QuestCombatTracker trace)
    {
        if(trace.wipeHits>=5&&!trace.repeatCredited){trace.repeatCredited=true;ReportAchievement("wipe_repeat");}
        if(enemy.isBoss&&trace.wetWipes>=5&&!trace.orderCredited){trace.orderCredited=true;ReportAchievement("spray_order");}
    }
    public void ReportEnemyAttack(EnemyStats enemy,bool weakened)
    {
        if(!weakened||player.currentHP<=0||enemy==null)return;
        var trace=enemy.GetComponent<QuestCombatTracker>()??enemy.gameObject.AddComponent<QuestCombatTracker>();
        trace.weakenedHitSurvived=true;
    }
    public void ReportDotKill(EnemyStats enemy,bool vulnerable){if(vulnerable)ReportAchievement("spray_dot");}
    public void ReportCombatTime(float seconds,EnemyStats enemy)
    {
        if(seconds<=0||enemy==null||enemy.IsDead)return;
        if(combatPopup==null)combatPopup=FindAnyObjectByType<ContentPopupUI>();
        if(combatPopup==null||!combatPopup.IsOpen)Report("combat",seconds);
        var trace=enemy.GetComponent<QuestCombatTracker>();var fx=enemy.GetComponent<EnemySkillEffects>();
        if(trace==null)return;
        if(fx==null||fx.WearCount<5){trace.bossFiveSeconds=0;trace.fiveCredited=false;}
        else if(enemy.isBoss){trace.bossFiveSeconds+=Mathf.Min(seconds,fx.FiveStackRemaining);ReportAchievement("wipe_boss_dot",trace.bossFiveSeconds,true);}
    }
}
