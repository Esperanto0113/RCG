"""Render deterministic review boards directly from the native pixel UI spec.

This is a design renderer, not a game screenshot or a browser screenshot.
"""
from pathlib import Path
import json
from PIL import Image, ImageDraw, ImageFont
from build_hand_pixel import PAL, icons

OUT=Path(__file__).parent
A=OUT/'assets'
FONT=A/'neodgm.ttf'
SANS=OUT.parents[2]/'Assets/_Project/Resources/Fonts/NotoSansCJKkr-Regular.otf'

def font(s=16,sans=False): return ImageFont.truetype(str(SANS if sans else FONT),s)
def text(im,xy,s,size=16,c='ink',sans=False,anchor=None):
    ImageDraw.Draw(im).text(xy,s,font=font(size,sans),fill=PAL.get(c,c),anchor=anchor,stroke_width=0)
def r(im,box,c): ImageDraw.Draw(im).rectangle(box,fill=PAL.get(c,c))
def ico(name,size=32):
    out=Image.new('RGBA',(16,16))
    for x,y,w,h,c in icons[name]: r(out,(x,y,x+w-1,y+h-1),c)
    return out.resize((size,size),Image.Resampling.NEAREST)
def stamp(im,asset,x,y,w=None,h=None):
    a=asset if isinstance(asset,Image.Image) else Image.open(A/(asset+'.png')).convert('RGBA')
    if w is not None:a=a.resize((w,h or w),Image.Resampling.NEAREST)
    im.paste(a,(x,y),a)
def frame(im,x,y,w,h,kind='paper'):
    f,t,b={'paper':('paper','light','shade'),'green':('green','mint','edge'),'orange':('orange','peach','edge'),'dark':('dark','edge','ink')}[kind]
    d=ImageDraw.Draw(im)
    points=[(x+6,y),(x+w-7,y),(x+w-7,y+2),(x+w-3,y+2),(x+w-3,y+6),(x+w-1,y+6),(x+w-1,y+h-7),(x+w-3,y+h-7),(x+w-3,y+h-3),(x+w-7,y+h-3),(x+w-7,y+h-1),(x+6,y+h-1),(x+6,y+h-3),(x+2,y+h-3),(x+2,y+h-7),(x,y+h-7),(x,y+6),(x+2,y+6),(x+2,y+2),(x+6,y+2)]
    d.polygon(points,fill=PAL['ink'])
    r(im,(x+6,y+2,x+w-7,y+h-3),f);r(im,(x+2,y+6,x+w-3,y+h-7),f);r(im,(x+4,y+4,x+w-5,y+h-5),f)
    r(im,(x+6,y+4,x+w-9,y+5),t);r(im,(x+4,y+6,x+5,y+h-9),t)
    r(im,(x+6,y+h-6,x+w-7,y+h-5),b);r(im,(x+w-6,y+6,x+w-5,y+h-7),b)
    r(im,(x+18,y+4,x+21,y+5),f);r(im,(x+4,y+h-18,x+5,y+h-17),f);r(im,(x+w-22,y+h-6,x+w-19,y+h-5),f)
def gauge(im,x,y,w,h,v=64,orange=False):
    r(im,(x,y,x+w-1,y+h-1),'ink')
    fill=round((w-4)*v/100/2)*2
    r(im,(x+2,y+2,x+fill+1,y+h-3),'peach' if orange else 'mint')
    for pos in range(x+10,x+fill,10):r(im,(pos,y+2,pos+1,y+h-3),'orange' if orange else 'green')
    if h>=8:r(im,(x+2,y+h-4,x+fill+1,y+h-3),'orange' if orange else 'green')
def centered(im,x,y,s,size=16,c='ink',sans=False):text(im,(x,y),s,size,c,sans,'mt')

