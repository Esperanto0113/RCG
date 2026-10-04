"""Revoice the existing 45 scores as chiptunes, without changing any score events.
Run with the dependencies in requirements.txt. Stages and validates all files before
replacing game audio; original audio is backed up in the staging directory.
"""
from pathlib import Path
import hashlib
import json
import os
import tempfile

import numpy as np
import soundfile as sf
from chapter_score_v3 import designs, compose
from generate_chapter_music import encode_ogg

ROOT = Path(__file__).resolve().parents[2]
DOC = ROOT / 'Docs/Design/chapter-music'
OUT = ROOT / 'Assets/_Project/Resources/ChapterMusic'
SR = 44100
STAGE = Path(tempfile.gettempdir()) / 'rcg-chiptune'
TABLES = {}


def profile(name):
    if name in {'timpani', 'taiko'}:
        return 'chip-tom'
    if name in {'bass', 'synthbass', 'cello', 'contrabass'}:
        return 'triangle'
    if name in {'piano', 'epiano', 'harp', 'celesta', 'vibes', 'glass', 'tubular', 'marimba', 'musicbox', 'echoes'}:
        return 'stepped-triangle'
    if name in {'flute', 'choir', 'slowstrings', 'strings'}:
        return 'soft-square'
    if name in {'pizz', 'harpsichord', 'guitar'}:
        return 'pulse-25'
    return 'square'


