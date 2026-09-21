"""Authored 2px-grid UI study. Does not modify Unity assets or scripts."""
from pathlib import Path
import json
import zipfile

OUT = Path(__file__).parent
ASSETS = OUT / 'assets'
PAL = dict(ink='#18251e', edge='#5b6853', shade='#979b78', paper='#e5dcb5', light='#fff1c5', green='#76925b', mint='#b8cf8b', orange='#a25230', peach='#eaa363', dark='#485745')

def svg_file(name, w, h, body):
    s=f'<svg xmlns="http://www.w3.org/2000/svg" width="{w*2}" height="{h*2}" viewBox="0 0 {w} {h}" shape-rendering="crispEdges">{body}</svg>'
    (ASSETS / (name+'.svg')).write_text(s)
    return s

def rect(x,y,w,h,c):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{PAL.get(c,c)}"/>'

# Each icon is authored as integer-cell geometry, never a Unicode pictogram.
icons = {
 'status': [(5,1,6,1,'ink'),(4,2,8,6,'ink'),(5,2,6,4,'paper'),(5,6,6,2,'shade'),(3,8,10,1,'ink'),(2,9,12,5,'ink'),(3,9,10,4,'green'),(6,9,4,2,'mint'),(3,13,10,1,'edge'),(5,3,2,1,'light')],
 'upgrade': [(7,0,2,2,'ink'),(5,2,6,2,'ink'),(3,4,10,2,'ink'),(1,6,14,2,'ink'),(6,8,4,7,'ink'),(7,3,2,3,'peach'),(5,5,6,1,'peach'),(3,6,10,1,'orange'),(7,7,2,6,'orange'),(7,7,1,4,'peach')],
 'equipment': [(5,1,6,1,'ink'),(4,2,8,3,'ink'),(6,2,4,2,'paper'),(1,5,14,9,'ink'),(2,6,12,7,'green'),(2,6,12,1,'mint'),(2,9,12,1,'ink'),(7,8,2,4,'paper'),(7,8,2,1,'light'),(2,12,4,1,'edge'),(11,12,3,1,'edge')],
 'skill': [(7,0,2,3,'ink'),(6,3,4,2,'ink'),(3,5,10,2,'ink'),(1,7,14,2,'ink'),(4,9,8,1,'ink'),(6,10,4,2,'ink'),(7,12,2,4,'ink'),(7,4,2,3,'light'),(5,7,6,2,'peach'),(7,9,2,3,'orange'),(1,1,2,2,'mint'),(13,12,2,2,'mint')],
 'menu': [(2,2,12,3,'ink'),(2,7,12,3,'ink'),(2,12,12,3,'ink'),(2,2,12,1,'shade'),(2,7,10,1,'shade'),(2,12,11,1,'shade')],
 'sweep': [(12,0,2,2,'ink'),(10,2,3,2,'ink'),(8,4,3,2,'ink'),(6,6,3,2,'ink'),(5,8,7,2,'ink'),(3,10,9,3,'ink'),(1,13,10,2,'ink'),(11,2,1,2,'paper'),(9,4,1,2,'paper'),(7,6,1,2,'paper'),(5,9,5,2,'peach'),(3,11,7,2,'orange'),(2,13,7,1,'peach'),(5,11,1,3,'paper'),(8,10,1,3,'paper'),(12,12,3,1,'mint'),(12,15,2,1,'green')],
 'wipe': [(4,5,9,1,'ink'),(2,6,12,1,'ink'),(1,7,14,6,'ink'),(3,13,10,1,'ink'),(3,7,10,3,'mint'),(2,10,12,2,'green'),(4,6,8,1,'light'),(3,11,6,1,'shade'),(11,0,2,5,'paper'),(9,2,6,1,'paper'),(13,14,2,2,'paper')],
 'spray': [(2,3,7,2,'ink'),(2,2,5,1,'ink'),(4,5,3,2,'ink'),(2,7,7,1,'ink'),(1,8,9,7,'ink'),(2,8,7,6,'green'),(3,9,5,3,'paper'),(3,3,4,1,'peach'),(5,5,1,2,'shade'),(2,13,7,1,'edge'),(11,3,2,1,'mint'),(13,1,2,1,'mint'),(14,5,2,1,'mint'),(12,7,2,1,'mint')],
 'dungeon': [(4,1,8,1,'ink'),(3,2,10,2,'ink'),(2,4,12,11,'ink'),(4,3,8,2,'shade'),(3,5,3,8,'edge'),(10,5,3,8,'edge'),(6,5,4,1,'paper'),(5,6,1,7,'paper'),(10,6,1,7,'paper'),(4,13,8,1,'shade'),(3,15,10,1,'paper'),(11,7,2,1,'shade')],
 'settings': [(6,0,4,2,'ink'),(2,2,12,2,'ink'),(2,4,12,8,'ink'),(0,6,16,4,'ink'),(2,12,12,2,'ink'),(6,14,4,2,'ink'),(6,2,4,2,'shade'),(4,4,8,8,'shade'),(2,6,12,4,'shade'),(6,12,4,2,'edge'),(6,5,4,1,'ink'),(5,6,6,4,'ink'),(6,10,4,1,'ink'),(6,6,4,4,'paper')],
 'coin': [(5,0,6,1,'ink'),(3,1,10,2,'ink'),(2,3,12,10,'ink'),(3,13,10,2,'ink'),(5,15,6,1,'ink'),(5,1,6,1,'peach'),(3,3,10,10,'orange'),(4,2,8,1,'peach'),(3,3,2,8,'light'),(5,3,6,2,'peach'),(7,5,2,6,'light'),(5,13,6,1,'shade')],
 'lock': [(5,2,6,1,'shade'),(4,3,8,5,'shade'),(6,4,4,4,'dark'),(3,8,10,6,'shade'),(4,9,8,4,'edge'),(7,9,2,3,'paper')],
 'check': [(2,7,2,3,'ink'),(4,9,2,3,'ink'),(6,7,2,3,'ink'),(8,5,2,3,'ink'),(10,3,2,3,'ink'),(4,8,2,2,'mint'),(6,6,2,2,'mint'),(8,4,2,2,'mint')],
 'close': [(3,3,2,2,'ink'),(5,5,2,2,'ink'),(7,7,2,2,'ink'),(9,9,2,2,'ink'),(11,11,2,2,'ink'),(11,3,2,2,'ink'),(9,5,2,2,'ink'),(5,9,2,2,'ink'),(3,11,2,2,'ink')]
}
for n,rs in icons.items(): svg_file('px-'+n,16,16,''.join(rect(*r) for r in rs))

