"""A new chapter-15 trial composition: judgment, absence, motion, abyss, judgment, silence.
No organ wall, previous melody, or previous five-hit kick pattern is reused.
"""
from chapter_score_design import INSTRUMENTS

SETTINGS=dict(title='무명의 신 — 창세 이전의 심판',bpm=88,meter=3,bars=48,
 lead='trombone',answer='englishhorn',edition='승급전 신규 작곡 · 무명의 신',
 melody=[2,5,4,-3,0,-2,-3,-7,2,7,5,4,0,-2,-5,-3],
 harmony=[0,1,0,5,3,1,4,4],rhythm=[1.5,1.5],
 time_signature_override='6/8',
 scene='새로운 6/8박 곡. 심판의 첫 충격 → 홀로 남은 목관 → 다가오는 현악 → 심연의 합창 → 심판의 재현 → 숨을 죽이는 공백. 무거운 타격과 여백, 독립된 단조 선율로 태초의 존재와 인간의 거리감을 표현한다.')

def compose(d):
 lanes=[];ids={};events=[];total=144
 def add(name,at,duration,note,velocity):
  if at>=total:return
  if name not in ids:
   program,gain,pan=(0,-16,0) if name=='drums' else INSTRUMENTS[name]
   gains={'choir':-17,'horn':-13,'trombone':-15,'synthbass':-19,'englishhorn':-9,'strings':-18,'slowstrings':-19}
   lanes.append(dict(name=name,program=program,gain=gains.get(name,gain),pan=pan,percussion=name=='drums'));ids[name]=len(lanes)-1
  events.append(dict(beat=at,duration=min(duration,total-at-.01),lane=ids[name],note=note,velocity=max(22,min(112,int(velocity)))))
 def chord(name,at,duration,notes,velocity):
  for j,n in enumerate(notes):add(name,at,duration,n,velocity-j*3)
 # Chords are spelled explicitly, not generated from a repeated generic degree pattern.
 harmony=[(38,[50,57,65]),(39,[51,58,67]),(38,[50,57,65]),(34,[50,58,65]),
          (31,[50,55,62]),(39,[51,58,67]),(33,[50,57,64]),(33,[49,57,64])]
 # Eight-bar melodic sentences: rests and notes that cross bar lines are intentional.
 sentence=[(0,2.7,62),(3.5,1.0,65),(4.5,1.35,64),(6,4.2,57),
           (10.5,1.2,60),(12,2.8,58),(15,3.8,57),(19.5,1.25,53),(21,2.6,57)]
 for bar in range(48):
  at=bar*3;section=bar//8;local=bar%8
  root,notes=harmony[(local//2+section)%8]
  # Opening and reprise use the same judgment chord; the rest has real breathing room.
  impact=bar in (0,4,16,24,32,36,40)
  if impact:
   chord('trombone',at,1.35,[38,45,50],110)
   chord('horn',at,2.65,[50,57,65],101)
   chord('choir',at,2.8,[50,57,62],93)
   add('taiko',at,.8,36,111);add('timpani',at,1.1,38,105)
   add('drums',at,.16,36,99);add('drums',at,.3,49,79)
   add('tubular',at,2.7,63,66)
  # Bass moves by phrase, instead of pulsing the same sub note on every beat.
  if local%2==0:
   add('cello',at,5.8,root,72 if section not in (1,5) else 51)
   if section in (0,3,4):add('synthbass',at,5.5,26,55)
  if section in (0,4):
   # Weight, then a response from the high strings: distinct from constant brass saturation.
   chord('slowstrings',at,2.8,notes,72 if section==0 else 86)
   if local in (2,6):chord('choir',at,5.4,[notes[0],notes[1],notes[2]-12],65)
   if local%2==1:
    add('timpani',at+1.5,.55,45,76)
    add('taiko',at+2.5,.25,43,56)
   if local in (3,7):chord('trombone',at,2.3,[root+12,root+19],84)
  elif section==1:
   # Human-scale answer, distant from the opening mass.
   if local%2==0:chord('slowstrings',at,5.75,[notes[0],notes[1]],49)
   if local in (1,5):add('harp',at+1.5,1.4,74 if local==1 else 70,42)
  elif section==2:
   # Approaching force: compound-meter string motion, no old kick/ghost-hit riff.
   for i in range(6):
    n=[notes[0],notes[1],notes[0]+12,notes[1],notes[2],notes[1]][i]
    add('strings',at+i*.5,.29,n,66+[8,-9,-4,5,-8,-3][i])
   if local%2==0:add('timpani',at,.7,root+12,78)
   if local in (3,7):add('taiko',at+1.5,.6,36,91)
   chord('slowstrings',at,2.8,[notes[0],notes[1]],59)
  elif section==3:
   # A vast unmeasured-feeling choral abyss over a measured low heartbeat.
   if local%2==0:
    chord('choir',at,5.8,[50,57,63 if local<4 else 64],78)
    chord('voice',at,5.7,[62,69],54)
   if local in (2,6):add('timpani',at,.8,38,83)
   if local==7:
    for i in range(6):add('timpani',at+i*.5,.25,45,45+i*9)
  else:
   # Return to scale and silence; the final two bars leave room for the next judgment.
   if local<6:
    chord('slowstrings',at,2.85,[notes[0],notes[1]],58)
    if local%2==0:chord('choir',at,5.4,[50,57,61],61)
   else:
    add('cello',at,2.85,33,46)
    if local==6:chord('voice',at,5.8,[57,61],44)
 # Entirely new phrasing, including an exposed solitary English horn statement.
 for section in (0,1,2,4,5):
  base=section*24
  instrument='englishhorn' if section in (1,5) else 'horn'
  for pos,duration,n in sentence:
   if section==0 and pos<6:continue
   if section==5 and pos>=18:continue
   variation=12 if section==4 and pos>=12 else -5 if section==2 else 0
   add(instrument,base+pos,duration,n+variation,62 if section in (1,5) else 89)
   if section==4 and pos in (0,6,12):add('strings',base+pos,duration,n+12,68)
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
 return dict(version=3,id=d['id'],bpm=88,beats=144,reverb=28,lanes=lanes,events=events)
