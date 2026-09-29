"""Arrange the independent briefs into multi-instrument scores and portable MIDI."""
import math
import random
import struct
from chapter_score_design import INSTRUMENTS,SCALES

# Explicit drum grooves, in fractions of each bar. GM drum numbers.
GROOVES = {
 'swing':[(35,0),(37,.25),(35,.5),(37,.75),(51,.0),(51,.333),(51,.5),(51,.833)],
 'chase':[(36,0),(76,.1667),(38,.3333),(77,.5),(36,.6667),(38,.8333)],
 'shuffle':[(36,0),(38,.25),(36,.5),(38,.75),(42,.1667),(42,.4167),(42,.6667),(42,.9167)],
 'water':[(64,0),(62,.375),(37,.75),(69,.625)],
 'lurking':[(36,0),(41,.3),(36,.6),(43,.8),(37,.9)],
 'cascade':[(54,0),(69,.333),(69,.667)],
 'spooky':[(76,0),(77,.667)], 'skitter':[(37,0),(42,.125),(36,.375),(37,.625),(42,.875)],
 'chamber':[(37,.5)],
 'factory':[(36,0),(56,.1875),(38,.25),(36,.5),(56,.6875),(38,.75),(42,.875)],
 'stomp':[(36,0),(41,.0),(38,.5),(43,.625),(36,.875)],
 'furnace':[(36,0),(38,.333),(36,.5),(38,.667),(49,0)],
 'funk':[(36,0),(42,.125),(38,.25),(36,.4375),(42,.625),(38,.75),(36,.875)],
 'machine':[(36,0),(38,2/7),(36,3/7),(42,4/7),(38,5/7),(36,6/7)],
 'electro':[(36,0),(36,.25),(39,.25),(36,.5),(36,.75),(39,.75),(46,.875)],
 'wasteland':[(41,0),(43,.75)],
 'siege':[(36,0),(38,.25),(41,.375),(36,.5),(38,.75),(43,.875)],
 'anthem':[(36,0),(38,1/3),(38,2/3),(49,0)],
 'court':[(54,0)], 'baroque':[(41,0),(38,.75)],
 'royal':[(36,0),(38,.25),(38,.375),(36,.5),(38,.75),(38,.875)],
 'clockwork':[(76,0),(77,1/3),(76,2/3)],
 'arcane':[(36,0),(56,1/7),(38,3/7),(36,4/7),(56,6/7)],
 'inferno':[(36,0),(41,1/3),(38,.5),(36,2/3),(43,5/6)],
 'forest':[(64,0),(62,2/3)], 'roots':[(41,0),(64,.3),(43,.6),(62,.9)],
 'heartwood':[(36,0),(64,1/6),(38,.5),(62,2/3)],
 'highlands':[(41,0),(43,.75)], 'dragon':[(36,0),(41,1/3),(36,.5),(43,5/6)],
 'legend':[(36,0),(38,.5),(41,.75),(49,0)],
 'darkpulse':[(36,0),(42,.1875),(37,.5),(36,.6875),(42,.875)],
 'demon':[(36,0),(36,1/7),(38,2/7),(36,4/7),(38,5/7),(49,0)],
 'throne':[(36,0),(41,.25),(38,.5),(43,.75),(49,0)],
 'heaven':[], 'tempest':[(41,0),(43,1/3),(36,2/3)],
 'fallen':[(36,0),(38,.5),(49,0),(43,.875)],
 'ritual':[(41,0)], 'oracle':[(36,0),(41,.4),(43,.8)],
 'godfall':[(36,0),(36,.125),(38,.25),(41,.375),(36,.5),(38,.75),(49,0)],
 'fracture':[(37,0),(56,.3),(42,.7),(37,.9)],
 'rift':[(36,0),(42,1/7),(38,3/7),(36,5/7),(42,6/7)],
 'void':[(36,0),(41,.75)], 'origin':[],
 'chaos':[(36,0),(41,.2),(38,.4),(36,.5),(43,.7),(38,.9)],
 'creation':[(36,0),(38,.5),(49,0),(43,.875)],
}
EARLY = {'swing','chase','shuffle','water','cascade','spooky','skitter','chamber','factory','funk'}
PLUCKED = {'swing','chase','shuffle','spooky','skitter','court','clockwork'}
MECHANICAL = {'factory','funk','machine','electro','arcane','rift','fracture'}
DARK = {'stomp','darkpulse','demon','throne','ritual','oracle'}
SUSTAINED = {'wasteland','highlands','legend','heaven','fallen','ritual','void','origin','creation'}
ORCHESTRAL = {'siege','anthem','royal','inferno','heartwood','dragon','legend','demon','throne','tempest','fallen','oracle','godfall','void','chaos','creation'}