def frame(name, fill, top, bottom):
    # Symmetric stepped silhouette, asymmetric edge wear inside the outline.
    body = f'<path fill="{PAL["ink"]}" d="M3 0H21V1H23V3H24V21H23V23H21V24H3V23H1V21H0V3H1V1H3Z"/>'
    body += f'<path fill="{PAL[fill]}" d="M3 1H21V2H22V3H23V21H22V22H21V23H3V22H2V21H1V3H2V2H3Z"/>'
    body += rect(3,2,17,1,top)+rect(2,3,1,17,top)+rect(3,21,18,1,bottom)+rect(21,3,1,18,bottom)
    body += rect(3,3,1,1,top)+rect(20,20,1,1,bottom)+rect(9,2,2,1,fill)+rect(2,15,1,1,fill)+rect(15,21,2,1,fill)
    svg_file('px-frame-'+name,24,24,body)
frame('paper','paper','light','shade')
frame('green','green','mint','edge')
frame('orange','orange','peach','edge')
frame('dark','dark','edge','ink')

def icon(n, cls=''):
    return f'<img class="ico {cls}" src="assets/px-{n}.svg" alt="">'

def image(n, cls='', alt=''):
    return f'<img class="{cls}" src="assets/{n}.png" alt="{alt}">'

def pxnum(v):
    return f'<span class="pxnum">{v}</span>'

