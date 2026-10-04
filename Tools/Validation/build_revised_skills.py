"""Write the 26-skill catalog (five restored sweep skills + 21 reviewed skills). No artwork import."""
from pathlib import Path
import json, re, uuid

root = Path(__file__).resolve().parents[2]
folder = root / 'Assets/_Project/Data/Skills'
rows = []
def add(file, id, name, cat, damage, count, duration, cooldown, prose, details, **extra):
    rows.append(dict(file=file, skillId=id, skillName=name, category=cat, behavior=4 if cat==2 else 2 if cat==1 else 0,
        damageMultiplier=damage, targetCount=count, actionDuration=duration, cooldown=cooldown,
        description=prose+'\n'+details, **extra))

add('Sweep_Basic','sweep_basic','국토평정 쓸기',0,2.2,5,.65,5,'빗자루를 빠르게 휘둘러 전방의 쓰레기를 한꺼번에 쓸어낸다.','대상마다 공격력 220% 피해.')
add('Sweep_Chain','sweep_chain','제국횡단 쓸기',0,2.8,10,.85,8,'제국의 끝까지 뻗을 듯한 쓸기로 적들을 관통한다.','대상마다 공격력 280% 피해. 후방 피해 감소 없음.')
add('Sweep_Frenzy','sweep_frenzy','용왕의 숨결 쓸기',0,3.2,10,1,11,'용의 숨결처럼 거센 청소 바람으로 오염을 휩쓴다.','공격력 320%. 최대 체력인 적에게 피해 +50%.',fullHealthBonusPercent=50)
add('Sweep_Serious','sweep_serious','마계평정 쓸기',0,3,15,1.1,13,'마계조차 잠재우는 쓸기로 약해진 적들을 정리한다.','공격력 300%. 잃은 체력 비율에 따라 피해 최대 +100%.',missingHealthBonusPercent=100)
add('Sweep_Combo','sweep_combo','신역소거 쓸기',0,4.5,15,1.25,16,'신의 영역에 쌓인 오염까지 베어낸다.','공격력 450%. 방어력 40% 무시.',skillArmorIgnorePercent=40)
add('Sweep_Dimension','sweep_dimension','차원절단 쓸기',0,5,20,1.4,18,'차원을 가르는 쓸기가 처치한 적 너머로 이어진다.','첫 피해 500%. 남은 힘 60% + 180% 전이(상한 500%). 미처치 시 종료.',chainCarryRate=.6,chainBaseMultiplier=1.8)
rows[-1]['behavior']=1
add('Sweep_Creation','sweep_creation','천지개벽 쓸기',0,8,20,1.8,28,'온 힘을 담은 빗자루로 전방의 오염을 쓸어버린다.','현재 묶음 전체에 각각 공격력 800% 피해.')

add('Wipe_Focus','wipe_focus','재앙말소 닦기',1,7,1,.7,6,'재앙의 근원을 힘껏 문질러 깊은 피해를 남긴다.','공격력 700%. 정예·보스에게 피해 +30%.',eliteBonusPercent=30)
add('Wipe_ArmorStrip','wipe_armor_strip','저주말소 닦기',1,3,1,.65,5,'오염 깊숙이 걸레를 밀어 넣어 계속 벗겨지는 상처를 남긴다.','공격력 300% + 마모 2중첩. 중첩당 초당 45%, 8초, 최대 5중첩.',wearStacks=2)
add('Wipe_Frenzy','wipe_frenzy','역린박리 닦기',1,6.5,1,.85,10,'용의 역린조차 벗겨내는 손길로 방어를 허문다.','공격력 650%. 방어 감소 20% + 마모당 4%(최대 40%), 10초.',armorReductionPercent=20,armorReductionPerWear=4,effectDuration=10)
add('Wipe_Serious','wipe_serious','불멸말소 닦기',1,4.5,1,.9,9,'지워지지 않는 오염을 집요하게 문질러 닳게 한다.','공격력 450% + 마모 3중첩. 모든 마모를 8초로 갱신.',wearStacks=3,refreshWear=1)
add('Wipe_Combo','wipe_combo','권능말소 닦기',1,24,1,1.6,20,'단 한 번의 닦기로 신의 권능마저 꿰뚫는다.','공격력 2400%. 방어력 60% 무시.',skillArmorIgnorePercent=60)
add('Wipe_Causality','wipe_causality','인과말소 닦기',1,8,1,.8,18,'적에게 남은 마지막 흔적까지 닦아낸다.','공격력 800%. 적중 후 체력 일반 20%·정예 10%·보스 3% 이하면 처형.',executeNormalPercent=20,executeElitePercent=10,executeBossPercent=3)
add('Wipe_Creation','wipe_creation','세계창조 닦기',1,16,1,1.5,24,'쌓인 오염을 한 번에 지워 티끌 없는 세계를 드러낸다.','공격력 1600% + 소비한 마모당 160%. 남은 마모 피해 즉시 정산.',consumeWear=1,wearBurstPerStack=1.6)

