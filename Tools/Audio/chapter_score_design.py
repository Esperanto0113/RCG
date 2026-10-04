"""45 separate musical briefs, themes and orchestrations, based on the actual map art.
GM programs are zero based. Degrees are scale-relative; x is an intentional rest.
No role derives its melody or BPM from another role.
"""
SCALES = {
 'major':[0,2,4,5,7,9,11], 'minor':[0,2,3,5,7,8,10],
 'dorian':[0,2,3,5,7,9,10], 'harmonic':[0,2,3,5,7,8,11],
 'phrygian':[0,1,3,5,7,8,10], 'lydian':[0,2,4,6,7,9,11],
 'whole':[0,2,4,6,8,10], 'pentatonic':[0,2,4,7,9],
}
# name: program, mix level dB, default pan. These are sampled instruments, not sine-wave approximations.
INSTRUMENTS = {
 'piano':(0,-8,0), 'epiano':(4,-9,0), 'harpsichord':(6,-10,-12),
 'celesta':(8,-10,15), 'glock':(9,-15,22), 'vibes':(11,-9,-8),
 'marimba':(12,-7,0), 'xylophone':(13,-12,10), 'tubular':(14,-17,0),
 'organ':(19,-16,0), 'guitar':(24,-8,-20), 'overdrive':(29,-16,-22),
 'distortion':(30,-18,-25), 'acousticbass':(32,-6,-6), 'fingerbass':(33,-8,0),
 'synthbass':(38,-14,0), 'violin':(40,-13,-18), 'cello':(42,-11,-12),
 'pizz':(45,-7,-18), 'harp':(46,-10,24), 'timpani':(47,-10,0),
 'strings':(48,-17,-22), 'slowstrings':(49,-15,20), 'choir':(52,-21,15),
 'voice':(54,-19,25), 'trumpet':(56,-14,-8), 'trombone':(57,-17,10),
 'horn':(60,-14,12), 'brass':(61,-20,0), 'soprano':(64,-13,10),
 'oboe':(68,-12,5), 'englishhorn':(69,-12,0), 'bassoon':(70,-10,-15),
 'clarinet':(71,-10,0), 'piccolo':(72,-17,25), 'flute':(73,-9,10),
 'panflute':(75,-9,-5), 'ocarina':(79,-9,0), 'square':(80,-20,0),
 'saw':(81,-22,-10), 'warm':(89,-19,20), 'glass':(98,-16,25),
 'atmosphere':(99,-18,0), 'echoes':(102,-19,-15), 'sitar':(104,-11,-15),
 'kalimba':(108,-7,0), 'taiko':(116,-13,0), 'woodblock':(115,-16,0),
}
CHAPTERS = {
 1:('골목 청소','노을 분홍·살구색, 작은 동네에서 시작하는 유쾌한 청소','#d6a079'),
 2:('배수로 청소','청록 수면·벽등, 물방울과 배수관의 울림','#468f96'),
 3:('폐건물 청소','회갈색 벽지·희미한 창빛, 살짝 으스스한 탐험','#9c9686'),
 4:('공업지대 청소','구리·주황빛 폐유 공장, 톱니와 압축기의 무게','#c58243'),
 5:('도시 대청소','회색 철골·녹색 설비, 자동화된 청소 라인','#86a39a'),
 6:('오염 재난','보랏빛 번개·매립지, 일상의 청소가 국가 재난으로 확대','#ac80c3'),
 7:('이세계 왕국','진홍 회랑·금빛 기사 시험장, 이세계 왕실의 품격','#b56b76'),
 8:('마도 제국','보라 마력·황동 설비·주황 소각로, 마법과 기계의 충돌','#b28bd2'),
 9:('세계수 구조','옥색 수액·거대한 뿌리, 생명과 부패가 공존하는 숲','#75b88b'),
 10:('용의 성역','잿빛 용골·붉은 용암·금빛 문, 고대 용의 거대한 존재감','#d08c69'),
 11:('마계 추적','검은 첨탑·독성 녹광, 마왕의 왕좌까지 이어지는 추적','#8cad6e'),
 12:('천계 추적','백금색 성역·구름·검은 날개, 찬란함 속 타락의 비애','#e3d9b0'),
 13:('오염의 근원','녹청 신전·부패한 신좌, 오염의 신과 대면하는 의식','#78a296'),
 14:('버려진 세계','청보라 균열·부유하는 잔해, 무너진 시간과 공간','#899bdf'),
 15:('최초의 청소','상아·별빛·공백, 최초의 오염에서 창세의 정화로','#d6cbb6'),
}
# chapter|role|title|BPM|beats/bar|feel|tonic|scale|lead|answer|harmony|melody|rhythm|scene
DATA = '''
1|normal|노을 골목의 빗자루|104|4|swing|60|major|clarinet|pizz|0,3,0,4,5,1,4,0|0 2 4 x 5 4 2 1 0 x -1 0 2 4 1 0|1,.5,.5,1,1|따뜻한 골목의 가벼운 스윙, 목관과 튀는 현악
1|boss|봉투팡의 뒷골목 소동|126|3|chase|55|dorian|bassoon|xylophone|0,0,3,4,1,4,0,4|0 0 4 3 x 1 -1 0 2 x 5 3 2 1 4 0|.5,.5,.5,.5,1|어두운 쓰레기 둥지에서 벌어지는 코믹한 3박 추격전
1|promotion|햇살 아래 첫 실기|112|4|shuffle|65|major|marimba|flute|0,4,5,3,1,4,3,0|0 2 3 4 x 7 6 4 5 3 2 x 1 2 4 7|.75,.25,1,1,1|밝은 시험장과 첫 자격증의 설렘, 가벼운 셔플
2|normal|청록 수면의 물방울|82|4|water|62|dorian|vibes|kalimba|0,3,1,0,5,3,1,4|4 x 2 0 x 1 3 x 6 4 x 3 2 1 x 0|1.5,.5,1,1|젖은 벽과 물결, 여백이 많은 비브라폰과 손타악기
2|boss|막힘턱의 잠복|106|5|lurking|50|minor|bassoon|cello|0,1,0,5,3,0,1,4|0 x 1 0 -2 x 4 3 1 x 2 -1 0 3 1 0|1.5,.5,1,1,1|깊은 배수관의 포식자, 낮은 목관과 비대칭 5박
2|promotion|중앙 수문의 푸른 빛|96|3|cascade|67|pentatonic|harp|oboe|0,3,1,4,0,2,4,0|0 1 3 4 6 x 5 3 2 1 0 3 4 3 1 0|.5,.5,1,1|정화 기둥과 흐르는 물, 하프 물결 위의 3박 선율
3|normal|낡은 벽지의 작은 유령|92|3|spooky|57|harmonic|celesta|bassoon|0,5,0,4,3,1,4,0|0 x 4 3 1 x -1 0 2 x 5 4 3 1 x 0|1,.5,.5,1|회갈색 폐건물의 장난스러운 유령 왈츠
3|boss|벽곰팡의 삐걱이는 방|118|4|skitter|53|phrygian|pizz|clarinet|0,1,0,3,5,1,4,0|0 1 0 x 4 1 3 x -1 0 1 4 3 x 1 0|.5,.5,.25,.75,1,1|찢어진 벽지와 확산되는 곰팡이, 잘게 끊기는 현악
3|promotion|격리실의 새벽 창문|88|4|chamber|60|minor|oboe|piano|0,3,5,4,1,3,4,0|0 2 4 5 x 3 2 1 4 6 5 3 2 x 1 0|1.5,.5,2|푸른 창빛의 방역 시험장, 차분한 목관과 결연한 실내악
4|normal|구리 파이프의 작업 리듬|110|4|factory|52|dorian|marimba|guitar|0,3,0,4,1,3,5,4|0 x 2 3 4 x 2 0 1 3 x 4 5 3 1 0|.75,.25,.5,1.5,1|주황빛 공장, 드라이한 금속 타격과 작업 리듬
4|boss|오일프레스 압축 주기|94|4|stomp|40|phrygian|trombone|overdrive|0,1,0,0,3,1,5,0|0 0 x 1 0 -1 x 3 4 1 0 x -2 0 1 0|1.5,.5,1,1|속도를 낮춘 무거운 압축기, 금관과 저음 기타의 강타
4|promotion|고온 세척의 황금 불꽃|124|3|furnace|57|harmonic|violin|trumpet|0,3,6,2,5,1,4,0|4 5 6 7 4 x 3 2 1 4 6 5 3 2 1 0|.5,.5,.5,.5,1|황금빛 세척 장치, 회전하는 현악과 뜨거운 금관
5|normal|컨베이어 싱코페이션|116|4|funk|54|dorian|epiano|square|0,3,0,1,5,3,4,0|0 2 x 4 3 x 2 6 5 4 x 2 1 x 0 4|.5,.75,.25,1,.5,1|녹색 처리 라인, 전자피아노와 펑크 베이스
5|boss|크러셔의 톱니 계산|138|3.5|machine|42|minor|saw|marimba|0,0,5,1,0,3,1,4|0 0 4 1 x 0 3 2 1 4 0 x 5 3 1 0|.5,.5,.5,1,1|거대 분쇄기의 7/8박, 비대칭 기계 시퀀스
5|promotion|싹쓸이 MK.I 부팅|120|4|electro|62|lydian|square|trumpet|0,4,1,5,3,0,2,4|0 3 4 7 x 6 5 4 2 4 6 7 5 3 1 0|1,.5,.5,2|청백색 자동화 시험장, 로봇 팡파르와 전자 드럼
6|normal|봉쇄선 너머 보랏빛 하늘|80|4|wasteland|48|minor|englishhorn|cello|0,5,3,0,1,5,4,0|0 x 2 1 -1 x 0 4 3 x 1 2 0 x -2 0|2,1,1|넓은 매립지와 먼 번개, 처음으로 커지는 비극적 스케일
6|boss|제로더스트의 균열 경보|132|4|siege|49|phrygian|strings|horn|0,1,0,3,5,1,4,0|0 1 4 1 0 x 3 4 5 3 1 0 -1 1 4 0|.5,.5,.5,.5,1,1|보랏빛 균열, 경보 같은 현악과 재난의 북
6|promotion|매립왕 앞의 정화선|102|3|anthem|50|minor|horn|choir|0,5,3,6,1,4,5,0|0 4 7 6 5 x 4 2 3 5 4 1 2 4 3 0|1.5,.5,1|거신을 마주한 국가 정화 의식, 처음 등장하는 큰 합창
7|normal|붉은 회랑의 먼지 춤|98|3|court|62|harmonic|harpsichord|oboe|0,3,6,2,5,1,4,0|0 2 4 3 2 1 0 x 4 6 5 3 1 2 4 0|1,.5,.5,1|진홍 카펫과 촛대, 궁정 미뉴에트
7|boss|집사 더스트웰의 검은 예법|108|4|baroque|57|harmonic|organ|violin|0,4,5,1,3,6,4,0|0 4 2 5 3 6 4 1 -1 2 0 3 1 4 2 0|.5,.5,1,.5,.5,1|오염된 왕실 집사의 위압, 오르간과 대위적인 현악
7|promotion|기사 회랑의 금빛 서약|112|4|royal|65|major|trumpet|horn|0,4,5,3,1,0,4,0|0 0 4 7 6 5 4 x 5 3 1 2 4 6 7 4|1,.5,.5,1,1|하얀 빛이 쏟아지는 기사 시험장, 금관 행진곡
8|normal|황동 속 보라 마력|114|3|clockwork|53|harmonic|celesta|harpsichord|0,5,1,4,3,6,2,4|0 3 4 1 5 2 6 x 4 3 1 0 2 5 4 0|.5,.5,.5,.5,1|마력 배관과 황동 톱니, 정교한 태엽 왈츠
8|boss|슬러지온의 폐마력 맥박|126|3.5|arcane|41|whole|saw|trombone|0,2,4,1,3,5,2,0|0 2 1 4 3 0 5 x 2 4 1 3 0 5 2 0|1,.5,1,1|보라 폐수 거인, 온음계와 7/8박의 불안정한 맥박
8|promotion|잿불황제의 대소각로|144|3|inferno|50|harmonic|strings|brass|0,5,3,6,1,4,5,0|0 2 4 7 6 4 5 3 2 6 5 4 3 1 4 0|.5,.5,.5,.5,1|용광로의 주황 불꽃, 질주하는 현악과 폭발하는 금관
9|normal|옥빛 수액의 숨결|76|3|forest|67|pentatonic|panflute|harp|0,3,1,0,4,2,3,0|0 x 1 3 4 x 3 1 2 x 4 6 5 3 1 0|1.5,.5,1|초록빛 뿌리와 작은 빛, 숨 쉬는 듯한 숲의 선율
9|boss|멜라의 검은 수액|92|5|roots|47|minor|cello|englishhorn|0,5,1,4,3,0,5,4|0 -1 0 3 2 x 1 4 5 3 x 2 1 0 -2 0|2,1,.5,1.5|수액 여왕의 슬픔과 뿌리의 움직임, 첼로 중심 5박
9|promotion|니드웜과 뿌리의 심장|108|3|heartwood|62|dorian|flute|horn|0,3,1,4,5,3,4,0|0 2 3 6 5 4 x 2 1 3 4 7 6 4 2 0|.5,.5,1,1|세계수를 살리는 결전, 심장 박동과 생명력 있는 목관·현악
10|normal|용골 능선의 바람|86|4|highlands|50|minor|horn|flute|0,5,3,6,0,3,1,4|0 x 4 7 6 4 x 2 3 5 4 1 0 x -1 0|2,1,1|잿빛 뼈 산맥을 가로지르는 넓은 호른 선율
10|boss|애쉬혼의 유황 포효|118|3|dragon|43|phrygian|trombone|strings|0,1,5,0,3,1,4,0|0 4 1 0 x -1 3 4 6 3 1 x 0 1 4 0|1,.5,.5,1|유황 둥지와 거대한 뿔, 낮은 금관과 6/8 북
10|promotion|천년 비늘의 황금 문|98|4|legend|62|harmonic|horn|choir|0,3,5,4,6,3,1,4|0 4 7 9 7 6 4 5 3 4 6 7 5 2 4 0|1.5,.5,2|용왕의 권위를 받는 장엄한 결전, 긴 금관 주제와 합창
11|normal|검은 첨탑의 추적자|108|4|darkpulse|49|phrygian|distortion|bassoon|0,1,0,5,3,1,4,0|0 x 1 0 4 3 x 1 -1 0 x 3 4 1 0 x|.75,.25,1,.5,1.5|독성 녹광 속 잠입, 묵직한 기타와 절제된 추적 리듬
11|boss|스텐치의 독기 행진|136|3.5|demon|42|phrygian|brass|distortion|0,1,3,0,5,1,4,0|0 1 0 4 1 3 0 x -1 3 1 5 4 1 0 0|.5,.5,.5,1,1|악취대공의 군세, 불균형한 7/8 금관과 거친 기타
11|promotion|오물바알의 폐기물 왕좌|116|4|throne|48|harmonic|organ|choir|0,5,1,4,3,6,4,0|0 4 1 5 3 6 2 4 7 6 4 3 1 2 -1 0|1,1,.5,.5,1|마왕성 왕좌, 거대한 파이프오르간과 어두운 합창
12|normal|백금 구름 위의 순례|72|4|heaven|63|lydian|harp|flute|0,4,1,5,3,0,2,4|0 4 x 6 5 3 x 2 4 7 6 x 5 2 3 0|2,1,1|찬란한 천상도시, 박동을 비운 하프와 넓은 합창 공간
12|boss|니무스의 먹구름 비가|90|3|tempest|58|minor|violin|oboe|0,5,3,4,1,5,4,0|4 3 1 0 -1 x 2 4 5 3 2 1 0 x 4 3|1.5,.5,1|흰 성역 위 검은 구름, 슬픈 3박 현악과 폭풍 북
12|promotion|아스테리온의 부서진 광륜|104|4|fallen|62|harmonic|choir|horn|0,3,5,4,1,6,4,0|0 4 6 7 5 3 2 x 4 7 6 5 3 1 -1 0|1,1,2|타락한 대천사의 비극, 성가와 전투 금관의 대조
13|normal|녹청 신전의 금지된 기도|64|4|ritual|48|phrygian|organ|englishhorn|0,1,0,5,3,1,4,0|0 x -1 0 1 x 4 3 1 x 0 -2 0 x 1 0|2,2|부패한 신전, 매우 느린 의식과 신성함의 균열
13|boss|모르투스의 다섯 신탁|96|5|oracle|49|harmonic|trombone|choir|0,1,5,4,0,3,1,4|0 1 4 3 -1 x 0 5 4 2 1 0 3 1 -1 0|2,1,1,1|오염의 신탁자, 5박의 심판과 저음 합창
13|promotion|세프티온 신좌 붕괴|124|4|godfall|50|harmonic|brass|organ|0,5,3,6,1,4,5,0|0 4 7 6 4 1 3 5 7 9 6 4 5 3 1 0|.5,.5,1,2|부패신과의 전면전, 현악·금관·합창의 첫 최대 편성
14|normal|떠도는 시간의 파편|94|5|fracture|66|whole|glass|epiano|0,2,4,1,3,5,2,0|0 x 3 1 x 5 2 x 4 1 6 x 3 5 2 0|1,.5,1.5,2|청보라 차원 잔해, 5박 속 흩어진 유리빛 선율
14|boss|리프트모어의 뒤틀린 문|122|3.5|rift|42|whole|saw|strings|0,3,1,4,2,5,1,0|0 3 1 5 2 4 0 x 1 4 2 6 3 5 1 0|1,.5,.5,.5,1|푸른 균열 수문장, 7/8 전자음과 현악의 어긋남
14|promotion|널 이터의 세계 폐기장|88|4|void|54|minor|piano|choir|0,5,1,4,3,6,4,0|0 x 7 6 3 x 4 1 -1 0 4 6 5 3 2 0|2,1,1|별과 잔해를 삼키는 공허, 피아노의 고독에서 거대 합주로
15|normal|아직 이름 없는 별|68|4|origin|60|lydian|piano|voice|0,4,5,3,0,2,4,0|0 x 4 x 7 6 x 4 3 x 2 4 6 x 7 0|2,1,1|상아빛 창세의 공백, 성긴 피아노에서 별빛 현악으로
15|boss|오메가더스트의 혼돈 궤도|128|5|chaos|48|harmonic|strings|brass|0,1,5,3,6,1,4,0|0 1 4 7 6 3 1 x 5 2 6 4 1 -1 3 0|.5,.5,1,1,2|원초적 혼돈, 5박 타악과 충돌하는 대편성의 압력
15|promotion|최초의 티끌, 창세의 빛|100|4|creation|60|major|horn|choir|0,5,3,4,1,3,4,0|0 2 4 7 9 7 6 4 5 3 2 4 7 6 4 0|1,1,2|최초의 오염과 마지막 정화, 가장 넓고 밝은 교향적 피날레
'''

def designs():
 result=[]
 for line in DATA.strip().splitlines():
  c,role,title,bpm,meter,feel,tonic,scale,lead,answer,harmony,melody,rhythm,scene=line.split('|')
  c=int(c); meter=float(meter)
  bars=32 if meter>=3.5 else 40
  result.append(dict(chapter=c,role=role,id=f'ch{c:02}-{role}',title=title,bpm=int(bpm),meter=meter,bars=bars,
    feel=feel,tonic=int(tonic),scale=scale,lead=lead,answer=answer,harmony=list(map(int,harmony.split(','))),
    melody=[None if n=='x' else int(n) for n in melody.split()],rhythm=list(map(float,rhythm.split(','))),
    scene=scene,chapter_title=CHAPTERS[c][0],palette=CHAPTERS[c][1],color=CHAPTERS[c][2]))
 return result