def gauge(value=64, cls=''):
    return f'<div class="gauge {cls}" aria-label="{value}%"><i style="width:{value}%"></i></div>'

tabs=[('상태','status'),('강화','upgrade'),('장비','equipment'),('스킬','skill')]
def nav(active):
    return '<nav class="bottom-nav">'+''.join(f'<button class="tab {"active" if active==label else ""}" data-tab="{label}" aria-pressed="{str(active==label).lower()}">{icon(key)}<span>{label}</span></button>' for label,key in tabs)+'</nav>'

def world(menu=False):
    drawer = f'''<aside class="drawer frame"><div class="drawer-title">전체 메뉴<button aria-label="메뉴 닫기">{icon('close')}</button></div><button class="content-item">{icon('dungeon')}<div>던전<small>도전 콘텐츠</small></div><b>›</b></button><button class="content-item">{icon('settings')}<div>설정<small>게임 환경</small></div><b>›</b></button></aside>''' if menu else ''
    return f'''<div class="playfield">
      {image('room','world-bg','기존 반지하 스테이지 배경')}
      <div class="profile"><div class="avatar frame">{image('hero',alt='기존 청소부')}</div><div class="identity"><span>초보 청소부 <em>Lv.12</em></span>{gauge()}</div></div>
      <div class="gold">{icon('coin')}{pxnum('12,480')}</div>
      <button class="menu-toggle frame" aria-label="전체 메뉴">{icon('menu')}<span>메뉴</span></button>
      <div class="stage"><small>STAGE 1-3</small><strong>반지하의 첫 출근</strong><div class="waves"><i></i><i></i><i></i><i class="empty"></i><span>7 / 10</span></div></div>
      {image('hero','hero','청소부')}{image('dust','dust','먼지 몬스터')}
      <span class="damage">152</span><div class="hp hero-hp">{gauge(80)}</div><div class="hp dust-hp">{gauge(64)}</div>
      <div class="combat"><button class="auto frame green">AUTO<span>ON</span><i></i></button><div class="skill-tray">{''.join(f'<button class="combat-slot frame {"dark" if i>2 else ""}" aria-label="{["가로 쓸기","집중 닦기","세제 뿌리기","잠긴 슬롯","잠긴 슬롯"][i]}">{icon(k)}'+('<small>5s</small>' if i==0 else '')+'</button>' for i,k in enumerate(['sweep','wipe','spray','lock','lock']))}</div></div>
      {drawer}</div>'''

def title(name, extra): return f'<div class="pane-title"><strong>{name}</strong><small>{extra}</small></div>'

def state_panel():
    cards=''.join(f'<div class="stat frame"><small>{n}</small>{pxnum(v)}</div>' for n,v in [('청소력','48'),('작업속도','1.20'),('체력','320'),('오염저항','12')])
    return title('청소부 상태','Lv.12')+f'<div class="stats">{cards}</div><div class="experience"><span>다음 레벨</span>{gauge()}<b>64%</b></div>'

def upgrade_panel():
    cards=''.join(f'<div class="upgrade"><span>{n}</span><small>{v}</small><button class="frame green">{c} G<span>강화 +</span></button></div>' for n,v,c in [('청소력','48 → 52','120'),('작업속도','1.20 → 1.24','150'),('체력','320 → 340','100')])
    return title('능력 강화','1회 강화')+f'<div class="upgrades">{cards}</div>'

def equipment_panel():
    cards=''.join(f'<button class="gear frame {"chosen" if i==0 else ""}">{image(key,alt=n)}<span>{n}</span>{icon("check","equipped")}</button>' for i,(key,n) in enumerate([('broom','청소도구'),('soap','세제'),('gloves','장갑'),('apron','작업복')]))
    return title('청소 장비','4 / 25')+f'<div class="gears">{cards}</div><div class="detail"><span>낡은 빗자루 · 청소력 +5</span><strong>장착 중</strong></div>'

