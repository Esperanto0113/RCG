"""Map ecology, boss obligation/menace, and solemn promotion trials.
V3 replaces combat arrangements instead of accelerating the field arrangement.
"""
import random
from chapter_score_design import designs as old_designs, SCALES, INSTRUMENTS
from compose_chapter_score import compose as field_arrangement

# Map habitat / ordinary monsters / boss silhouette / promotion silhouette.
CONTEXT = [
 ('노을빛 주택가 골목','휴지·캔·껌의 작고 장난스러운 움직임','왕관과 홀을 든 둔중한 쓰레기 봉투왕','탄성 주먹과 거대한 껌 몸체 앞에서 치르는 첫 정화 서약'),
 ('청록빛 수면과 도시 하수도','물때방울·머리카락·비누찌꺼기가 떠다니는 습한 공간','녹슨 관의 악어턱과 겹겹의 날카로운 관 이빨','격자 왕관과 검은 촉수를 지닌 거대한 하수 군주'),
 ('회갈색 벽지와 희미한 창빛','포자·벽지유령·먼지박쥐의 불안한 생태','깨진 창문 얼굴을 가진 육중한 곰팡이 벽 골렘','보랏빛 포자낭과 뿌리 다리의 군주를 정화하는 격리 의식'),
 ('구리색 배관과 주황빛 폐유 공장','기름방울·녹슨 나사·폐필터의 기계적 움직임','유압 턱·노란 실린더·무한궤도의 거대 압축기','피스톤 엄니와 굴착기 철갑을 두른 짐승 앞의 고온 정화'),
 ('회색 철골과 녹색 처리 라인','고철·전선·분진봇의 반복 작업','두 개의 톱니 롤러와 기계팔을 가진 대형 분쇄기','진공포·걸레 터빈을 갖춘 폭주 병기와 자동화 시험'),
 ('보랏빛 번개 아래 봉쇄 매립지','자각한 폐기물·드론·폐차괴물이 된 국가 재난','빛나는 보라 균열을 둘러싼 고철 고리와 파편 다리','차량·철근·쓰레기 지층으로 쌓인 산 같은 거신'),
 ('진홍빛 왕궁 회랑과 금빛 문양','저주걸레·촛농·먼지시종의 뒤틀린 왕실 일상','보랏빛 연미복과 쟁반 방패를 든 오만한 먼지 집사','넓은 방패·왕관 문장·붉은 망토의 저주받은 기사 갑주'),
 ('보라 마력과 황동 마도공장','마력찌꺼기·잿가루·폐마석의 불안정한 순환','관 모양 팔과 푸른 액체 혈관을 지닌 폐수 거인','황동 용광로의 몸·잿불 왕관·용융 심장을 지닌 황제'),
 ('옥색 수액과 병든 세계수의 뿌리','독이끼·포자요정·썩은 씨앗 속 남은 생명','검은 수액 드레스와 가시 왕관을 쓴 냉혹한 여왕','분절된 갑각·감염낭·원형 턱으로 뿌리를 먹는 거대 역병충'),
 ('잿빛 용골과 붉은 용암 산맥','재비늘·유황·그을음 도마뱀의 고대 성역','화산 갑옷과 유황 엄니를 가진 거대한 둥지의 주인','천년의 비늘·접힌 날개·무거운 발톱을 지닌 용'),
 ('독성 녹광과 마계의 검은 첨탑','저주폐기물·악취임프·폐마도구의 황야','오페라 망토·말린 뿔·독성 향로를 든 악취 귀족','저주 유물 왕관·흑요석 갑옷·거대 손을 지닌 폐기물 마왕'),
 ('백금색 천상도시와 빛바랜 구름','빛먼지·먹구름 정령·검은 깃털의 성역','은빛 뿔과 번개 갈기를 가진 먹구름 사자 성수','금이 간 광륜과 오염된 여섯 날개의 슬픈 대천사'),
 ('녹청 신전과 썩어가는 성물','부패사도·오염성물·역병향로의 금지된 제의','눈가리개·부유 석판·향 고리를 가진 신탁자','갈라진 도자기 얼굴·마른 가지 왕관·병든 심장의 신'),
 ('청보라 균열과 떠다니는 세계 잔해','시간찌꺼기·차원파편·균열벌레의 어긋난 움직임','비대칭 돌 팔다리와 청록 가슴 균열의 수문장','부서진 행성·건축 잔해·공허의 고리와 거대한 눈'),
 ('상아색 별빛과 창세 이전의 공백','원초얼룩·혼돈방울·별 껍질만 존재하는 시작 이전','흑요석 껍질·여러 팔다리·텅 빈 불꽃 얼굴의 혼돈','상아빛 핵·검은 먹의 몸·금빛 균열을 품은 최초의 티끌'),
]
# Each tuple: tempo, meter, key, scale, lead, answer, theme, distinct harmony.
BOSSES = [
 (100,4,48,'minor','bassoon','horn',[0,0,1,4,3,None,1,-1,0,3,2,1,0,None,4,1],[0,0,5,1,0,3,1,4]),
 (92,5,43,'phrygian','cello','bassoon',[0,None,1,0,-1,4,1,None,3,0,2,1,-2,0,4,1],[0,1,0,5,1,3,0,4]),
 (84,4,45,'harmonic','organ','englishhorn',[0,1,None,4,3,1,0,None,-1,2,1,4,0,3,1,0],[0,5,1,0,3,1,5,4]),
 (80,4,40,'phrygian','trombone','overdrive',[0,0,None,1,0,-1,0,None,4,1,3,0,1,None,-1,0],[0,0,1,0,5,1,3,0]),
 (116,3.5,42,'minor','saw','trombone',[0,1,0,4,0,2,1,None,3,1,0,5,4,1,0,None],[0,1,0,3,5,0,1,4]),
 (104,5,49,'whole','horn','glass',[0,2,None,1,4,1,3,0,5,2,0,None,4,3,1,0],[0,2,0,4,1,5,3,0]),
 (96,3,50,'harmonic','cello','organ',[0,4,3,1,None,2,0,-1,3,4,1,0,5,2,1,0],[0,4,1,5,3,6,1,4]),
 (100,3.5,41,'phrygian','trombone','glass',[0,1,4,None,0,3,1,5,4,2,0,1,None,3,1,0],[0,1,5,0,3,1,4,0]),
 (86,3,47,'minor','cello','oboe',[4,3,None,1,0,-1,2,3,1,None,4,5,3,1,0,-1],[0,5,1,4,3,5,0,4]),
 (96,3,43,'phrygian','horn','trombone',[0,4,1,0,None,3,1,-1,0,5,4,1,3,None,1,0],[0,1,5,3,0,5,1,4]),
 (108,4,42,'harmonic','trombone','organ',[0,1,4,3,0,None,-1,1,5,4,1,0,3,2,1,0],[0,1,5,4,3,6,1,0]),
 (90,3,46,'minor','horn','violin',[0,4,5,3,1,None,0,-1,2,4,3,1,None,5,4,0],[0,5,3,4,1,5,0,4]),
 (76,5,37,'phrygian','organ','choir',[0,None,1,4,1,0,-1,None,3,1,0,4,2,1,0,None],[0,1,0,5,3,1,0,4]),
 (106,3.5,42,'whole','saw','horn',[0,3,1,None,4,2,5,1,0,4,None,2,3,5,1,0],[0,3,1,4,2,0,5,1]),
 (112,5,48,'harmonic','brass','strings',[0,1,4,7,3,1,0,None,5,2,6,4,1,-1,3,0],[0,1,5,3,6,1,0,4]),
]
PROMOTIONS = [
 (84,4,60,'major','horn','oboe',[0,4,7,6,4,None,3,2,1,3,5,4,2,1,4,0],[0,3,5,4,1,3,4,0]),
 (80,3,62,'dorian','englishhorn','harp',[0,3,4,7,6,4,None,2,1,4,6,5,3,2,4,0],[0,3,1,4,5,3,4,0]),
 (76,4,57,'harmonic','oboe','horn',[0,2,4,7,5,3,None,1,2,4,6,5,3,1,4,0],[0,5,3,4,1,3,4,0]),
 (92,3,50,'harmonic','horn','trombone',[0,4,5,7,6,4,3,1,2,5,4,6,3,2,1,0],[0,3,6,2,5,1,4,0]),
 (94,4,62,'lydian','horn','square',[0,3,4,7,9,7,6,4,2,4,5,7,6,3,4,0],[0,4,1,5,3,0,4,0]),
 (78,4,50,'minor','horn','choir',[0,4,7,9,7,5,None,4,3,5,6,4,2,1,4,0],[0,5,3,6,1,3,4,0]),
 (88,4,62,'harmonic','trumpet','horn',[0,4,7,6,4,3,2,None,1,3,5,7,6,4,2,0],[0,3,6,2,5,1,4,0]),
 (96,3,50,'harmonic','brass','organ',[0,4,7,6,5,3,4,1,2,6,7,5,4,3,1,0],[0,5,3,6,1,4,5,0]),
 (82,3,62,'dorian','flute','horn',[0,3,4,6,7,5,4,None,2,3,5,7,6,4,2,0],[0,3,1,4,5,3,4,0]),
 (76,4,50,'harmonic','horn','choir',[0,4,7,11,9,7,6,4,5,7,9,6,4,3,1,0],[0,5,3,6,1,3,4,0]),
 (88,4,48,'harmonic','organ','horn',[0,4,7,6,3,1,4,5,7,9,6,4,3,2,1,0],[0,5,1,4,3,6,4,0]),
 (72,4,62,'harmonic','choir','englishhorn',[0,4,6,7,5,3,2,None,4,7,9,6,5,3,1,0],[0,3,5,4,1,6,4,0]),
 (88,4,50,'harmonic','brass','choir',[0,4,7,9,6,4,1,3,5,7,11,9,6,4,2,0],[0,5,3,6,1,4,5,0]),
 (76,5,54,'minor','horn','piano',[0,4,7,None,6,3,1,4,9,7,5,3,2,6,4,0],[0,5,1,4,3,6,4,0]),
 (80,4,60,'lydian','horn','choir',[0,4,7,9,11,9,7,6,4,5,7,9,6,4,2,0],[0,4,5,3,1,3,4,0]),
]
NORMAL_THEMES=[
 [0,2,4,None,3,2,1,0,4,5,None,4,2,1,-1,0],
 [0,None,3,2,4,None,1,0,None,4,6,3,2,None,1,0],
 [0,None,1,4,3,None,-1,0,2,1,None,5,3,1,None,0],
 [0,2,None,3,4,2,None,0,1,4,3,None,5,2,1,0],
 [0,None,2,4,6,3,None,2,1,3,5,None,4,2,0,None],
 [0,None,-1,2,3,None,1,0,4,None,3,1,2,None,-2,0],
 [0,2,3,4,None,2,1,0,4,6,3,None,5,2,1,0],
 [0,3,1,4,6,2,None,5,4,1,3,None,2,6,4,0],
 [0,None,3,1,4,3,None,2,1,None,4,6,3,2,1,0],
 [0,None,4,6,7,None,4,2,3,5,None,4,1,0,None,-1],
 [0,None,1,3,0,4,None,1,-1,0,2,None,3,1,0,None],
 [0,None,4,6,None,5,3,2,4,None,7,5,3,None,2,0],
 [0,None,-1,1,0,None,4,1,3,None,0,-2,1,None,0,None],
 [0,None,2,5,1,None,4,3,None,6,2,4,1,None,3,0],
 [0,None,4,None,6,7,None,3,2,None,4,7,9,None,6,0],
]

