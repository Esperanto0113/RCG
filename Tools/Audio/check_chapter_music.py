"""Check every delivered audio file by decoding it, including loop seams."""
from pathlib import Path
import hashlib
import json
import numpy as np
import soundfile as sf
from chapter_score_v3 import designs, compose

ROOT=Path(__file__).resolve().parents[2]
tracks=json.loads((ROOT/'Docs/Design/chapter-music/manifest.json').read_text())
expected={f'ch{c:02}-{role}' for c in range(1,16) for role in ('normal','boss','promotion')}
assert len(tracks)==45 and {t['id'] for t in tracks}==expected
assert all(t['version']==3 for t in tracks)
assert len({tuple(t['melody']) for t in tracks})==45, 'Every map must have its own theme'
assert len({t['score_sha256'] for t in tracks})==45
briefs = {d['id']: d for d in designs()}
for c in range(1,16):
    chapter=[t for t in tracks if t['chapter']==c]
    assert len({t['feel'] for t in chapter})==3
    assert len({(t['lead'],t['answer']) for t in chapter})==3
hashes=set()
seconds=0
for t in tracks:
    if t.get('sound_style') == '8-bit chiptune':
        score = compose(briefs[t['id']])
        digest = hashlib.sha256(json.dumps(score, separators=(',', ':')).encode()).hexdigest()
        assert digest == t['score_sha256'], ('Original score changed', t['id'])
        assert len(score['events']) == t['note_count']
        assert set(t['chip_timbres']) == {lane['name'] for lane in score['lanes']}
    path=ROOT/'Assets/_Project/Resources/ChapterMusic'/(t['id']+'.ogg')
    digest=hashlib.sha256(path.read_bytes()).hexdigest()
    assert digest==t['sha256'] and digest not in hashes, t['id']
    hashes.add(digest)
    audio,sr=sf.read(path,always_2d=True,dtype='float32')
    assert sr==44100 and audio.shape[1]==2
    assert abs(len(audio)/sr-t['beats']*60/t['bpm'])<1/sr
    assert np.isfinite(audio).all() and np.max(np.abs(audio))<1, t['id']
    assert .015<float(np.sqrt(np.mean(audio**2)))<.25, t['id']
    # A seam must be comparable to normal adjacent samples, not a hard cut.
    step=float(np.max(np.abs(audio[-1]-audio[0])))
    ordinary=float(np.percentile(np.abs(np.diff(audio,axis=0)),99.9))
    assert step<max(.015,ordinary*2), (t['id'],step,ordinary)
    assert Path(str(path)+'.meta').exists()
    assert (ROOT/'Docs/Design/chapter-music/midi'/(t['id']+'.mid')).read_bytes().startswith(b'MThd')
    seconds+=len(audio)/sr
print(f'PASS: 45 unique stereo loops, hashes, duration, finite samples, headroom, RMS, seams and Unity metadata. Total {seconds/60:.2f} minutes.')