def skill_panel():
    cards=''.join(f'<button class="skill-card frame {"chosen" if i==0 else ""}">{icon(k)}<span>{n}</span><small>{i+1}번 · {cd}초</small></button>' for i,(k,n,cd) in enumerate([('sweep','가로 쓸기',5),('wipe','집중 닦기',5),('spray','세제 뿌리기',8)]))
    return title('청소 스킬','장착 3 / 5')+f'<div class="skill-cards">{cards}</div><div class="detail"><span>가로 쓸기 · 전방 최대 3명 공격</span></div>'

PANELS={'상태':state_panel,'강화':upgrade_panel,'장비':equipment_panel,'스킬':skill_panel}
def phone(tab='상태',menu=False, live=False):
    panels=''.join(f'<section class="panel" data-panel="{t}" {"hidden" if t!=tab else ""}>{f()}</section>' for t,f in PANELS.items()) if live else f'<section class="panel" data-panel="{tab}">{PANELS[tab]()}</section>'
    return f'<div class="phone {"live" if live else ""}">{world(menu)}<div class="panel-wrap">{panels}</div>{nav(tab)}</div>'

CSS='''
@font-face{font-family:Neo;src:url('assets/neodgm.woff2') format('woff2');font-display:block}
*{box-sizing:border-box}body{margin:0;background:#18251e;color:#18251e;font-family:Arial,'Apple SD Gothic Neo',sans-serif}button{font:inherit;color:inherit;cursor:pointer;border:0;padding:0}h1,h2,p{margin:0}button:focus-visible{outline:3px solid #a25230;outline-offset:4px}img{display:block}strong,b{font-weight:normal}[hidden]{display:none!important}
.page{width:1600px;height:1000px;background:#f4efdc;padding:44px 56px;position:relative;margin:0 auto 24px;overflow:hidden}.page>header{height:136px;display:flex;justify-content:space-between;border-bottom:2px solid #c5c5a6}.eyebrow{font-family:Neo;font-size:16px;color:#5b6853;margin-bottom:14px}.page h1{font-family:Neo;font-weight:normal;font-size:48px;letter-spacing:-1px}.intro{font-size:16px;line-height:1.8;padding-top:18px;color:#5b6853}.overview{display:grid;grid-template-columns:repeat(4,360px);gap:16px;padding-top:22px}.screen-label{display:flex;justify-content:space-between;font-size:14px;margin:0 0 14px;font-weight:bold}.screen-label span{font-size:12px;font-weight:normal;color:#6c765e}.caption{font-size:14px;color:#5b6853;line-height:1.6;margin:16px 2px 0}.page footer{position:absolute;left:56px;right:56px;bottom:30px;display:flex;justify-content:space-between;font-size:12px;color:#5b6853}
.phone{position:relative;width:360px;height:640px;display:grid;grid-template-rows:432px 144px 64px;background:#18251e;color:#18251e;font-family:Neo,monospace;font-size:16px;box-shadow:0 0 0 2px #18251e,4px 6px 0 #bdc1a4;isolation:isolate}.phone strong,.phone b{font-weight:normal}.frame{border:6px solid transparent;border-image:url('assets/px-frame-paper.svg') 6 fill / 6px / 0 stretch}.frame.green{border-image-source:url('assets/px-frame-green.svg')}.frame.dark{border-image-source:url('assets/px-frame-dark.svg')}.ico{width:32px;height:32px;image-rendering:pixelated;flex-shrink:0}.playfield{position:relative;overflow:hidden;background:#686957}.world-bg{position:absolute;inset:0;width:100%;height:100%;object-fit:cover;object-position:12% center;z-index:-2}.profile{position:absolute;left:12px;top:12px;display:flex;gap:6px;align-items:center}.avatar{width:40px;height:40px;overflow:hidden}.avatar img{width:48px;height:48px;margin:-10px;image-rendering:pixelated}.identity{background:#18251ee8;padding:6px 8px;color:#fff1c5;clip-path:polygon(0 2px,2px 2px,2px 0,calc(100% - 2px) 0,calc(100% - 2px) 2px,100% 2px,100% 100%,0 100%)}.identity>span{font-size:12px;display:block;margin-bottom:5px;line-height:12px}.identity em{color:#b8cf8b;font-style:normal;margin-left:6px}.gauge{height:8px;background:#18251e;border:2px solid #18251e;position:relative;overflow:hidden}.gauge>i{height:100%;display:block;background:repeating-linear-gradient(90deg,#b8cf8b 0 8px,#76925b 8px 10px);box-shadow:inset 0 -2px #76925b}.identity .gauge{width:142px;height:6px;border:0}.gold{position:absolute;top:58px;left:14px;display:flex;gap:6px;align-items:center;color:#fff1c5;text-shadow:2px 2px #18251e}.gold .ico{width:20px;height:20px}.gold .pxnum{font-size:16px;line-height:20px}.menu-toggle{position:absolute;right:12px;top:12px;width:44px;height:48px;display:flex;align-items:center;flex-direction:column;justify-content:center;gap:0}.menu-toggle .ico{width:20px;height:20px}.menu-toggle span{font-size:12px;line-height:14px}.stage{position:absolute;top:94px;width:100%;color:#fff1c5;display:flex;flex-direction:column;align-items:center;gap:8px;text-shadow:2px 2px #18251e,0 2px #18251e,2px 0 #18251e}.stage small{font-size:12px;line-height:12px;letter-spacing:2px}.stage strong{font-size:16px;line-height:16px}.waves{display:flex;gap:6px;align-items:center;height:12px;margin-top:2px}.waves i{width:16px;height:6px;background:#b8cf8b;border-bottom:2px solid #5b6853;clip-path:polygon(2px 0,14px 0,14px 2px,16px 2px,16px 4px,14px 4px,14px 6px,2px 6px,2px 4px,0 4px,0 2px,2px 2px)}.waves .empty{background:#979b78}.waves span{font-size:12px;margin-left:4px}.hero{position:absolute;width:128px;height:128px;left:28px;bottom:84px;image-rendering:pixelated}.dust{position:absolute;width:80px;height:80px;right:32px;bottom:90px;image-rendering:pixelated}.damage{position:absolute;right:52px;bottom:184px;font-size:32px;line-height:32px;color:#fff1c5;text-shadow:2px 2px #18251e,0 2px #18251e,2px 0 #18251e}.hp{position:absolute;width:46px;bottom:196px;left:74px}.hp .gauge{height:6px;border-width:1px}.dust-hp{left:auto;right:50px;bottom:176px}.dust-hp i{background:#eaa363;box-shadow:inset 0 -2px #a25230}.combat{position:absolute;bottom:12px;left:12px;right:12px;display:flex;gap:8px;height:48px}.auto{width:48px;flex-shrink:0;font-size:10px;line-height:12px;display:flex;flex-direction:column;align-items:center;justify-content:center;color:#fff1c5;position:relative}.auto{color:#18251e}.auto span{font-size:16px}.auto i{width:4px;height:4px;background:#b8cf8b;position:absolute;left:0;top:0}.skill-tray{display:grid;grid-template-columns:repeat(5,1fr);gap:4px;flex:1}.combat-slot{position:relative;display:grid;place-items:center;width:52px;height:48px}.combat-slot .ico{width:28px;height:28px}.combat-slot small{position:absolute;right:-1px;bottom:-2px;font-size:12px;background:#18251e;color:#fff1c5;padding:1px 2px}.combat-slot.dark .ico{opacity:.8}
.panel-wrap{background:#e5dcb5;border-top:6px solid #18251e;position:relative;box-shadow:inset 0 2px #fff1c5;overflow:hidden}.panel-wrap:after{content:'';height:2px;width:18px;background:#979b78;position:absolute;right:16px;top:2px}.panel{padding:8px 12px 6px;height:138px}.pane-title{display:flex;justify-content:space-between;align-items:center;height:20px;margin-bottom:6px}.pane-title strong{font-size:16px}.pane-title small{font-family:Arial,'Apple SD Gothic Neo',sans-serif;font-size:12px;color:#485745}.stats{display:grid;grid-template-columns:repeat(4,78px);gap:8px}.stat{height:64px;display:flex;align-items:center;flex-direction:column;gap:6px}.stat small{font-family:Arial,'Apple SD Gothic Neo',sans-serif;font-size:12px;margin-top:2px;line-height:14px}.pxnum{font-family:Neo;font-size:32px;line-height:32px}.experience{display:flex;gap:8px;align-items:center;margin-top:8px;font-size:12px;height:16px}.experience .gauge{flex:1}.experience b{font-size:16px}.bottom-nav{height:64px;background:#979b78;border-top:4px solid #5b6853;display:grid;grid-template-columns:repeat(4,1fr);padding:4px 8px;gap:4px}.tab{position:relative;height:52px;background:none;display:flex;flex-direction:column;align-items:center;gap:2px;justify-content:center;font-size:16px;border:6px solid transparent}.tab .ico{width:24px;height:24px}.tab.active{border-image:url('assets/px-frame-orange.svg') 6 fill / 6px / 0 stretch;color:#fff1c5}.tab.active:before{content:'';width:10px;height:2px;position:absolute;top:-6px;background:#fff1c5}.tab:not(.active):after{content:'';position:absolute;right:-3px;top:6px;height:24px;width:2px;background:#5b685340}.tab:last-child:after{display:none}.upgrades{display:grid;grid-template-columns:repeat(3,1fr);gap:8px}.upgrade{display:flex;flex-direction:column;align-items:center;gap:4px}.upgrade>span{line-height:18px;font-size:16px}.upgrade>small{font:12px/16px Arial,sans-serif;color:#485745;white-space:nowrap}.upgrade>button{width:100%;height:52px;display:flex;flex-direction:column;align-items:center;justify-content:center;font-size:16px;color:#fff1c5;gap:2px}.upgrade>button{color:#18251e}.upgrade>button>span{font:12px/14px Arial,'Apple SD Gothic Neo',sans-serif}.gears{display:grid;grid-template-columns:repeat(4,78px);gap:8px}.gear{height:70px;display:flex;flex-direction:column;align-items:center;position:relative;gap:2px}.gear>img:not(.ico){width:38px;height:38px;image-rendering:pixelated}.gear>span{font:12px/14px Arial,'Apple SD Gothic Neo',sans-serif;white-space:nowrap}.gear .equipped{position:absolute;right:-1px;top:-3px;width:16px;height:16px}.chosen{border-image-source:url('assets/px-frame-green.svg');position:relative}.chosen:after{content:'';width:4px;height:4px;background:#fff1c5;position:absolute;left:-3px;top:-3px}.detail{display:flex;justify-content:space-between;align-items:center;font:12px/16px Arial,'Apple SD Gothic Neo',sans-serif;margin-top:8px}.detail strong{font:12px/16px Neo;color:#18251e;background:#b8cf8b;padding:0 4px}.skill-cards{display:grid;grid-template-columns:repeat(3,1fr);gap:8px}.skill-card{height:74px;display:flex;flex-direction:column;align-items:center;justify-content:center;gap:1px}.skill-card .ico{height:28px;width:28px}.skill-card span{font-size:16px;line-height:16px}.skill-card small{font:11px/14px Arial,'Apple SD Gothic Neo',sans-serif;color:#18251e}.drawer{position:absolute;right:12px;top:66px;width:188px;padding:4px 6px 6px;z-index:10;filter:drop-shadow(4px 4px #18251e)}.drawer-title{display:flex;align-items:center;justify-content:space-between;border-bottom:2px solid #979b78;height:38px}.drawer-title button{width:44px;height:38px;background:none;display:grid;place-items:center;margin-right:-8px}.drawer-title button .ico{width:24px;height:24px}.content-item{display:flex;align-items:center;gap:12px;min-height:60px;width:100%;background:none;text-align:left;border-bottom:2px solid #979b78}.content-item:last-child{border:0}.content-item>div{display:flex;flex-direction:column;gap:4px}.content-item small{font:12px Arial,'Apple SD Gothic Neo',sans-serif;color:#485745}.content-item>b{margin-left:auto}.closeups{display:flex;gap:36px;margin-top:30px}.detail-spec{width:660px;padding:4px 24px 0 0}.detail-spec h2{font-family:Neo;font-size:32px;line-height:1.25;font-weight:normal;margin-bottom:14px}.detail-spec>p{font-size:16px;line-height:1.9;color:#5b6853;word-break:keep-all}.palette{display:flex;gap:8px;margin:22px 0 26px}.swatch{width:52px;height:52px;border:2px solid #18251e;box-shadow:2px 2px #979b78}.component-strip{display:flex;align-items:center;gap:12px;padding:16px;background:#e5dcb5;margin-top:20px;width:620px}.component-strip .ico{width:48px;height:48px}.component-strip .frame{width:112px;height:64px;font-family:Neo;font-size:16px;display:grid;place-items:center}.spec-row{border-top:2px solid #cccbb3;margin-top:22px;padding-top:16px;display:flex;gap:30px;font-size:15px;line-height:1.8}.spec-row strong{font-family:Neo;font-size:20px;min-width:112px}.spec-row span{color:#5b6853}.zoom-legend{font:12px Arial,sans-serif;color:#5b6853;margin:8px 0}.live-shell{display:flex;justify-content:center;padding:40px;min-height:100vh;gap:48px;background:#f4efdc}.live-copy{max-width:330px;padding-top:35px;line-height:1.8}.live-copy h1{font:32px Neo;margin-bottom:16px}.live-copy p{font-size:15px}.live .drawer{display:none}.live.menu-open .drawer{display:block}@media(max-width:700px){.live-shell{padding:0;display:block;background:#18251e}.live-copy{display:none}.live-shell .phone{margin:0 auto;box-shadow:none}}
'''