add('Spray_Detergent','spray_detergent','재난진압 뿌리기',2,1.5,1,.5,10,'진압용 세제로 적의 공격 기세를 꺾는다.','공격력 150%. 적 공격력 -20%, 8초.',attackReductionPercent=20,effectDuration=8)
add('Spray_Strong','spray_strong','만능용제 뿌리기',2,0,1,.45,8,'질긴 오염과 단단한 겉면을 불려 다음 청소를 준비한다.','불림 +35%, 방어력 -15%, 8초.',wetDamageBonusPercent=35,armorReductionPercent=15,effectDuration=8)
add('Spray_Frenzy','spray_frenzy','태초의 이슬 뿌리기',2,0,1,.65,16,'생명의 이슬로 오염을 불리고 몸에 활력을 되찾는다.','불림 +25%. 자신 공속 +20%, 초당 최대 HP 0.5% 회복. 8초.',wetDamageBonusPercent=25,attackSpeedBuffPercent=20,regenMaxHPPerSecond=.5,effectDuration=8)
add('Spray_Serious','spray_serious','용왕의 폭압 뿌리기',2,5,1,.75,12,'압축한 물줄기로 적을 꿰뚫고 예리한 공격을 준비한다.','공격력 500%. 불림 +20%, 자신 치명타 확률 +10%p. 8초.',wetDamageBonusPercent=20,criticalChanceBuff=10,effectDuration=8)
add('Spray_Combo','spray_combo','심연침식 뿌리기',2,1.5,1,.65,14,'깊숙이 스미는 용제로 마모를 오래도록 악화시킨다.','공격력 150%. 받는 지속 피해 +40%, 10초. 마모 +4초(최대 12초).',dotVulnerabilityPercent=40,wearExtension=4,effectDuration=10)
add('Spray_Divine','spray_divine','신성용해 뿌리기',2,0,1,.8,18,'신성한 방어를 녹여 결정적인 일격을 준비한다.','불림 +50%, 방어력 -25%, 자신 치명타 피해 +40%p. 10초.',wetDamageBonusPercent=50,armorReductionPercent=25,criticalDamageBuff=40,effectDuration=10)
add('Spray_Creation','spray_creation','창세의 첫물 뿌리기',2,0,1,1,30,'세상의 첫 오염을 씻던 물로 청소의 힘을 일깨운다.','불림 +70%, 지속 피해 +50%. 자신 공속 +30%, 치확 +15%p, 치피 +50%p. 12초.',wetDamageBonusPercent=70,dotVulnerabilityPercent=50,attackSpeedBuffPercent=30,criticalChanceBuff=15,criticalDamageBuff=50,effectDuration=12)

intro=[]
for suffix, title, damage, count, hits, cooldown in [
    ('basic','열심히 쓸기',1.5,3,1,5),
    ('chain','더 열심히 쓸기',2,3,1,7),
    ('frenzy','마구 쓸기',2.4,3,3,9),
    ('serious','진심 쓸기',4,5,1,14),
    ('combo','진심 연속 쓸기',6,5,5,20),
]:
    detail=f'대상마다 총 공격력 {damage*100:g}% 피해, {hits}회 타격.'
    if suffix=='chain': detail='첫 피해 200%. 처치 시 남은 공격력만 다음 적에게 전달, 최대 3마리.'
    intro.append(dict(file='Sweep_Intro_'+suffix.title(),skillId='sweep_intro_'+suffix,skillName=title,
        category=0,behavior=1 if suffix=='chain' else 0,damageMultiplier=damage,targetCount=count,
        hitCount=hits,actionDuration=.79,cooldown=cooldown,range=7,
        chainCarryRate=1 if suffix=='chain' else 0,
        description='빗자루로 전방의 적을 '+('연속으로 쓸어낸다.' if hits>1 else '힘껏 쓸어낸다.')+'\n'+detail))
rows=intro+rows
header=(folder/'Sweep_Basic.asset').read_text().split('  m_EditorClassIdentifier:')[0]+'  m_EditorClassIdentifier:\n'
guids=[]
orders=[0,0,0]
for i,row in enumerate(rows):
    name=row['file']; path=folder/(name+'.asset'); meta=Path(str(path)+'.meta')
    if not meta.exists():
        guid=uuid.uuid5(uuid.NAMESPACE_URL,'rcg/revised-skills/'+name).hex
        meta.write_text(f'fileFormatVersion: 2\nguid: {guid}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n')
    guids.append(re.search(r'guid: (\w+)',meta.read_text())[1])
    values=dict(icon='{fileID: 0}',motion='{fileID: 0}',visualEffect='{fileID: 0}',displayOrder=orders[row['category']],range=16,laneRadius=1.5,hitCount=1,
        effectDuration=0,armorReductionPercent=0,wetDamageBonusPercent=0,shieldMaxHPPercent=0,attackReductionPercent=0)
    # Rebuilding balance data must not discard approved artwork bindings.
    if path.exists():
        existing = path.read_text()
        for field in ('icon', 'motion', 'visualEffect'):
            match = re.search(r'^  ' + field + r': (.+)$', existing, re.MULTILINE)
            if match:
                values[field] = match[1]
    values.update({k:v for k,v in row.items() if k!='file'})
    orders[row['category']]+=1
    text=re.sub(r'  m_Name: .*','  m_Name: '+name,header)
    for k,v in values.items():
        if k in ('description','skillName'): v=json.dumps(v,ensure_ascii=False)
        text+=f'  {k}: {v}\n'
    path.write_text(text)
catalog=folder/'StarterSkillCatalog.asset'
catalog.write_text(catalog.read_text().split('  skills:')[0]+'  skills:\n'+''.join(f'  - {{fileID: 11400000, guid: {g}, type: 2}}\n' for g in guids))
print('26 skills written; existing IDs and GUIDs retained, no animation imports')