def designs():
 result=old_designs()
 for d in result:
  c=d['chapter'];role=d['role']; env,mobs,boss,trial=CONTEXT[c-1]
  d['ecology']=mobs;d['boss_form']=boss;d['trial_form']=trial
  if role=='normal':
   d['melody']=NORMAL_THEMES[c-1];d['scene']=f'{env}. {mobs}를 반영한 탐색과 반복 사냥의 호흡.'
   d['emotional_goal']='장소의 색·이야기·몹의 생태'
  else:
   row=(BOSSES if role=='boss' else PROMOTIONS)[c-1]
   bpm,meter,tonic,scale,lead,answer,theme,harmony=row
   d.update(bpm=bpm,meter=meter,tonic=tonic,scale=scale,lead=lead,answer=answer,melody=theme,harmony=harmony,bars=32)
   d['rhythm']=[meter/2,meter/2] if role=='promotion' else [meter*.375,meter*.125,meter*.25,meter*.25]
   d['emotional_goal']='압박감 · 의무감 · 위압감' if role=='boss' else '웅장함 · 거대함 · 승급의 숭고함'
   d['scene']=f'{env}. '+(f'{boss}: 낮은 압력과 피할 수 없는 전진.' if role=='boss' else f'{trial}: 거대한 시험 앞의 경외와 정화의 서약.')
   d['title']=('물러설 수 없는 '+['골목','배수관','폐건물','압착실','처리시설','봉쇄선','왕실 회랑','마도 수조','검은 수액','유황 둥지','독기의 궁정','폭풍 성역','신탁','차원의 문','혼돈'][c-1]) if role=='boss' else ['첫 정화의 서약','청록 수문의 대의식','포자를 걷어내는 맹세','불길 속 강철의 자격','기계보다 굳센 의지','거신 앞에 선 정화자','왕실 기사의 숭고한 서약','잿불 왕관을 넘어','세계수의 생명을 잇는 자','천년 용 앞의 경외','마왕의 왕좌를 정화하라','빛바랜 날개를 위한 성가','신좌에 맞서는 정화의 의지','버려진 세계를 짊어지고','최초의 티끌과 창세의 서약'][c-1]
 from primordial_score import configure
 for d in result:
  if d["chapter"]==15: configure(d)
 result.sort(key=lambda x:(x['chapter'],['normal','boss','promotion'].index(x['role'])))
 return result