def header(sub,heading,note): return f'<header><div><div class="eyebrow">{sub}</div><h1>{heading}</h1></div><p class="intro">{note}</p></header>'
def footer(n): return f'<footer><span>RCG · 도트 작업실 수정 시안 · 기존 게임 아트 사용 · 수치는 예시 · Unity 적용 전</span><span>2026.09.18 / REV.02 / {n:02d}</span></footer>'

board1='<section class="page" id="pixel-v2-tabs" data-document-role="page" data-label="도트 작업실 v2 · 네 가지 하단 탭">'+header('03 / PIXEL WORKSHOP / REV.02','손으로 찍은 도트 작업실.','2px 외곽선 · 작은 픽셀 아이콘 · 한글 도트 제목<br>선택은 주황색, 조작은 녹색. 배경은 위까지 넓게.')+'<div class="overview">'+''.join(f'<article><div class="screen-label">0{i+1} · {tab}<span>360 × 640</span></div>{phone(tab)}<p class="caption">{note}</p></article>' for i,(tab,note) in enumerate([('상태','도트 숫자와 마디가 있는 경험치 게이지'),('강화','눌러 볼 수 있는 크기의 세 가지 강화 버튼'),('장비','기존 장비 아트와 선택 모서리 표시'),('스킬','직접 그린 빗자루·걸레·분무기 아이콘')]))+'</div>'+footer(1)+'</section>'
swatches=''.join(f'<div class="swatch" style="background:{PAL[k]}"></div>' for k in ['ink','edge','shade','paper','light','green','mint','orange','peach'])
board2=f'''<section class="page" id="pixel-v2-detail" data-document-role="page" data-label="도트 작업실 v2 · 소재와 메뉴">{header('03 / PIXEL WORKSHOP / DETAILS','테두리부터, 같은 도트 규칙.','동일한 화면 비율과 기존 게임 기능 유지<br>상단 메뉴에는 던전·설정, 스킬은 하단 탭에만')}<div class="closeups"><div class="detail-spec"><h2>작은 어긋남이 있는<br>오래 쓴 작업 도구의 느낌.</h2><p>모서리는 두 칸씩 꺾고, 밝은 윗선과 어두운 아랫선을 찍었습니다. 일부 선은 한 칸씩 비워 기계적으로 반듯한 느낌을 줄였습니다.</p><div class="palette">{swatches}</div><div class="component-strip">{icon('status')}{icon('upgrade')}{icon('equipment')}{icon('skill')}{icon('dungeon')}{icon('settings')}<div class="frame">기본</div><div class="frame green">선택</div></div><p class="zoom-legend">직접 그린 픽셀 아이콘 · 문양 확대</p><div class="spec-row"><strong>상단 67.5%</strong><span>배경은 상단·좌우 끝까지 이어집니다.<br>작은 HUD만 겹쳐서 표시합니다.</span></div><div class="spec-row"><strong>최소 44px</strong><span>메뉴와 스킬 슬롯, 강화 버튼, 하단 탭의<br>누르는 영역을 확보했습니다.</span></div><div class="spec-row"><strong>한글 가독성</strong><span>제목·탭·주요 숫자는 도트 글꼴.<br>작은 장비 설명과 보조 정보는 읽기 쉬운 글꼴.</span></div></div><article><div class="screen-label">기본 화면<span>배경 약 68%</span></div>{phone('상태')}</article><article><div class="screen-label">콘텐츠 메뉴<span>스킬 중복 없음</span></div>{phone('상태',True)}</article></div>{footer(2)}</section>'''