def phone(tab='상태',menu=False):
    im=Image.new('RGB',(360,640),PAL['ink'])
    bg=Image.open(A/'room.png').convert('RGB'); scale=432/bg.height
    bw=round(bg.width*scale); bg=bg.resize((bw,432),Image.Resampling.LANCZOS); x=round((bw-360)*.12)
    im.paste(bg.crop((x,0,x+360,432)),(0,0))
    frame(im,12,12,40,40); stamp(im,'hero',8,4,48)
    r(im,(58,17,214,45),'ink');text(im,(64,19),'초보 청소부',12,'light');text(im,(166,19),'Lv.12',12,'mint');gauge(im,64,36,142,6)
    stamp(im,ico('coin',20),14,58);text(im,(40,58),'12,480',16,'light')
    frame(im,304,12,44,48);stamp(im,ico('menu',20),316,18);centered(im,326,40,'메뉴',12)
    centered(im,180,95,'STAGE 1-3',12,'light');centered(im,181,115,'반지하의 첫 출근',16,'ink');centered(im,180,113,'반지하의 첫 출근',16,'light')
    for i in range(4):
        x=121+i*22;r(im,(x+2,141,x+13,146),'mint' if i<3 else 'shade');r(im,(x,143,x+15,144),'mint' if i<3 else 'shade')
    text(im,(212,139),'7/10',12,'light')
    stamp(im,'hero',28,220,128);stamp(im,'dust',248,262,80)
    text(im,(264,218),'152',32,'ink');text(im,(262,216),'152',32,'light')
    gauge(im,74,236,46,6,80);gauge(im,264,250,46,6,64,True)
    frame(im,12,372,48,48,'green');centered(im,36,379,'AUTO',10,'ink');centered(im,36,393,'ON',16,'ink');r(im,(18,378,21,381),'mint')
    for i,k in enumerate(['sweep','wipe','spray','lock','lock']):
        x=68+i*56;frame(im,x,372,52,48,'paper' if i<3 else 'dark');stamp(im,ico(k,28),x+12,382)
        if i==0:r(im,(x+32,406,x+49,417),'ink');text(im,(x+33,406),'5s',12,'light')
    r(im,(0,432,359,575),'paper');r(im,(0,432,359,437),'ink');r(im,(0,438,359,439),'light');r(im,(326,440,343,441),'shade')
    titles={'상태':('청소부 상태','Lv.12'),'강화':('능력 강화','1회 강화'),'장비':('청소 장비','4 / 25'),'스킬':('청소 스킬','장착 3 / 5')}
    text(im,(12,446),titles[tab][0]);text(im,(348,447),titles[tab][1],12,'dark',True,'rt')
    if tab=='상태':
        for i,(name,value) in enumerate([('청소력','48'),('작업속도','1.20'),('체력','320'),('오염저항','12')]):
            x=12+i*86;frame(im,x,470,78,64);centered(im,x+39,480,name,12,sans=True);centered(im,x+39,497,value,32)
        text(im,(12,544),'다음 레벨',12);gauge(im,82,547,222,8);text(im,(314,541),'64%',16)
    elif tab=='강화':
        for i,(name,value,cost) in enumerate([('청소력','48 → 52','120'),('작업속도','1.20 → 1.24','150'),('체력','320 → 340','100')]):
            x=12+i*114;centered(im,x+53,470,name);centered(im,x+53,490,value,12,'dark',True);frame(im,x,510,108,52,'green');centered(im,x+54,519,cost+' G',16,'ink');centered(im,x+54,540,'강화 +',12,'ink',True)
    elif tab=='장비':
        for i,(k,name) in enumerate([('broom','청소도구'),('soap','세제'),('gloves','장갑'),('apron','작업복')]):
            x=12+i*86;frame(im,x,470,78,70,'green' if i==0 else 'paper');stamp(im,k,x+20,476,38);centered(im,x+39,521,name,12,sans=True);stamp(im,ico('check',16),x+58,474)
            if i==0:r(im,(x+2,472,x+5,475),'light')
        text(im,(12,548),'낡은 빗자루 · 청소력 +5',12,sans=True);r(im,(297,548,347,563),'mint');text(im,(303,549),'장착 중',12)
    elif tab=='스킬':
        for i,(k,name,cd) in enumerate([('sweep','가로 쓸기',5),('wipe','집중 닦기',5),('spray','세제 뿌리기',8)]):
            x=12+i*114;frame(im,x,470,108,74,'green' if i==0 else 'paper');stamp(im,ico(k,28),x+40,476);centered(im,x+54,507,name,16);centered(im,x+54,525,f'{i+1}번 · {cd}초',11,sans=True)
        text(im,(12,552),'가로 쓸기 · 전방 최대 3명 공격',12,sans=True)
    r(im,(0,576,359,639),'shade');r(im,(0,576,359,579),'edge')
    for i,(name,k) in enumerate([('상태','status'),('강화','upgrade'),('장비','equipment'),('스킬','skill')]):
        x=8+i*87
        if name==tab:frame(im,x,584,82,52,'orange');r(im,(x+36,584,x+45,585),'light')
        elif i<3:r(im,(x+84,598,x+85,621),'edge')
        stamp(im,ico(k,24),x+29,589);centered(im,x+41,617,name,16,'light' if name==tab else 'ink')
    if menu:
        r(im,(164,70,351,251),'ink');frame(im,160,66,188,182);text(im,(174,80),'전체 메뉴');stamp(im,ico('close',24),312,78);r(im,(174,106,333,107),'shade')
        for j,(key,title,desc) in enumerate([('dungeon','던전','도전 콘텐츠'),('settings','설정','게임 환경')]):
            y=118+j*60;stamp(im,ico(key),176,y);text(im,(218,y+1),title);text(im,(218,y+24),desc,12,'dark',True);text(im,(323,y+10),'>',16)
            if j==0:r(im,(174,y+49,333,y+50),'shade')
    return im

def board(title,sub,note,n):
    im=Image.new('RGB',(1600,1000),'#f4efdc')
    text(im,(56,44),sub,16,'edge');text(im,(56,79),title,48)
    for i,line in enumerate(note.split('\n')):text(im,(1544,62+i*29),line,16,'edge',True,'rt')
    r(im,(56,178,1543,179),'#c5c5a6')
    text(im,(56,952),'RCG · 도트 작업실 수정 시안 · 기존 게임 아트 사용 · 수치는 예시 · Unity 적용 전',12,'edge',True)
    text(im,(1544,952),f'2026.09.18 / REV.02 / {n:02}',12,'edge',True,'rt')
    return im

