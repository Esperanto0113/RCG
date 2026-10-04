"""Chapter 15: open fifths, slow harmonic tides, primordial mass and sacred scale."""
from chapter_score_design import INSTRUMENTS

SETTINGS={
 'normal':dict(title='태초 — 빛 이전의 거대한 침묵',bpm=56,meter=4,bars=24,lead='organ',answer='voice',
  melody=[0,None,7,2,None,12,10,None,7,3,None,2,0,None,-5,0],
  scene='상아빛 공백과 부유하는 원초얼룩. 낮은 오르간·열린 5도·먼 합창이 세계 이전의 규모를 드러내고, 희미한 종이 첫 별처럼 나타난다.'),
 'boss':dict(title='오메가더스트 — 최초의 공포',bpm=80,meter=5,bars=24,lead='trombone',answer='brass',
  melody=[0,1,7,None,0,-1,6,1,None,7,12,1,0,None,-5,0],
  scene='흑요석 껍질과 여러 팔다리, 텅 빈 불꽃 얼굴. 5박의 불균형한 거대 북, 낮은 금관의 포효, 반음 충돌로 원초적 혼돈의 압력을 만든다.'),

}

def configure(d):
 if d['role']=='promotion':
  from creation_trial_score import SETTINGS as trial
  d.update(trial);return d
 d.update(SETTINGS[d['role']]);d['edition']='태초 재편곡';d['tonic']=36
 d['rhythm']=[d['meter']/2]*2
 d['harmony']=[0,0,1,0,5,3,1,0]
 return d

def compose(d):
 if d['role']=='promotion':
  from creation_trial_score import compose as trial
  return trial(d)
 role=d['role'];m=d['meter'];bars=d['bars'];lanes=[];ids={};events=[]
 def add(name,at,dur,n,vel):
  if at>=bars*m:return
  if name not in ids:
   p,g,pan=(0,-15,0) if name=='drums' else INSTRUMENTS[name]
   if name in ('organ','choir','horn','brass'):g={'organ':-18,'choir':-15,'horn':-13,'brass':-19}[name]
   ids[name]=len(lanes);lanes.append(dict(name=name,program=p,gain=g,pan=pan,percussion=name=='drums'))
  events.append(dict(beat=round(at,5),duration=round(min(dur,bars*m-at-.01),5),lane=ids[name],note=n,velocity=max(22,min(112,round(vel)))))
 def voicing(name,at,dur,notes,vel):
  for j,n in enumerate(notes):add(name,at,dur,n,vel-j*3)
 for bar in range(bars):
  at=bar*m;phase=bar//8;local=bar%8
  if role=='normal':
   root=[36,36,37,36,31,34,37,36][(bar//2)%8]
   strength=[58,69,77][phase]
   add('organ',at,m*.97,root,strength)
   if bar%2==0:
    voicing('slowstrings',at,m*1.95,[root+12,root+19,root+26],strength*.72)
    voicing('voice',at,m*1.8,[root+24,root+31],strength*.59)
   if local in (0,4):
    add('horn',at,m*1.8,root+12,strength*.82)
    add('timpani',at,1.1,36,strength*.7)
   if local in (2,6):add('tubular',at+m*.6,2.4,60+(7 if local==6 else 2),43)
   if local==7:add('glass',at+2,1.8,74,35)
   if phase==2:
    voicing('choir',at,m*.96,[48,55,62],57)
    if local%2==0:add('taiko',at,.85,36,62)
  elif role=='boss':
   root=[36,37,36,30,36,37,34,36][local]
   strength=[83,94,104][phase]
   add('organ',at,m*.97,36,strength*.85)
   add('synthbass',at,m*.94,24,strength*.55)
   voicing('trombone',at,2.7,[root,root+7,root+12],strength)
   # Irregular limbs: heavy 3+2 pulse, a withheld strike every fourth bar.
   for j,pos in enumerate([0,1.5,3] if local%4!=3 else [0,3.75]):
    add('taiko',at+pos,.65,36 if j==0 else 43,strength-j*7)
    add('timpani',at+pos,.58,36 if j==0 else 37,strength*.87)
    add('strings',at+pos,.40,48+[0,1,7][j],strength*.7)
   voicing('choir',at,m*.93,[48,55,61],strength*.62)
   if local%2==1:
    voicing('brass',at+3,1.8,[37,44,49],strength*.78)
   if local in (0,4):add('drums',at,.2,49,64)
   if local in (2,6):add('tubular',at+2.5,2.3,49,55)
   if phase==2:
    voicing('slowstrings',at,m*.9,[60,61,67],strength*.51)
    add('horn',at+1,m*.6,55,strength*.82)

 merged={}
 for e in events:
  k=(e['beat'],e['lane'],e['note'])
  if k not in merged:merged[k]=e
  else:
   merged[k]['duration']=max(merged[k]['duration'],e['duration']);merged[k]['velocity']=max(merged[k]['velocity'],e['velocity'])
 events=sorted(merged.values(),key=lambda e:(e['beat'],e['lane'],e['note']))
 prev={}
 for e in events:
  k=e['lane'],e['note']
  if k in prev:prev[k]['duration']=min(prev[k]['duration'],max(.01,e['beat']-prev[k]['beat']-.01))
  prev[k]=e
 return dict(version=3,id=d['id'],bpm=d['bpm'],beats=bars*m,reverb=25 if role=='promotion' else 34 if role=='normal' else 26,lanes=lanes,events=events)