def oscillator(note, count, kind):
    frequency = 440 * 2 ** ((note - 69) / 12)
    key = (note, kind)
    if key not in TABLES:
        phase = np.arange(2048, dtype=np.float64) / 2048
        wave = np.zeros(2048)
        # Band-limit before quantizing amplitude, to avoid harsh aliased high notes.
        harmonics = min(24, int(16000 / frequency))
        for h in range(1, harmonics + 1):
            if kind in {'triangle', 'stepped-triangle'}:
                if h % 2:
                    wave += (-1) ** ((h - 1) // 2) * np.sin(2 * np.pi * h * phase) / h ** 2
            elif kind == 'pulse-25':
                wave += 2 * np.sin(np.pi * h * .25) / (np.pi * h) * np.cos(2 * np.pi * h * (phase - .125))
            elif h % 2:
                wave += np.sin(2 * np.pi * h * phase) / h ** (1.65 if kind == 'soft-square' else 1)
        wave /= max(np.max(np.abs(wave)), 1e-9)
        levels = 15 if kind == 'stepped-triangle' else 127
        TABLES[key] = (np.round(wave * levels) / levels).astype(np.float32)
    indices = (np.arange(count, dtype=np.float64) * (frequency * 2048 / SR)).astype(np.int64) % 2048
    return TABLES[key][indices]


def voice(event, lane, seconds, seed):
    name = lane['name']
    kind = 'noise-drums' if lane['percussion'] else profile(name)
    release = .04 if kind in {'noise-drums', 'chip-tom'} else .055
    count = max(2, round((seconds + release) * SR))
    t = np.arange(count, dtype=np.float32) / SR
    if kind == 'noise-drums':
        rng = np.random.default_rng(seed)
        # Sample-held one-bit noise, plus a pitched chip kick on the original drum events.
        note = event['note']
        hold = 3 if note in {42, 44, 46, 49, 51} else 7
        noise = np.repeat(rng.choice(np.array([-1., 1.], dtype=np.float32), (count + hold - 1) // hold), hold)[:count]
        if note in {35, 36, 41, 43, 45, 47, 48, 50}:
            phase = 2 * np.pi * (48 * t + 100 * .025 * (1 - np.exp(-t / .025)))
            wave = np.sin(phase) * np.exp(-t * 22) + .12 * noise * np.exp(-t * 70)
        else:
            decay = 40 if note in {42, 44} else 13 if note in {46, 49, 51} else 24
            wave = noise * np.exp(-t * decay) * .5
    else:
        wave = oscillator(event['note'], count, 'triangle' if kind == 'chip-tom' else kind)
        if kind == 'chip-tom':
            wave = wave * np.exp(-t * 9)
        elif kind in {'stepped-triangle', 'pulse-25'}:
            wave = wave * (.3 + .7 * np.exp(-t * 5))
    attack = .012 if kind == 'soft-square' else .003
    envelope = np.minimum(t / attack, 1) * np.clip((seconds + release - t) / release, 0, 1)
    amplitude = 10 ** (lane['gain'] / 20) * (event['velocity'] / 127) ** 1.3
    return (wave * envelope * amplitude).astype(np.float32), kind


def render(score):
    frames = round(score['beats'] * 60 / score['bpm'] * SR)
    audio = np.zeros((frames, 2), dtype=np.float32)
    timbres = {}
    for index, event in enumerate(score['events']):
        lane = score['lanes'][event['lane']]
        wave, kind = voice(event, lane, event['duration'] * 60 / score['bpm'], index)
        timbres[lane['name']] = kind
        pan = np.clip(lane['pan'] / 100, -1, 1)
        gains = np.array([np.cos((pan + 1) * np.pi / 4), np.sin((pan + 1) * np.pi / 4)], dtype=np.float32)
        start = round(event['beat'] * 60 / score['bpm'] * SR) % frames
        # Wrap releases across the loop rather than dropping end-of-song notes.
        for offset in range(0, len(wave), frames):
            part = wave[offset:offset + frames]
            split = min(len(part), frames - start)
            audio[start:start + split] += part[:split, None] * gains
            if split < len(part):
                audio[:len(part) - split] += part[split:, None] * gains
    # Keep some of the original room's breadth without washing out chip articulation.
    room = min(.12, score['reverb'] / 400)
    dry = audio.copy()
    for delay, gain in ((.047, room), (.089, room * .6), (.137, room * .35)):
        audio += np.roll(dry[:, ::-1], round(delay * SR), axis=0) * gain
    return audio, timbres


def check(path, expected_frames):
    audio, sr = sf.read(path, dtype='float32', always_2d=True)
    assert sr == SR and audio.shape == (expected_frames, 2), path
    assert np.isfinite(audio).all()
    peak = float(np.max(np.abs(audio)))
    rms = float(np.sqrt(np.mean(audio ** 2)))
    seam = float(np.max(np.abs(audio[-1] - audio[0])))
    assert peak < 1 and .015 < rms < .25, (path, peak, rms)
    assert seam < .015, (path, seam)
    return dict(peak_dbfs=round(20 * np.log10(peak), 2), rms_dbfs=round(20 * np.log10(rms), 2), loop_step=seam)


def main():
    STAGE.mkdir(exist_ok=True)
    backup = STAGE / 'originals'
    backup.mkdir(exist_ok=True)
    tracks = json.loads((DOC / 'manifest.json').read_text())
    briefs = {d['id']: d for d in designs()}
    revision = hashlib.sha256(Path(__file__).read_bytes()).hexdigest()
    # Verify ALL original scores before rendering or changing any output.
    scores = {}
    for track in tracks:
        score = compose(briefs[track['id']])
        digest = hashlib.sha256(json.dumps(score, separators=(',', ':')).encode()).hexdigest()
        assert digest == track['score_sha256'], ('Composition changed', track['id'])
        assert len(score['events']) == track['note_count']
        scores[track['id']] = score
    for track in tracks:
        key = track['id']
        source = OUT / (key + '.ogg')
        original = backup / source.name
        if not original.exists():
            original.write_bytes(source.read_bytes())
        audio, timbres = render(scores[key])
        target_rms = 10 ** (track.get('original_rms_dbfs', track['rms_dbfs']) / 20)
        audio *= min(target_rms / max(float(np.sqrt(np.mean(audio ** 2))), 1e-9), .78 / max(float(np.max(np.abs(audio))), 1e-9))
        ramp = np.linspace(0, 1, round(.004 * SR), dtype=np.float32)
        audio[:len(ramp)] *= ramp[:, None]
        audio[-len(ramp):] *= ramp[::-1, None]
        target = STAGE / source.name
        encode_ogg(target, audio)
        metrics = check(target, len(audio))
        track.setdefault('original_sha256', track['sha256'])
        track.setdefault('original_rms_dbfs', track['rms_dbfs'])
        track.update(metrics, sound_style='8-bit chiptune', chip_timbres=timbres,
                     render_revision=revision, sha256=hashlib.sha256(target.read_bytes()).hexdigest())
        print(f'{key}: unchanged {track["note_count"]} notes / {track["bpm"]} BPM; {metrics}', flush=True)
    # Publish only after all 45 files passed checks. Preserve Unity GUIDs and MIDI files.
    for track in tracks:
        path = OUT / (track['id'] + '.ogg')
        pending = path.with_suffix('.pending')
        pending.write_bytes((STAGE / path.name).read_bytes())
        os.replace(pending, path)
    (DOC / 'manifest.json').write_text(json.dumps(tracks, ensure_ascii=False, indent=2) + '\n')
    page = (DOC / 'index.html').read_text()
    import re
    for track in tracks:
        page = re.sub(re.escape(track['id'] + '.ogg?v=') + '[a-f0-9]+', track['id'] + '.ogg?v=' + track['sha256'][:12], page)
    page = page.replace('샘플 악기 기반 연주곡', '원곡 악보 유지 · 8비트 칩 음색')
    page = page.replace('RCG OST · 맵별 재작곡 v3', 'RCG OST · 8비트 음색 버전')
    (DOC / 'index.html').write_text(page)
    pieces = []
    for c in (1, 9, 15):
        for role in ('normal', 'boss', 'promotion'):
            audio, _ = sf.read(OUT / f'ch{c:02}-{role}.ogg', dtype='float32', always_2d=True)
            start = 0 if c == 1 else 24
            part = audio[start * SR:(start + 8) * SR].copy()
            fade = np.linspace(0, 1, round(.12 * SR), dtype=np.float32)
            part[:len(fade)] *= fade[:, None]
            part[-len(fade):] *= fade[::-1, None]
            pieces.extend([part, np.zeros((round(.3 * SR), 2), dtype=np.float32)])
    encode_ogg(DOC / 'preview-v3.ogg', np.concatenate(pieces))
    print('PASS: published 45 chiptune loops with identical score hashes; MIDI and Unity metadata unchanged.', flush=True)


if __name__ == '__main__':
    main()