def compose(d):
 rng=random.Random(20260929+d['chapter']*47+len(d['feel']))
 lanes=[]; ids={}; events=[]; m=d['meter']; scale=SCALES[d['scale']]; feel=d['feel']
 def lane(name):
  if name not in ids:
   ids[name]=len(lanes)
   if name=='drums': p,g,pan=0,-13,0
   else: p,g,pan=INSTRUMENTS[name]
   lanes.append(dict(name=name,program=p,gain=g,pan=pan,percussion=name=='drums'))
  return ids[name]
 def pitch(degree):
  octv,n=divmod(degree,len(scale)); return d['tonic']+scale[n]+12*octv
 def event(name,at,dur,note,velocity):
  if at>=d['bars']*m: return
  events.append(dict(beat=round(max(0,at),5),duration=round(max(.06,dur),5),lane=lane(name),
    note=max(24,min(100,round(note))),velocity=max(22,min(115,round(velocity+rng.uniform(-4,4))))))
 def note(name,at,dur,degree,vel,octave=0): event(name,at,dur,pitch(degree)+12*octave,vel)
 def chord(name,at,dur,root,vel,wide=False):
  # Narrow thirds for small ensembles; widely spaced fifths/thirds for large scenes.
  degrees=[root,root+4,root+9] if wide else [root,root+2,root+4]
  for j,degree in enumerate(degrees):
   nn=pitch(degree)
   while nn<48: nn+=12
   while nn>79: nn-=12
   event(name,at+j*.012,dur,nn,vel-j*3)
 def bass(at,dur,root,vel):
  inst='acousticbass' if feel in EARLY|{'court','clockwork','forest','chamber'} else 'synthbass' if feel in MECHANICAL else 'cello'
  nn=pitch(root)
  while nn>48: nn-=12
  while nn<33: nn+=12
  event(inst,at,dur,nn,vel)

 for bar in range(d['bars']):
  at=bar*m; section=min(3,int(bar/d['bars']*4)); phrase=bar%8
  root=d['harmony'][(bar//2)%8]
  # Scale and dynamics grow through the story; late scores have long-form breathing space.
  dynamic=[.76,1,.70,1.08][section]
  if feel in {'origin','void','creation','heaven'}: dynamic=[.55,.78,.94,1.12][section]
  vel=(63 if d['chapter']<=3 else 73 if d['chapter']<=9 else 80)*dynamic
  breakdown=section==2 and feel not in {'origin','void','creation','heaven','ritual'}
  # Independent themes, with rests; the response instrument takes the second phrase.
  melody=d['melody']
  steps=d['rhythm']; assert abs(sum(steps)-m)<.001,(d['id'],steps,m)
  lead=d['answer'] if phrase>=4 and section in (1,2) else d['lead']
  if feel in {'origin','heaven','ritual'} and bar%4==3: steps=[]
  pos=0
  for j,duration in enumerate(steps):
   index=(phrase*len(d['rhythm'])+j)%len(melody)
   degree=melody[index]
   if degree is not None:
    if section==2 and feel not in {'origin','creation'}: degree=4-degree
    if j==0 and phrase%2==0: degree=root+(4 if section==3 and d['chapter']>=10 else 0)
    # Singing ranges. Low instruments stay low; small percussion stays bright.
    register=0
    if d['tonic']<54 and lead not in {'trombone','cello','bassoon','organ','distortion','brass'}: register=1
    if lead in {'pizz','celesta','harp','glass'} and d['tonic']<62: register=1
    gate=.55 if feel in PLUCKED|MECHANICAL else .91
    if feel in SUSTAINED: gate=.97
    note(lead,at+pos,duration*gate,degree,vel+6,register)
   pos+=duration

  # Accompaniment is composed by scene, with genuinely different pulse and articulation.
  if feel=='swing':
   for beat in range(4): bass(at+beat,.65,root+[0,2,4,3][beat],vel*.85)
   for beat in (.66,1.66,2.66,3.66): chord('guitar',at+beat,.22,root,vel*.55)
  elif feel in {'chase','spooky'}:
   bass(at,.7,root,vel)
   chord('pizz',at+1,.27,root,vel*.8);chord('pizz',at+2,.3,root+1 if bar%4==3 else root,vel*.7)
  elif feel=='shuffle':
   bass(at,.75,root,vel);bass(at+2,.6,root+4,vel*.8)
   for beat in (.66,1.66,2.66,3.66): chord('guitar',at+beat,.3,root,vel*.7)
  elif feel in {'water','cascade','forest'}:
   bass(at,m*.8,root,vel*.65)
   inst='kalimba' if feel=='water' else 'harp'
   positions=[0,1.5,2.5] if feel=='water' else [0,.5,1,1.5,2,2.5]
   for j,beat in enumerate(positions): note(inst,at+beat,.7,root+[0,4,7,2,6,4][j],vel*.6)
   if feel=='forest' and section in (1,3): chord('slowstrings',at,m*.95,root,vel*.48,True)
  elif feel in {'skitter','lurking'}:
   bass(at,.5,root,vel);bass(at+m*.6,.5,root+1,vel*.8)
   for j,beat in enumerate([0,.5,1.5,m-1,m-.5]): note('pizz',at+beat,.18,root+[0,4,1,2,4][j],vel*.75)
   if feel=='lurking': note('timpani',at,1,root,vel*.5,-1)
  elif feel=='chamber':
   bass(at,3.7,root,vel*.65)
   for j,beat in enumerate([0,1,2.5]): chord('piano',at+beat,.85,root+j%2,vel*.5)
   if section in (1,3): note('violin',at,3.5,root+4,vel*.65)
  elif feel in {'court','clockwork','baroque'}:
   bass(at,.9,root,vel*.75)
   for j,beat in enumerate([i*.5 for i in range(int(m*2))]):
    note('harpsichord',at+beat,.35,root+[0,4,2,6,4,2,0,2][j%8],vel*.62)
   if feel=='court':
    chord('pizz',at+1,.35,root,vel*.7);chord('pizz',at+2,.35,root,vel*.65)
   if feel=='baroque': note('cello',at+1,m-1.2,root+2,vel*.65)
  elif feel in MECHANICAL:
   bass_positions={'factory':[0,1.75,2.5], 'funk':[0,.75,1.5,2.75,3.5], 'machine':[0,.5,1.5,2.5,3],
    'electro':[0,1,2,3], 'arcane':[0,1,2.5], 'rift':[0,.75,2,3], 'fracture':[0,2.5,4]}[feel]
   for j,beat in enumerate(bass_positions): bass(at+beat,.25 if feel!='fracture' else .8,root+[0,0,4,2,0][j],vel*.9)
   inst='epiano' if feel=='funk' else 'marimba' if feel=='factory' else 'glass' if feel=='fracture' else 'square'
   positions=[.5,1.5,2.5,3.5] if m==4 else [.5,1.5,m-.5]
   for j,beat in enumerate(positions): chord(inst,at+beat,.18 if feel!='fracture' else .75,root,vel*.65)
   if feel in {'machine','arcane','rift'}:
    for j in range(int(m*4)): note('saw',at+j*.25,.13,root+[0,4,0,2,1,4,2][j%7],vel*.45,-1 if d['tonic']>50 else 0)
  elif feel in DARK:
   for beat in ([0,m*.5] if feel!='ritual' else [0]): bass(at+beat,m*.36,root,vel)
   if feel in {'darkpulse','demon','stomp'}:
    for beat in [0,.75,m*.5,m-.5]:
     note('distortion' if feel!='stomp' else 'overdrive',at+beat,.4,root,vel*.8)
     note('distortion' if feel!='stomp' else 'overdrive',at+beat,.4,root+4,vel*.7)
   else: chord('organ',at,m*.93,root,vel*.55,True)
  elif feel=='roots':
   bass(at,1.5,root,vel*.9); bass(at+3,1.5,root+4,vel*.7)
   for j,beat in enumerate([0,.75,2,3.5,4.5]): note('harp',at+beat,.55,root+[0,2,4,1,4][j],vel*.55)
   note('bassoon',at+1.5,1.3,root+2,vel*.6)
  elif feel in SUSTAINED:
   bass(at,m*.95,root,vel*.75)
   if feel in {'heaven','origin','void'}:
    if section>=1: chord('slowstrings',at,m*.96,root,vel*.6,True)
    for j,beat in enumerate([0,m*.375,m*.75]): note('harp',at+beat,m*.4,root+[0,4,9][j],vel*.48)
   else:
    chord('strings',at,m*.95,root,vel*.58,True)
    if phrase%2==1: note('cello',at+m*.5,m*.45,root+2,vel*.65)
  else:
   # Distinct compound-meter and martial orchestral pulses.
   bass(at,m*.45,root,vel*.85);bass(at+m*.5,m*.43,root+4,vel*.75)
   inst='violin' if feel=='furnace' else 'strings'
   pattern=[0,4,2,4,0,2] if m==3 else [0,4,0,2,4,2,0,4,1,4]
   step=.5 if feel not in {'chaos','inferno','siege'} else .25
   for j in range(int(m/step)):
    note(inst,at+j*step,step*.65,root+pattern[j%len(pattern)],vel*.64,1 if d['tonic']<50 else 0)
   if section in (1,3): chord('horn',at,m*.85,root,vel*.45,True)

  # Later chapters get register, counterlines and ensemble width, not merely more loudness.
  if feel in ORCHESTRAL and not breakdown:
   chord('slowstrings',at,m*.93,root,vel*.53,True)
   if d['chapter']>=10 and section in (1,3) or feel in {'godfall','creation','throne'}:
    chord('choir',at,m*.98,root,vel*.6,True)
   if d['chapter']>=10 and section==3:
    note('horn',at,m*.75,root+4,vel*.75,1 if d['tonic']<50 else 0)
   if bar%2==0: note('timpani',at,.65,root,vel*.8,-1 if d['tonic']>48 else 0)
   if phrase==7:
    for j in range(4): note('timpani',at+m-1+j*.25,.2,root+4,vel*(.45+j*.12),-1 if d['tonic']>48 else 0)
  if feel in {'origin','heaven','void'} and section>=2:
   chord('choir',at,m*.98,root,vel*.6,True)
  if feel=='creation':
   # Recognition of the first street's rising third, now answered by the whole ensemble.
   if phrase in (0,4):
    for j,degree in enumerate([0,2,4,7]): note('trumpet',at+j*.5,.4,root+degree,vel*.65)
   for j in range(8): note('harp',at+j*.5,.8,root+[0,4,7,9,11,9,7,4][j],vel*.55)

  groove=GROOVES[feel]
  if feel in {'origin','heaven'} and section>=2: groove=[(49,0)] if bar%4==0 else []
  if feel in {'void','wasteland'} and section==0: groove=[]
  if breakdown and bar%2: groove=groove[:1]
  for drum,frac in groove:
   if drum==49 and bar%4!=0: continue
   strength=.5 if drum in (42,46,51,54,69,76,77) else .82
   event('drums',at+frac*m,.12,drum,vel*strength)
  if feel in {'godfall','chaos','creation','dragon','legend'} and section in (1,3):
   for beat in [0,m*.5]: note('taiko',at+beat,.5,0,vel*.8,-1)

 merged={}
 for e in events:
  k=(e['beat'],e['lane'],e['note'])
  if k in merged:
   merged[k]['duration']=max(merged[k]['duration'],e['duration'])
   merged[k]['velocity']=max(merged[k]['velocity'],e['velocity'])
  else: merged[k]=e
 events=list(merged.values())
 events.sort(key=lambda e:(e['beat'],e['lane'],e['note']))
 # End an earlier same-pitch note before rearticulation on its sampler.
 previous={}
 for e in events:
  k=(e['lane'],e['note'])
  if k in previous:
   old=previous[k]
   if old['beat']+old['duration']>=e['beat']: old['duration']=max(.01,e['beat']-old['beat']-.01)
  previous[k]=e
 reverb=8 if d['chapter']<=1 else 19 if feel in {'water','lurking','cascade','spooky'} else 12 if feel in MECHANICAL else 25 if d['chapter']>=10 else 17
 return dict(version=2,id=d['id'],bpm=d['bpm'],beats=d['bars']*m,reverb=reverb,lanes=lanes,events=events)

def vlq(n):
 b=[n&127];n>>=7
 while n: b.insert(0,(n&127)|128);n>>=7
 return bytes(b)

def write_midi(path,score,d):
 def track(messages):
  data=b''; last=0
  for at,msg in sorted(messages,key=lambda x:x[0]): data+=vlq(at-last)+msg;last=at
  data+=b'\x00\xff\x2f\x00'
  return b'MTrk'+struct.pack('>I',len(data))+data
 tempo=round(60000000/score['bpm'])
 denom=8 if d.get('time_signature_override')=='6/8' or d['meter']%1 or d['feel'] in {'dragon','inferno','heartwood'} else 4
 numerator=round(d['meter']*denom/4)
 tracks=[track([(0,b'\xff\x51\x03'+tempo.to_bytes(3,'big')),(0,bytes([255,88,4,numerator,int(math.log2(denom)),24,8]))])]
 melodic=0
 for i,l in enumerate(score['lanes']):
  if l['percussion']: channel=9
  else:
   channel=melodic if melodic<9 else melodic+1;melodic+=1
   if channel>15: raise ValueError('MIDI channel capacity exceeded')
  name=l['name'].encode(); msgs=[(0,b'\xff\x03'+vlq(len(name))+name),(0,bytes([192+channel,l['program']])),(0,bytes([176+channel,10,round(64+l['pan']*.63)]))]
  for e in score['events']:
   if e['lane']==i:
    msgs.extend([(round(e['beat']*480),bytes([144+channel,e['note'],e['velocity']])),(round((e['beat']+e['duration'])*480),bytes([128+channel,e['note'],0]))])
  tracks.append(track(msgs))
 path.write_bytes(b'MThd'+struct.pack('>IHHH',6,1,len(tracks),480)+b''.join(tracks))
