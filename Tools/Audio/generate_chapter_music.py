"""Render the 45 independent v3 scores using macOS sampled instruments.
Requires macOS, Swift, numpy and soundfile. No sound bank is copied or distributed.
"""
from pathlib import Path
import argparse, hashlib, html, json, os, subprocess, tempfile, uuid
import numpy as np
import soundfile as sf
import imageio_ffmpeg
from chapter_score_design import CHAPTERS
from chapter_score_v3 import designs, compose
from compose_chapter_score import write_midi

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Assets/_Project/Resources/ChapterMusic'
DOC=ROOT/'Docs/Design/chapter-music'
SR=44100
def meta(path, audio=False, folder=False):
    target = Path(str(path)+'.meta')
    if target.exists():
        return
    guid = uuid.uuid5(uuid.NAMESPACE_URL, 'rcg-original-score/'+str(path.relative_to(ROOT))).hex
    body = f'fileFormatVersion: 2\nguid: {guid}\n'
    if folder:
        body += 'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    if audio:
        body += '''AudioImporter:
  externalObjects: {}
  serializedVersion: 8
  defaultSettings:
    serializedVersion: 2
    loadType: 2
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.75
    conversionMode: 0
    preloadAudioData: 0
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 1
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
'''
    target.write_text(body)

def encode_ogg(path,audio):
    # libsndfile's bundled Vorbis writer can crash on certain long loop lengths.
    # Write a PCM master and use the separately bundled FFmpeg Vorbis encoder.
    assert np.isfinite(audio).all()
    master=Path(str(path)+'.pcm.wav')
    sf.write(master,audio,SR,subtype='PCM_24')
    subprocess.run([imageio_ffmpeg.get_ffmpeg_exe(),'-hide_banner','-loglevel','error','-y','-i',str(master),'-c:a','libvorbis','-q:a','5',str(path)],check=True)
    master.unlink()