def doc(body,script=''): return '<!doctype html><html lang="ko"><head><meta charset="UTF-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>RCG 도트 작업실 v2</title><style>'+CSS+'</style></head><body>'+body+script+'</body></html>'

(OUT/'rcg-hand-pixel.html').write_text(doc(board1+board2))
live=phone('상태',True,True)
script='''<script>document.querySelectorAll('.live .tab').forEach(button=>button.addEventListener('click',()=>{const p=button.closest('.phone');p.querySelectorAll('[data-panel]').forEach(s=>s.hidden=s.dataset.panel!==button.dataset.tab);p.querySelectorAll('[data-tab]').forEach(b=>{const a=b===button;b.classList.toggle('active',a);b.setAttribute('aria-pressed',a)});}));document.querySelector('.live .menu-toggle').addEventListener('click',()=>document.querySelector('.live').classList.toggle('menu-open'));document.querySelector('.live .drawer-title button').addEventListener('click',()=>document.querySelector('.live').classList.remove('menu-open'));</script>'''
(OUT/'rcg-hand-pixel-interactive.html').write_text(doc('<main class="live-shell">'+live+'<div class="live-copy"><h1>도트 작업실 v2</h1><p>하단 네 탭과 우측 상단 메뉴를 눌러 볼 수 있는 검토용 시안입니다.</p><p>게임 기능과 강화·장착 동작은 연결하지 않았습니다. 숫자는 예시입니다.</p></div></main>',script))
manifest={'revision':2,'design':'hand-authored pixel workshop','grid_px':2,'phone':[360,640],'playfield_height':432,'playfield_ratio':0.675,'panel_height':144,'nav_height':64,'palette':PAL,'icons':list(icons),'font':{'name':'NeoDunggeunmo','version':'1.601','source':'https://github.com/neodgm/neodgm','license':'SIL OFL 1.1','use':'prototype only; not installed in Unity'},'unity_applied':False,'artifact':'rcg-hand-pixel.html'}
(OUT/'hand-pixel-manifest.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2))
with zipfile.ZipFile(OUT/'rcg-hand-pixel-source.zip','w',zipfile.ZIP_DEFLATED) as z:
    z.write(OUT/'rcg-hand-pixel.html','index.html')
    for p in ASSETS.iterdir(): z.write(p,'assets/'+p.name)
print(OUT/'rcg-hand-pixel.html')
print(OUT/'rcg-hand-pixel-interactive.html')
