#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class QuestRuntimeValidation
{
    const string Key="RCG.QuestRuntimeValidation";
    static int checks;
    static double deadline;
    static SkillCatalog catalog;
    static PlayerStats player;
    static PlayerSkillManager skills;
    static QuestManager quest;
    static readonly List<GameObject> objects=new List<GameObject>();
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static QuestRuntimeValidation(){if(SessionState.GetBool(Key,false))Listen();}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new Exception("Batch only");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        SessionState.SetBool(Key,true);Listen();EditorApplication.isPlaying=true;
    }
    static void Listen(){deadline=EditorApplication.timeSinceStartup+150;EditorApplication.update-=Poll;EditorApplication.update+=Poll;}
    static void Poll()
    {
        if(EditorApplication.timeSinceStartup>deadline){Finish(false,"timeout");return;}
        if(EditorApplication.isCompiling||!EditorApplication.isPlaying)return;
        try{RunChecks();Finish(true,checks+" checks passed");}catch(Exception e){Finish(false,e.ToString());}
    }
    static void Finish(bool success,string text)
    {
        SessionState.SetBool(Key,false);EditorApplication.update-=Poll;Clean();
        Debug.Log("[QuestRuntimeValidation] "+(success?"PASS ":"FAIL ")+text);EditorApplication.Exit(success?0:1);
    }
    static void Check(bool value,string text){if(!value)throw new Exception(text);checks++;Debug.Log("[QuestRuntimeValidation] PASS "+text);}
    static void Near(double actual,double expected,string text)=>Check(Math.Abs(actual-expected)<.01,text+": "+actual+" / "+expected);
    static QuestProgress Domain=>(QuestProgress)typeof(QuestManager).GetField("progress",Private).GetValue(quest);
    static double Metric(string id)=>QuestProgress.Value(Domain.Data.lifetime,id);
    static void Clean(){foreach(var o in objects)if(o!=null)Object.DestroyImmediate(o);objects.Clear();}
    static void Fresh(string path=null)
    {
        Clean();
        var o=new GameObject("Quest test player",typeof(PlayerStats),typeof(PlayerSkillManager),typeof(QuestManager));o.tag="Player";objects.Add(o);
        player=o.GetComponent<PlayerStats>();player.baseAttackPower=100;player.baseHPRegen=0;
        skills=o.GetComponent<PlayerSkillManager>();skills.catalog=catalog;skills.persistLoadout=false;skills.EnsureInitialized();
        quest=o.GetComponent<QuestManager>();quest.persist=path!=null;quest.SavePathOverride=path;Check(quest.Ensure(),"Quest initialized");
    }
    static EnemyStats Enemy(float hp=10000,float x=1,bool elite=false,bool boss=false)
    {
        var o=new GameObject("Quest enemy");o.tag="Enemy";o.transform.position=new Vector3(x,0,0);objects.Add(o);
        var e=o.AddComponent<EnemyStats>();e.maxHP=e.currentHP=hp;e.isBoss=boss;
        if(elite)o.AddComponent<EliteMonster>();return e;
    }
    static void Cast(string id,EnemyStats enemy)=>typeof(PlayerSkillManager).GetMethod("CastRevised",Private).Invoke(skills,new object[]{catalog.Find(id),enemy,1});
    static EnemySkillEffects Fx(EnemyStats e)=>e.GetComponent<EnemySkillEffects>()??e.gameObject.AddComponent<EnemySkillEffects>();
    static void RunChecks()
    {
        catalog=AssetDatabase.LoadAssetAtPath<SkillCatalog>("Assets/_Project/Data/Skills/StarterSkillCatalog.asset");Check(catalog!=null,"Real skill catalog");
        Fresh();var e=Enemy(1);
        Check(skills.InvestNode("sweep_intro_basic")&&skills.Equip("sweep_intro_basic",0),"Starter skill unlock and equip");
        Check(skills.TryCast(e,1),"Normal combat cast starts");
        Near(quest.GetQuests(QuestPeriod.Daily).First(x=>x.id=="skills").progress,0,"First-day locked skill task stays fallback");
        Near(Metric("sweep_casts"),1,"Normal cast increments category once");
        Check(!skills.TryCast(e,1),"Skill action prevents repeated cast");
        var animator=player.GetComponent<CleanerSpriteAnimator>();
        typeof(CleanerSpriteAnimator).GetMethod("UpdateSkillAnimation",Private).Invoke(animator,new object[]{catalog.Find("sweep_intro_basic").PlaybackDuration+.01f});
        Check(e.IsDead,"Real skill impact kills");Near(Domain.Data.daily.counters.First(x=>x.id=="kills").value,1,"Kill counted once before corpse removal");
        e.TakeResolvedDamage(1000);Near(Domain.Data.daily.counters.First(x=>x.id=="kills").value,1,"Dead enemy cannot count twice");
        Fresh();var enemies=new List<EnemyStats>();for(int i=0;i<20;i++)enemies.Add(Enemy(1,1+i*.65f));
        Cast("sweep_creation",enemies[0]);Near(Metric("sweep_multi"),20,"One sweeping impact records20kills");Near(Metric("sweep_full"),20,"Full-health sweeping kills counted");Near(Metric("sweep_group"),1,"Entire group in one cast");
        Fresh();e=Enemy(1);Fx(e).ApplyWet(40,10);Cast("sweep_basic",e);Near(Metric("spray_wet"),1,"Wet consumed by sweep");Near(Metric("sweep_wet"),1,"Wet sweeping kill");
        Fresh();e=Enemy(100000);for(int i=0;i<4;i++)Cast("wipe_focus",e);e.currentHP=1;Cast("wipe_focus",e);Near(Metric("wipe_repeat"),1,"Five wipes on same enemy then kill");
        Fresh();e=Enemy(100000);Cast("wipe_armor_strip",e);for(int i=0;i<4;i++)Cast("wipe_focus",e);e.currentHP=1;Fx(e).Tick(.1f);Near(Metric("wipe_repeat"),1,"Five wipes followed by wear death count once");
        Fresh();e=Enemy(100000,boss:true);Cast("wipe_armor_strip",e);Cast("wipe_serious",e);Near(Metric("wipe_stacks"),1,"Five wear stacks credited once");
        quest.ReportCombatTime(5,e);skills.Tick(5);Fx(e).AddWear(1,100,0,true);quest.ReportCombatTime(5,e);Near(Metric("wipe_boss_dot"),10,"Continuous boss five-stack duration");
        Fx(e).Clear();quest.ReportCombatTime(1,e);Fx(e).AddWear(5,100,0,true);quest.ReportCombatTime(1,e);Near(Metric("wipe_boss_dot"),10,"Broken stacks do not add to continuous maximum");
        e.currentHP=1;Cast("wipe_creation",e);Near(Metric("wipe_creation"),1,"Creation wipe consumesfive and kills");
        Fresh();e=Enemy(1,elite:true);Cast("wipe_combo",e);Near(Metric("wipe_full_elite"),1,"Full health elite one-shot wipe");
        Fresh();e=Enemy(10000,elite:true);e.currentHP=1100;Cast("wipe_causality",e);Check(e.IsDead,"Execute kills elite");Near(Metric("wipe_execute"),1,"Actual threshold execute counts");
        Fresh();e=Enemy(10000);Cast("wipe_frenzy",e);e.currentHP=1;Cast("wipe_focus",e);Near(Metric("wipe_armor"),1,"Other wipe finishes prior wipe armor reduction");
        Fresh();e=Enemy(100000,boss:true);for(int i=0;i<4;i++){Fx(e).ApplyWet(40,10);Cast("wipe_focus",e);}e.currentHP=1;Fx(e).ApplyWet(40,10);Cast("wipe_focus",e);Near(Metric("spray_order"),1,"Five wet-wipe sequences then bosskill");
        Fresh();e=Enemy(10000);Fx(e).ApplyAttackReduction(20,10);player.currentHP=50;player.TakeDamage(1);quest.ReportEnemyAttack(e,true);e.TakeResolvedDamage(100000);Near(Metric("spray_weaken"),1,"Survive weakened enemy then defeat");
        Fresh();e=Enemy(100000,elite:true);player.currentHP=50;Cast("spray_frenzy",e);skills.Tick(1);Check(player.currentHP>50,"Dew heals actual lost health");e.TakeResolvedDamage(1000000);Near(Metric("spray_dew"),1,"Healed duringdew thenelitekill");
        Fresh();e=Enemy(1);Fx(e).AddWear(1,100,0,false);Fx(e).ApplyDotVulnerability(50,10);Fx(e).Tick(.1f);Near(Metric("spray_dot"),1,"Actual vulnerability-enhanced wear kill");
        Fresh();e=Enemy(100000,elite:true);Cast("spray_divine",e);player.criticalChance=100;e.currentHP=1;Cast("wipe_focus",e);Near(Metric("spray_crit"),1,"Divine buff wipe critical elite kill");
        Fresh();e=Enemy(100000);Cast("spray_creation",e);Cast("sweep_basic",e);e.currentHP=1;Cast("wipe_focus",e);Near(Metric("spray_creation"),1,"Creation spray sweepwipe sequence kill");
        Fresh();e=Enemy();
        var popupObject=new GameObject("Quest timer menu",typeof(RectTransform),typeof(ContentPopupUI));objects.Add(popupObject);
        var popup=popupObject.GetComponent<ContentPopupUI>();popup.enabled=false;
        var overlayObject=new GameObject("Menu overlay",typeof(RectTransform));objects.Add(overlayObject);
        typeof(ContentPopupUI).GetField("overlay",Private).SetValue(popup,overlayObject.GetComponent<RectTransform>());
        quest.ReportCombatTime(2,e);Near(QuestProgress.Value(Domain.Data.daily.counters,"combat"),0,"Menu open excludes combat task time");
        overlayObject.SetActive(false);quest.ReportCombatTime(2,e);Near(QuestProgress.Value(Domain.Data.daily.counters,"combat"),2,"Closed menu counts real combat time");
        Fresh();var equipment=player.gameObject.AddComponent<EquipmentManager>();
        var starter=ScriptableObject.CreateInstance<EquipmentData>();equipment.startingInventoryData.Add(starter);
        typeof(EquipmentManager).GetMethod("AddStartingInventory",Private).Invoke(equipment,null);
        Near(QuestProgress.Value(Domain.Data.daily.counters,"equipment"),0,"Starting inventory cannot fabricate quest progress on relaunch");
        Check(equipment.Equip(equipment.inventory[0]),"Actual equipment change succeeds");
        Check(!equipment.Equip(equipment.inventory[0]),"Same equipped item is not another change");
        Near(QuestProgress.Value(Domain.Data.daily.counters,"equipment"),1,"Only actual equipment change counted");Object.DestroyImmediate(starter);
        Fresh();player.goldGainPercent=500;player.expGainPercent=500;
        quest.Report("kills",300);quest.Report("groups",5);quest.Report("combat",300);quest.Report("growth");quest.Report("equipment");quest.Report("elite");
        double beforeGold=player.gold;var baseHalf=quest.BaselineReward(1,.5);
        foreach(var task in quest.GetQuests(QuestPeriod.Daily).Take(3))Check(quest.ClaimQuest(QuestPeriod.Daily,task.id),"Individual task claim");
        Check(quest.ClaimMilestone(QuestPeriod.Daily,25),"Goldmilestone claim");Near(player.gold-beforeGold,baseHalf.gold,"Gold500percent never multiplies fixed milestone");
        Check(!quest.ClaimMilestone(QuestPeriod.Daily,25),"No double milestone payout");quest.ClaimAll(QuestPeriod.Daily);
        Check(quest.Activity(QuestPeriod.Daily)==100&&quest.Sparkles==30&&quest.DungeonTickets==1,"All rewards with unavailable dungeon");
        Check(quest.TrySpendSparkles(10)&&quest.Sparkles==20&&!quest.TrySpendSparkles(21),"Sparkle spending validates funds");
        Check(quest.TrySpendDungeonTicket()&&quest.DungeonTickets==0&&!quest.TrySpendDungeonTicket(),"Ticket spending validates funds");
        int points=skills.TreeEarned(SkillCategory.Sweep);quest.ReportAchievement("sweep_casts",10);
        Check(quest.ClaimAchievement("sweep_casts")&&skills.TreeEarned(SkillCategory.Sweep)==points+3,"Achievement grants sweep points");
        Check(!quest.ClaimAchievement("sweep_casts"),"Same achievement cannot regrant");
        Check(skills.GrantAchievementPoints(SkillCategory.Sweep,3,"achievement:sweep_casts:0")&&skills.TreeEarned(SkillCategory.Sweep)==points+3,"Skill-side receipt protects cross-save retry");
        Check(skills.TreeEarned(SkillCategory.Wipe)==1&&skills.TreeEarned(SkillCategory.Spray)==1,"Daily rewards do not mint points in other trees");
        var loadout=skills.CaptureLoadout();string skillPath=Path.Combine(Application.temporaryCachePath,"quest-validation-"+Guid.NewGuid()+".json");
        try {SkillLoadoutStore.Save(skillPath,loadout);var restored=SkillLoadoutStore.Load(skillPath);Check(restored.version==4&&restored.achievementReceipts.Count==1,"Version4 store accepts receipt save");Check(skills.RestoreLoadout(restored),"Skill receipt load restores");}
        finally {if(File.Exists(skillPath))File.Delete(skillPath);}
        CheckSaveAndFailure();
    }
    static void CheckSaveAndFailure()
    {
        string dir=Path.Combine(Application.temporaryCachePath,"quest-runtime-"+Guid.NewGuid());Directory.CreateDirectory(dir);string path=Path.Combine(dir,"quest.json");
        try
        {
            Fresh(path);player.gold=321;player.freeStatPoint=10;player.AddAttackPower();quest.Report("kills",100);
            Check(quest.ClaimQuest(QuestPeriod.Daily,"kills"),"Persisted task claim");quest.ReportAchievement("sweep_casts",10);
            Check(quest.ClaimAchievement("sweep_casts"),"Persisted achievement claim");Check(quest.SaveNow(),"Atomic snapshot save");
            var state=JsonUtility.FromJson<QuestSaveData>(File.ReadAllText(path));state.lastSeenUtcTicks=DateTime.UtcNow.AddHours(-2).Ticks;File.WriteAllText(path,JsonUtility.ToJson(state));
            Fresh(path);Near(player.gold,321,"Player gold restored");Near(player.levelAttackPower,1,"Growth investment restored");Check(player.freeStatPoint==9,"Unspent stat points restored");
            Check(quest.Activity(QuestPeriod.Daily)==10&&!quest.ClaimQuest(QuestPeriod.Daily,"kills"),"Claimed quest survives reload");
            Check(quest.GetAchievements(SkillCategory.Sweep).First(a=>a.id=="sweep_casts").tier==2,"Achievement tier survives reload");
            Near(quest.IdleHoursAvailable,2,"Offline reward accrued by actual timestamp");
            player.goldGainPercent=10000;player.expGainPercent=10000;var idle=quest.BaselineReward(1,quest.IdleHoursAvailable);double gold=player.gold;
            Check(quest.ClaimIdleReward()&&!quest.ClaimIdleReward(),"Offline reward one claim");Near(player.gold-gold,idle.gold,"Offline fixed gold excludesbonus");
            Check(QuestProgress.Value(Domain.Data.daily.counters,"idle_days")==1,"Normal idle claim counts distinct day");
            quest.SavePathOverride=dir; // directory cannot be replaced by JSON save; old file remains intact.
            double wallet=quest.Sparkles;double oldGold=player.gold;int activity=quest.Activity(QuestPeriod.Daily);
            Check(!quest.ClaimQuest(QuestPeriod.Daily,"login"),"Failedsave cancelsclaim");Check(quest.Activity(QuestPeriod.Daily)==activity&&quest.Sparkles==wallet&&player.gold==oldGold,"Failedsave rolls back currency andprogress");
            quest.SavePathOverride=path;Check(quest.SaveNow(),"Save canrecover after failure");
            File.WriteAllText(path,"{bad json");Fresh(path);Check(quest.LastError==null,"Valid backup recovers malformed live file");
            Clean();File.WriteAllText(path,"{bad json");File.WriteAllText(path+".bak","{bad json");
            var o=new GameObject("Protected bad save",typeof(PlayerStats),typeof(QuestManager));objects.Add(o);quest=o.GetComponent<QuestManager>();quest.SavePathOverride=path;
            Check(!quest.Ensure()&&!quest.SaveNow()&&File.ReadAllText(path)=="{bad json","Both corrupt files protected from overwrite");
        }
        finally{Clean();Directory.Delete(dir,true);if(File.Exists(dir+".tmp"))File.Delete(dir+".tmp");}
    }
}
#endif
