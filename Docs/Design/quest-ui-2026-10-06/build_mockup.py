from pathlib import Path
from reportlab.pdfgen import canvas
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.lib.colors import HexColor

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'output/pdf/quest-workshop-concept.pdf'
OUT.parent.mkdir(parents=True, exist_ok=True)
pdfmetrics.registerFont(TTFont('Pixel', str(ROOT / 'Assets/_Project/Resources/Fonts/NeoDunggeunmo.ttf')))
c = canvas.Canvas(str(OUT), pagesize=(360, 640))
c.setTitle('RCG 도트 작업실 - 퀘스트와 업적')
INK, PAPER, LIGHT, GREEN, ORANGE, SHADE = ['#'+s for s in ['18251e','e5dcb5','fff1c5','76925b','a25230','979b78']]
def rect(x,y,w,h,color):
    c.setFillColor(HexColor(color)); c.rect(x,640-y-h,w,h,stroke=0,fill=1)
def text(x,y,s,size=12,color=INK):
    c.setFillColor(HexColor(color)); c.setFont('Pixel',size); c.drawString(x,640-y-size,s)
def panel(x,y,w,h,color=PAPER):
    rect(x+2,y,w-4,h,INK); rect(x,y+2,w,h-4,INK)
    rect(x+2,y+2,w-4,h-4,color); rect(x+4,y+3,w-12,1,LIGHT)
def button(x,y,w,h,s,active=False):
    panel(x,y,w,h,GREEN if active else PAPER); text(x+8,y+10,s,12,LIGHT if active else INK)
for mode in range(3):
    rect(0,0,360,640,INK); panel(10,12,340,616)
    text(24,26,'업무 수첩',22); button(300,24,34,38,'X')
    text(24,66,'반짝 120    /    입장권 3',12)
    for i,s in enumerate(['일일','주간','업적']):
        button(22+i*107,94,102,42,s,i==mode)
    if mode<2:
        text(24,149,'초기화까지 '+('08:24:16' if mode==0 else '4일 08:24'),12)
        panel(22,176,316,150)
        text(34,187,'오늘의 활약도' if mode==0 else '이번 주 활약도',14)
        text(248,187,'60/100',14,ORANGE)
        rect(34,218,292,8,SHADE); rect(34,218,175,8,GREEN)
        for i,n in enumerate([25,50,75,100]):
            button(32+i*75,236,69,50,str(n)+(' 받기' if n==50 else ''),n==50)
        text(34,298,'12개 중 10개 완료하면 100',11)
        rows=[('오늘도 출근','오늘 접속','1 / 1','수령'),('기본 청소','몬스터 100마리 처치','64 / 100','진행 중'),('구역 정리','적 묶음 전부 처치','1 / 1','수령')]
        if mode==1: rows=[('꾸준한 출근','서로 다른 3일 접속','2 / 3','진행 중'),('대량 청소','몬스터 2,000마리 처치','820 / 2,000','진행 중'),('성장 투자','성장 강화 5회','5 / 5','수령')]
        y=338
    else:
        for i,s in enumerate(['쓸기','닦기','뿌리기']): button(22+i*107,148,102,40,s,i==0)
        panel(22,200,316,64,GREEN); text(34,210,'기술의 흔적이 성장으로',15,LIGHT); text(34,235,'쓸기 업적 보상 · 쓸기 스킬 포인트',11,LIGHT)
        rows=[('빗자루는 거들 뿐','쓸기 누적 100회 · 보상 1P','100 / 100','수령'),('한 번에 끝내자','한 시전으로 3마리 처치 · 1P','2 / 3','진행 중'),('먼지 하나 남기지 않고','한 묶음 20마리 동시 처치 · 2P','0 / 20','진행 중'),('앞으로 받을 일 줄이기','후방 적 누적 처치 · 1P','14 / 100','진행 중')]
        y=276
    for name,desc,progress,state in rows:
        panel(22,y,316,70,LIGHT);text(32,y+8,name,14);text(32,y+30,desc,10);text(32,y+50,progress,10)
        button(259,y+16,70,40,state,state=='수령');y+=76
    button(22,580,316,36,'수령 가능한 보상 모두 받기',True)
    text(24,620,'레이아웃 시안 · 수치는 설명용 예시',8,SHADE)
    c.showPage()
c.save()
print(OUT)