im=board('손으로 찍은 도트 작업실.','03 / PIXEL WORKSHOP / REV.02','2px 외곽선 · 작은 픽셀 아이콘 · 한글 도트 제목\n선택은 주황색, 조작은 녹색. 배경은 위까지 넓게.',1)
captions=['도트 숫자와 마디가 있는 경험치 게이지','넉넉한 터치 영역의 세 가지 강화 버튼','기존 장비 아트와 선택 모서리 표시','직접 그린 빗자루·걸레·분무기 아이콘']
for i,t in enumerate(['상태','강화','장비','스킬']):
    x=56+i*376;text(im,(x,202),f'0{i+1} · {t}',14,sans=True);text(im,(x+360,204),'360 × 640',12,'edge',True,'rt')
    p=phone(t);r(im,(x-2,233,x+361,876),'ink');im.paste(p,(x,235));text(im,(x,892),captions[i],14,'edge',True)
    p.save(OUT/f'hand-pixel-{["status","upgrade","equipment","skills"][i]}.png')
im.save(OUT/'hand-pixel-tabs.png')
im2=board('테두리부터, 같은 도트 규칙.','03 / PIXEL WORKSHOP / DETAILS','동일한 화면 비율과 기존 게임 기능 유지\n상단 메뉴에는 던전·설정, 스킬은 하단 탭에만',2)
text(im2,(56,217),'작은 어긋남이 있는',32);text(im2,(56,258),'오래 쓴 작업 도구의 느낌.',32)
for j,s in enumerate(['모서리는 두 칸씩 꺾고, 밝은 윗선과 어두운 아랫선을 찍었습니다.','일부 선은 한 칸씩 비워 기계적으로 반듯한 느낌을 줄였습니다.']):text(im2,(56,318+j*30),s,16,'edge',True)
for i,c in enumerate(['ink','edge','shade','paper','light','green','mint','orange','peach']):r(im2,(56+i*60,392,107+i*60,443),'ink');r(im2,(58+i*60,394,105+i*60,441),c)
r(im2,(56,470,683,555),'paper')
for i,k in enumerate(['status','upgrade','equipment','skill','dungeon','settings']):stamp(im2,ico(k,48),72+i*60,487)
frame(im2,438,482,106,62);centered(im2,491,504,'기본',16);frame(im2,556,482,106,62,'green');centered(im2,609,504,'선택',16)
text(im2,(56,568),'직접 그린 픽셀 아이콘 · 문양 확대',12,'edge',True)
for j,(title,lines) in enumerate([('상단 67.5%',['배경은 상단·좌우 끝까지 이어집니다.','작은 HUD만 겹쳐서 표시합니다.']),('최소 44px',['메뉴·스킬 슬롯·강화 버튼·하단 탭에','누르는 영역을 확보했습니다.']),('한글 가독성',['제목·탭·주요 숫자는 도트 글꼴.','작은 장비 설명과 보조 정보는 읽기 쉬운 글꼴.'])]):
    y=607+j*96;r(im2,(56,y,683,y+1),'#c5c5a6');text(im2,(56,y+21),title,20)
    for k,s in enumerate(lines):text(im2,(224,y+17+k*28),s,15,'edge',True)
for x,menu,title in [(752,False,'기본 화면'),(1184,True,'콘텐츠 메뉴')]:
    text(im2,(x,204),title,14,sans=True);p=phone('상태',menu);r(im2,(x-2,233,x+361,876),'ink');im2.paste(p,(x,235))
    if menu:p.save(OUT/'hand-pixel-menu.png')
im2.save(OUT/'hand-pixel-detail.png')
# A larger lower-UI detail makes pixel craft inspectable without shrinking phones.
detail=Image.new('RGB',(1440,480),'#f4efdc')
for i,t in enumerate(['상태','강화','장비','스킬']):
    p=phone(t).crop((0,368,360,640));detail.paste(p,(360*i,88));text(detail,(360*i+12,34),t,32)
text(detail,(12,397),'일반 문자 기호 대신 직접 그린 픽셀 아이콘 / 단계형 모서리 / 마디 게이지',20)
detail.save(OUT/'hand-pixel-controls.png')
checks={'kind':'deterministic native design render; not browser or Unity validation','phone_size':[360,640],'playfield_ratio':432/640,'tabs':['상태','강화','장비','스킬'],'menu':['던전','설정'],'button_bounds':{'menu':[304,12,44,48],'combat_slot':[68,372,52,48],'upgrade':[12,510,108,52],'bottom_tab':[8,584,82,52],'equipment':[12,470,78,70],'skill_card':[12,470,108,74]},'ui_palette':list(PAL.values()),'unity_applied':False,'font_source':'https://github.com/neodgm/neodgm/releases/tag/v1.601'}
(OUT/'hand-pixel-checks.json').write_text(json.dumps(checks,ensure_ascii=False,indent=2))
print(OUT/'hand-pixel-tabs.png');print(OUT/'hand-pixel-detail.png')