# Each chapter has a characteristic pulse and a color instrument.
PULSES=[[0,.5,.875],[0,.3,.7],[0,.625],[0,.5],[0,2/7,4/7,6/7],
 [0,.2,.6,.9],[0,2/3],[0,3/7,5/7],[0,.5,5/6],[0,.5],[0,.375,.75],
 [0,1/3,5/6],[0,.4,.8],[0,1/7,4/7],[0,.2,.5,.8]]
COLORS=['clarinet','vibes','celesta','marimba','epiano','glass','harpsichord','glass','harp','flute','organ','harp','tubular','echoes','piano']

def compose(d):
 if d["chapter"]==15:
  from primordial_score import compose as primordial
  return primordial(d)
 if d['role']=='normal':
  s=field_arrangement(d)
  # Environmental fields leave space around attacks; melodies no longer share v2's themes.
  for e in s['events']:
   name=s['lanes'][e['lane']]['name']
   if name=='drums': e['velocity']=max(22,round(e['velocity']*.72))
   elif name==d['lead']: e['duration']*=1.06;e['velocity']=max(22,round(e['velocity']*.91))
  previous={}
  for e in s['events']:
   e['duration']=min(e['duration'],max(.01,s['beats']-e['beat']-.01))
   key=(e['lane'],e['note'])
   if key in previous:
    old=previous[key];old['duration']=min(old['duration'],max(.01,e['beat']-old['beat']-.01))
   previous[key]=e
  s['version']=3
  return s
 c=d['chapter'];m=d['meter'];promo=d['role']=='promotion'
 rng=random.Random(310926+c*101+int(promo));scale=SCALES[d['scale']]
 lanes=[];ids={};events=[]
 def pitch(deg):
  o,i=divmod(deg,len(scale));return d['tonic']+12*o+scale[i]
 def add(name,at,dur,n,vel):
  if at>=d['bars']*m:return
  if name not in ids:
   ids[name]=len(lanes)
   p,g,pan=(0,-15,0) if name=='drums' else INSTRUMENTS[name]
   if name=='choir':g=-17 if promo else -23
   lanes.append(dict(name=name,program=p,gain=g,pan=pan,percussion=name=='drums'))
  events.append(dict(beat=round(at,5),duration=round(max(.05,dur),5),lane=ids[name],note=int(max(24,min(96,n))),velocity=int(max(25,min(110,vel+rng.uniform(-3,3))))))
 def note(name,at,dur,deg,vel,low=False):
  n=pitch(deg)
  lo,hi=(31,49) if low else (48,78) if name not in ('harp','celesta','glass') else (60,86)
  while n<lo:n+=12
  while n>hi:n-=12
  add(name,at,dur,n,vel)
 def harmony(name,at,dur,root,vel,sus=False):
  # Root, fifth, tenth in distinct octaves gives the ceremonial ensemble physical size.
  for j,deg in enumerate([root,root+4,root+(8 if sus else 9)]):
   n=pitch(deg)
   while n<48:n+=12
   while n>84:n-=12
   add(name,at+.009*j,dur,n,vel-4*j)
 for bar in range(32):
  at=bar*m;section=bar//8;phrase=bar%8;root=d['harmony'][(bar//2)%8]
  if promo:
   vel=[65,77,69,88][section]+min(c,12)*.6
   # A slow two-bar vow, a suspended middle, and a broad final statement.
   inst=d['lead'] if section!=2 else d['answer']
   for j,pos in enumerate([0,m*.5]):
    deg=d['melody'][(bar*2+j)%16]
    if deg is None:continue
    if phrase==0 and j==0:deg=root
    note(inst,at+pos,m*.47,deg,vel)
   harmony('slowstrings',at,m*.96,root,vel*.68,sus=section==2)
   harmony('choir',at,m*.98,root,vel*(.49 if c<=3 else .65),sus=section==2)
   note('cello',at,m*.94,root,vel*.85,True)
   if section in (1,3) or c>=6:
    harmony('horn',at,m*.91,root,vel*.58)
   # Map-specific identity remains audible underneath the shared sense of ceremony.
   color=COLORS[c-1]
   for j,pos in enumerate([m*.125,m*.5,m*.75]):
    note(color,at+pos,m*.22,root+[4,7,9][(j+c)%3],vel*.53)
   if c in (4,5,8):
    for j,pos in enumerate(PULSES[c-1]):note('marimba' if c==4 else 'square',at+pos*m,.22,root+[0,4,2,4][j],vel*.42)
   if c in (2,9):
    for j in range(6):note('harp',at+j*m/6,.6,root+[0,4,7,9,7,4][j],vel*.45)
   if c in (3,7,11,13) and section in (1,3):harmony('organ',at,m*.9,root,vel*.55)
   if c in (6,10,13,14,15) and section==3:
    harmony('brass',at,m*.85,root,vel*.62)
    note('violin',at+m*.25,m*.65,root+11,vel*.68)
   # Low ceremonial drums: no dance backbeat, no triumphant ending jingle.
   note('timpani',at,.9,root,vel*.83,True)
   if bar%2==1:note('timpani',at+m*.67,.55,root+4,vel*.58,True)
   if c>=6 and section!=2:note('taiko',at,m*.4,root,vel*.7,True)
   if phrase in (0,4):add('drums',at,.3,49,vel*.5)
   if phrase==7:
    for j in range(4):note('timpani',at+m-1+j*.25,.18,root+4,vel*(.4+j*.12),True)
  else:
   vel=[76,85,78,93][section]
   # The bass remains rooted while the harmony moves: the opponent controls the room.
   pedal=d['harmony'][(bar//8)*2]
   note('cello' if c not in (5,8,14) else 'synthbass',at,m*.94,pedal,vel*.85,True)
   lowinst='trombone' if c in (1,4,8,10,11,15) else 'organ' if c in (3,7,13) else 'horn'
   note(lowinst,at,m*.58,pedal,vel*.69,True)
   # A short pressure motif, followed by space, never a comic chase melody.
   for j,pos in enumerate([0,m*.375,m*.625]):
    deg=d['melody'][(bar*3+j)%16]
    if deg is None:continue
    note(d['lead'],at+pos,m*(.3 if j==0 else .16),deg,vel)
   if phrase in (3,7):note(d['answer'],at+m*.5,m*.45,root+1,vel*.8)
   harmony('strings',at,m*.84,root,vel*.53,sus=phrase in (2,6))
   # Different bodily weight and gait per monster, in its own meter.
   for j,frac in enumerate(PULSES[c-1]):
    pos=at+frac*m
    note('timpani',pos,.43,pedal+(4 if j%2 else 0),vel*(.83 if j==0 else .59),True)
    if c in (4,5,8):note('overdrive' if c==4 else 'saw',pos,.24,pedal,vel*.62,True)
    elif c in (2,3,9):note('pizz',pos,.21,root+[0,1,4,2][j],vel*.72)
    else:note('strings',pos,.29,root+[0,4,1,4][j],vel*.72)
   # Physical threat: metallic crush, liquid swell, spore drift, wings or fractured space.
   color=COLORS[c-1]
   if c in (2,8,9):
    for j in range(3):note(color,at+m*.2+j*m*.19,.48,root+[4,2,1][j],vel*.48)
   elif c in (3,6,13,14,15):
    if bar%2==0:note(color,at+m*.55,m*.4,root+1,vel*.43)
   elif c in (4,5):
    add('drums',at+m*.5,.15,56,vel*.72)
   else:
    if phrase%2:note(color,at+m*.75,.4,root+4,vel*.5)
   # March-like obligation: restrained snare, a heavy downbeat and unresolved end of phrase.
   add('drums',at,.18,36,vel*.75)
   if c not in (2,3,9,13):add('drums',at+m*.5,.15,38,vel*.59)
   if section in (1,3) and c>=6:harmony('choir',at,m*.93,root,vel*.44,sus=True)
   if phrase==7:
    note('trombone',at+m*.5,m*.47,root+1,vel*.72)
    add('drums',at+m*.75,.2,41,vel*.7)
 # Merge unisons and prevent a sampler note-off cutting a rearticulation short.
 merged={}
 for e in events:
  k=(e['beat'],e['lane'],e['note'])
  if k in merged:
   merged[k]['duration']=max(merged[k]['duration'],e['duration']);merged[k]['velocity']=max(merged[k]['velocity'],e['velocity'])
  else:merged[k]=e
 events=sorted(merged.values(),key=lambda e:(e['beat'],e['lane'],e['note']))
 prev={}
 for e in events:
  k=(e['lane'],e['note'])
  if k in prev:
   old=prev[k];old['duration']=min(old['duration'],max(.01,e['beat']-old['beat']-.01))
  prev[k]=e
 return dict(version=3,id=d['id'],bpm=d['bpm'],beats=32*m,reverb=(24+min(c,12)*.6) if promo else (14+min(c,12)*.5),lanes=lanes,events=events)