def write_docs(tracks):
    (DOC/'manifest.json').write_text(json.dumps(tracks,ensure_ascii=False,indent=2)+'\n')
    rows=[]; sections=[]
    labels={'normal':'일반','boss':'보스전','promotion':'승급전'}
    for c in range(1,16):
        cards=[]
        for t in (t for t in tracks if t['chapter']==c):
            esc=html.escape
            image=f'../../../Assets/_Project/Resources/ChapterArt/Backgrounds/{t["id"]}.png'
            sound=f'../../../Assets/_Project/Resources/ChapterMusic/{t["id"]}.ogg?v={t["sha256"][:12]}'
            cards.append(f'<article><img src="{image}" alt="{esc(t["map_name"])}"><div class="content"><span class="tag">{labels[t["role"]]} · {t["time_signature"]} · {t["bpm"]} BPM</span><h3>{esc(t["title"])}</h3><p>{esc(t["scene"])}</p><p class="instruments">{esc(" · ".join(t["instruments"]))}</p><audio controls loop preload="none" src="{sound}"></audio><small>{t["seconds"]:.0f}초 · <a href="midi/{t["id"]}.mid">MIDI 악보</a></small></div></article>')
            rows.append(f'|{c}|{labels[t["role"]]}|{t["title"]}|{t["time_signature"]} · {t["bpm"]}|{t["scene"]}|')
        sections.append(f'<section id="ch{c}" style="--accent:{CHAPTERS[c][2]}"><h2><b>{c:02}</b> {CHAPTERS[c][0]}</h2><p class="palette">{CHAPTERS[c][1]}</p><div class="grid">'+''.join(cards)+'</div></section>')
    total=sum(t['seconds'] for t in tracks)/60
    page='''<!doctype html><html lang="ko"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>RCG OST · 맵별 재작곡 v3</title><style>
:root{color-scheme:dark}*{box-sizing:border-box}body{font-family:system-ui;background:#10151b;color:#ecf0ef;max-width:1380px;margin:auto;padding:32px}h1{font-size:36px;letter-spacing:-1px}header p{color:#afc1c9;line-height:1.8;max-width:950px}nav{display:flex;flex-wrap:wrap;gap:8px;margin:28px 0}a{color:#a3d5cb}nav a{background:#203039;padding:8px 13px;border-radius:8px;text-decoration:none}section{margin:42px 0 64px;scroll-margin-top:24px}h2{font-size:24px;margin-bottom:8px}h2 b{color:var(--accent);margin-right:12px}.palette{color:#afc1c9}.grid{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:18px}article{background:#1a242d;border:1px solid #30414b;border-top:3px solid var(--accent);border-radius:12px;overflow:hidden}img{display:block;width:100%;aspect-ratio:4/1;object-fit:cover}.content{padding:18px}h3{font-size:19px;min-height:48px;line-height:1.4;margin:14px 0 8px}.tag{font-size:12px;color:var(--accent)}p{font-size:14px;line-height:1.65}.content p{min-height:46px}.instruments{color:#91a7b3;font-size:12px}audio{width:100%;height:38px}small{display:block;color:#90a3ac;margin-top:10px}.badge{letter-spacing:3px;font-size:12px;color:#87baa6}.compare{background:#20322f;padding:18px;border-radius:12px;max-width:670px}.compare audio{margin-top:10px}@media(max-width:850px){.grid{grid-template-columns:1fr}body{padding:18px}h1{font-size:28px}h3,.content p{min-height:0}}
</style><header><div class="badge">RCG ORIGINAL SCORE · VERSION 03 · CH15 승급 · 신규곡 무명의 신</div><h1>골목의 작은 발걸음에서, 창세의 빛까지</h1><p>일반전은 맵의 색과 몹의 생태, 보스전은 압박감·의무감·위압감, 승급전은 웅장함·거대함·서약의 숭고함. 각 맵과 몬스터의 형태를 반영해 45곡을 다시 편곡했습니다. 승급전은 거대한 시험에 맞서는 의식으로 전개됩니다.</p><p>총 TIME분 · 샘플 악기 기반 연주곡 · 보컬 가사 없음 · 루프 재생</p><div class="compare">분위기 비교 미리듣기: 골목 일반·보스·승급 → 세계수 일반·보스·승급 → 창세 일반·보스·승급<audio controls preload="none" src="preview-v3.ogg"></audio></div></header><nav>NAV</nav>SECTIONS<script>document.addEventListener('play',e=>{document.querySelectorAll('audio').forEach(a=>{if(a!==e.target)a.pause()})},true)</script></html>'''
    page=page.replace('TIME',f'{total:.1f}').replace('NAV',''.join(f'<a href="#ch{c}">{c:02} {CHAPTERS[c][0]}</a>' for c in range(1,16))).replace('SECTIONS',''.join(sections))
    (DOC/'index.html').write_text(page)
    readme=f'''# RCG 맵별 배경음악 v3 — 45곡 전면 재작곡

[맵과 함께 전곡 듣기](index.html) · [전곡 매핑과 분석 수치](manifest.json) · [비교 미리듣기](preview-v3.ogg)

15챕터는 `primordial_score.py`의 별도 악보로 다시 제작했다. 낮은 오르간과 열린 5도, 거대 북, 긴 합창·금관 선율로 태초의 위압감을 표현한다. 승급전은 `creation_trial_score.py`로 처음부터 새로 작곡했다. 6/8박, 심판의 충격과 여백, 목관의 고독한 응답, 현악의 접근, 심연의 합창을 대비시키는 여섯 구간으로 구성한다.

이번 v3는 `Tools/Audio/chapter_score_v3.py`에 맵의 색·일반 몬스터의 생태·보스와 승급 몬스터의 형태를 명시하고 전투 유형별 감정선을 다시 구성했다.

- 일반전: 15개의 새 주제 선율, 절제한 타악기와 공간. 골목의 작은 폐기물, 하수도 부유물, 공장 설비, 왕실 시종, 병든 세계수의 생태가 장소의 음색과 호흡을 결정한다.
- 보스전: 전용 저음 페달, 이동하는 불안한 화성, 무거운 박동과 긴장된 짧은 주제. 왕관 쓴 쓰레기왕의 무게, 악어 같은 배수관 턱, 유압 압축 주기, 가시 왕관 수액 여왕의 위엄 등 15개 형태를 따로 편곡한다. 이전 코믹한 추격 리듬은 사용하지 않는다.
- 승급전: 15개의 독립된 긴 선율, 넓은 현악 화성, 절제된 합창, 의식적인 팀파니와 저음. 초반부터 경외와 서약의 성격을 부여하고 후반에는 편성·음역·공간을 확장한다. 축하 징글이 아니라 거대한 존재 앞에서 자격을 증명하는 전투다.

0번 튜토리얼만 1번 일반곡을 재사용한다. 전용 MIDI와 기존 게임 리소스 경로를 유지한다.

44.1 kHz 스테레오 Ogg, 총 {total:.2f}분. 악기 소리는 macOS 기본 DLS 뱅크를 AVAudioUnitSampler로 오프라인 렌더링했다. 실제 연주 녹음이나 외부 음악 생성 모델 결과가 아니다. 시스템 사운드뱅크 자체는 복사/배포하지 않는다. 곡별 MIDI는 `midi/`에 있으며 다른 음원으로 재편곡 가능하다. 자연스러운 릴리스/공간계 꼬리를 위해 두 번 연주한 두 번째 사이클을 사용하고 경계에 4ms 디클릭을 적용한다.

기존 Unity 리소스 경로와 GUID를 유지하므로 전투별 음악 연결은 그대로 적용된다. 브라우저 캐시와 혼동하지 않도록 플레이어 음원 URL에는 파일 해시를 붙였다.

재생성(macOS): `/tmp/rcg-music-venv/bin/python Tools/Audio/generate_chapter_music.py`. Python 패키지는 `Tools/Audio/requirements.txt`; Swift가 필요하다. `--only ch01-normal`은 임시 폴더에 한 곡만 렌더링하고 게임 음원을 변경하지 않는다. `--reuse-existing`은 소스 해시가 일치하는 임시 렌더만 재사용한다.

|챕터|유형|곡명|박자 · BPM|맵/스토리 편곡|
|---|---|---|---|---|
'''+ '\n'.join(rows)+'\n'
    (DOC/'README.md').write_text(readme)


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--only',help='Render one score in staging without publishing')
    parser.add_argument('--reuse-existing',action='store_true')
    parser.add_argument('--chapter',type=int,choices=range(1,16),help='Replace only one chapter, preserve all other audio files')
    parser.add_argument('--publish-only',action='store_true',help='Publish the --only track and preserve all other tracks')
    args=parser.parse_args()
    if args.publish_only and not args.only: parser.error('--publish-only requires --only')
    stage=Path(tempfile.gettempdir())/'rcg-score-v3';stage.mkdir(exist_ok=True)
    code=Path(__file__).parent
    revision=hashlib.sha256(b''.join((code/f).read_bytes() for f in ('chapter_score_design.py','chapter_score_v3.py','primordial_score.py','creation_trial_score.py','compose_chapter_score.py','render_score.swift','generate_chapter_music.py'))).hexdigest()
    renderer=stage/'render_score'
    subprocess.run(['swiftc','-O',str(code/'render_score.swift'),'-o',str(renderer)],check=True)
    selected=[d for d in designs() if (not args.only or d['id']==args.only) and (not args.chapter or d['chapter']==args.chapter)]
    if not selected: raise ValueError('Unknown track id')
    tracks=[]
    art=json.loads((ROOT/'Docs/Design/chapter-original-art/manifest.json').read_text())
    maps={j['id']:j['name'] for j in art['jobs'] if j['kind']=='background'}
    for d in selected:
        key=d['id']; score=compose(d)
        source=stage/(key+'.json');source.write_text(json.dumps(score,separators=(',',':')))
        signature=stage/(key+'.revision'); ogg=stage/(key+'.ogg')
        if not(args.reuse_existing and ogg.exists() and signature.exists() and signature.read_text()==revision):
            wav=stage/(key+'.wav')
            subprocess.run([str(renderer),str(source),str(wav)],check=True,stdout=subprocess.DEVNULL)
            audio,sr=sf.read(wav,dtype='float32',always_2d=True)
            assert sr==SR and len(audio)==round(score['beats']*60/d['bpm']*SR)
            audio-=audio.mean(axis=0)
            peak=float(np.max(np.abs(audio)));rms=float(np.sqrt(np.mean(audio**2)))
            assert peak>.001, 'Silent sampler output'
            audio*=min(.12/max(rms,1e-9),.79/max(peak,1e-9))
            ramp=np.linspace(0,1,round(.004*SR),dtype=np.float32)
            audio[:len(ramp)]*=ramp[:,None];audio[-len(ramp):]*=ramp[::-1,None]
            encode_ogg(ogg,audio)
            signature.write_text(revision)
            wav.unlink()
        write_midi(stage/(key+'.mid'),score,d)
        audio,sr=sf.read(ogg,dtype='float32',always_2d=True)
        assert np.isfinite(audio).all() and .001<np.max(np.abs(audio))<1
        t=dict(d)
        t.update(version=3,beats=score['beats'],seconds=round(len(audio)/sr,3),sample_rate=sr,channels=2,
            resource='ChapterMusic/'+key,sha256=hashlib.sha256(ogg.read_bytes()).hexdigest(),
            map_name=maps.get(key,d['chapter_title']),instruments=[l['name'] for l in score['lanes']],
            note_count=len(score['events']),score_sha256=hashlib.sha256(source.read_bytes()).hexdigest(),
            composition_revision=revision,peak_dbfs=round(float(20*np.log10(np.max(np.abs(audio)))),2),
            rms_dbfs=round(float(20*np.log10(np.sqrt(np.mean(audio**2)))),2),
            loop_step=float(np.max(np.abs(audio[-1]-audio[0]))),
            time_signature=d.get('time_signature_override') or ('7/8' if d['meter']==3.5 else '6/8' if d['feel'] in {'dragon','inferno','heartwood'} else f'{int(d["meter"])}/4'))
        tracks.append(t)
        print(f'{key}: {t["title"]} · {t["time_signature"]} · {t["seconds"]:.1f}s · {len(score["lanes"])} instruments · {t["peak_dbfs"]} dBFS',flush=True)
    if args.only and not args.publish_only:
        print('Preview:',stage/(args.only+'.ogg'));return
    assert len(tracks)==(1 if args.publish_only else 3 if args.chapter else 45)
    OUT.mkdir(parents=True,exist_ok=True);DOC.mkdir(parents=True,exist_ok=True)
    (DOC/'midi').mkdir(exist_ok=True);meta(OUT,folder=True)
    # Publish only after the complete set has rendered successfully.
    for t in tracks:
        target=OUT/(t['id']+'.ogg');tmp=OUT/(t['id']+'.pending')
        tmp.write_bytes((stage/(t['id']+'.ogg')).read_bytes());os.replace(tmp,target);meta(target,audio=True)
        (DOC/'midi'/(t['id']+'.mid')).write_bytes((stage/(t['id']+'.mid')).read_bytes())
    if args.chapter or args.publish_only:
        prior=json.loads((DOC/'manifest.json').read_text())
        updated={t['id'] for t in tracks}
        tracks=[t for t in prior if t['id'] not in updated]+tracks
        tracks.sort(key=lambda t:(t['chapter'],['normal','boss','promotion'].index(t['role'])))
    pieces=[]
    for key,start in [(f'ch{c:02}-{role}',0 if c==1 else 24) for c in (1,9,15) for role in ('normal','boss','promotion')]:
        a,sr=sf.read(OUT/(key+'.ogg'),dtype='float32',always_2d=True)
        a=a[round(start*sr):round((start+8)*sr)].copy()
        fade=np.linspace(0,1,round(.12*sr),dtype=np.float32)
        a[:len(fade)]*=fade[:,None];a[-len(fade):]*=fade[::-1,None]
        pieces.extend([a,np.zeros((round(.3*sr),2),dtype=np.float32)])
    encode_ogg(DOC/'preview-v3.ogg',np.concatenate(pieces))
    write_docs(tracks)
    print('Published 45 v3 tracks, MIDI scores, manifest, map gallery and comparison preview.')

if __name__=='__main__': main()
