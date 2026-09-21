"""Build a self-contained, frame-steppable preview from the actual runtime atlas."""
from pathlib import Path
import base64
import json
import argparse

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--candidate', action='store_true')
args = parser.parse_args()
source = ROOT / ('Docs/Design/monster-animation-source/v2/packed' if args.candidate else
                 'Assets/_Project/Resources/Characters/Monsters/Animation')
dest = ROOT/'Docs/Design/monster-animation-source'/('v2/preview.html' if args.candidate else 'preview.html')
data = {kind: dict(manifest=json.loads((source/f'{kind}.json').read_text()),
                   image='data:image/png;base64,'+base64.b64encode((source/f'{kind}_sheet.png').read_bytes()).decode())
        for kind in ('dust','grime','boss')}
html = '''<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>몬스터 12프레임 검수</title><style>
*{box-sizing:border-box}body{margin:32px;background:#20242c;color:#f1f2ee;font:16px system-ui}h1{font-size:25px;margin-bottom:8px}p{color:#bec5cc}section{display:flex;gap:14px;flex-wrap:wrap;margin:22px 0}label{display:grid;gap:6px}select,button{font:inherit;color:#f1f2ee;background:#39424e;border:1px solid #566272;border-radius:7px;padding:10px}button{cursor:pointer}#cards{display:flex;gap:16px;flex-wrap:wrap}article{background:#2b313a;border:1px solid #414955;border-radius:12px;padding:14px;flex:1;min-width:300px}h2{font-size:18px;margin:0 0 8px}canvas{width:100%;image-rendering:pixelated;background:#343c47}output{display:block;color:#cad2d8;font:14px monospace;margin-top:8px}#scrub{width:min(100%,800px)}.hidden{display:none}
</style><h1>몬스터 · 12프레임 연속 동작</h1><p>각 칸에는 한 마리만 표시합니다. 저속 재생 또는 프레임 넘기기로 팔·몸통·발 위치를 확인할 수 있습니다.</p>
<section><label>동작<select id="clip"><option value="idle">대기</option><option value="attack" selected>공격</option><option value="death">사망</option></select></label>
<label>속도<select id="speed"><option value="1">1배속</option><option value="0.5">0.5배속</option><option value="0.25">0.25배속</option></select></label>
<label>보기<select id="kind"><option value="all">전체</option><option value="dust">일반</option><option value="grime">엘리트</option><option value="boss">보스</option></select></label>
<button id="pause">일시정지</button><button id="previous">이전 프레임</button><button id="next">다음 프레임</button></section>
<label>재생 위치<input id="scrub" type="range" min="0" max="1000" value="0"></label><section id="cards"></section>
<script>const data=DATA,labels={dust:'일반',grime:'엘리트',boss:'보스'},cards={},images={};
let t=0,last=0,paused=false;const clipSelect=document.querySelector('#clip'),speed=document.querySelector('#speed'),scrub=document.querySelector('#scrub');
for(const k of Object.keys(data)){const article=document.createElement('article');article.innerHTML=`<h2>${labels[k]}</h2><canvas width="480" height="400"></canvas><output></output>`;document.querySelector('#cards').append(article);cards[k]={article,ctx:article.querySelector('canvas').getContext('2d'),output:article.querySelector('output')};images[k]=new Image();images[k].src=data[k].image;}
const current=()=>data.dust.manifest[clipSelect.value];
function setPause(v){paused=v;document.querySelector('#pause').textContent=v?'재생':'일시정지';}
document.querySelector('#pause').onclick=()=>setPause(!paused);
clipSelect.onchange=()=>{t=0;};document.querySelector('#kind').onchange=e=>{for(const[k,c]of Object.entries(cards))c.article.classList.toggle('hidden',e.target.value!=='all'&&e.target.value!==k);};
scrub.oninput=()=>{setPause(true);t=Number(scrub.value)/1000*current().duration;};
function sample(c,time){let i=0;while(i+1<c.starts.length&&time+1e-7>=c.starts[i+1])i++;return i;}
function step(delta){setPause(true);const c=current(),i=sample(c,t);t=c.starts[(i+delta+c.starts.length)%c.starts.length];}
document.querySelector('#previous').onclick=()=>step(-1);document.querySelector('#next').onclick=()=>step(1);
function render(now){const dt=last?Math.min((now-last)/1000,.05):0;last=now;const c=current();if(!paused)t=(t+dt*Number(speed.value))%c.duration;scrub.value=t/c.duration*1000;
for(const[k,card]of Object.entries(cards)){const {ctx,output}=card,m=data[k].manifest,clip=m[clipSelect.value],index=clip.frames[sample(clip,t)],f=m.frames[index],s=250/m.referenceHeight;
ctx.clearRect(0,0,480,400);ctx.imageSmoothingEnabled=false;ctx.strokeStyle='#737e8c';ctx.beginPath();ctx.moveTo(10,350);ctx.lineTo(470,350);ctx.moveTo(270,346);ctx.lineTo(270,354);ctx.stroke();
const img=images[k];ctx.globalAlpha=clipSelect.value==='death'?1-Math.max(0,Math.min(1,(t-.9)/.15)):1;
if(img.complete&&img.naturalWidth)ctx.drawImage(img,f.x,img.naturalHeight-f.y-f.height,f.width,f.height,270-f.width*f.pivotX*s,350-f.height*s,f.width*s,f.height*s);ctx.globalAlpha=1;
output.textContent=`${clipSelect.value} ${index%12+1}/12 · ${t.toFixed(3)}초${clipSelect.value==='attack'&&t>=.24&&t<.30?' · 타격':''}`;}
requestAnimationFrame(render);}requestAnimationFrame(render);
</script></html>'''
dest.write_text(html.replace('DATA',json.dumps(data)))
print(dest)
