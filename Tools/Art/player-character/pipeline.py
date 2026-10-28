#!/usr/bin/env python3
"""Frozen player reference, motion briefs, exact palette processing and review exports."""
import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import re
import shutil
import sys

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
REFERENCE = HERE / 'reference' / 'idle-v1'
RUNTIME = ROOT / 'Assets/_Project/Resources/Characters/FormalCleaner/walk/frame_000.png'
PARTS = ROOT / 'Docs/Design/FormalCleanerReference/part-palettes.json'
DRAFTS = ROOT / '청소부_애니메이션_참고자료/임시/player-pipeline'


def read(path):
    return json.loads(Path(path).read_text(encoding='utf-8'))


def write(path, value):
    Path(path).write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def pixels(im):
    return list(im.getdata())


def histogram(im):
    return Counter(p[:3] for p in pixels(im.convert('RGBA')) if p[3])


def hexcolor(rgb):
    return '#%02x%02x%02x' % tuple(rgb)


def freeze():
    if REFERENCE.exists():
        raise ValueError('Reference already exists. Do not silently rebuild an established style version.')
    im = Image.open(RUNTIME).convert('RGBA')
    hist = histogram(im)
    source_hash = sha(RUNTIME)
    parts = read(PARTS)
    if parts['canonicalSha256'] != source_hash:
        raise ValueError('Existing part samples do not match the current idle. Resample before freezing.')
    colors = sorted(hist, key=lambda c: (sum(v*w for v, w in zip(c, (2126, 7152, 722))), c))
    REFERENCE.mkdir(parents=True)
    shutil.copy2(RUNTIME, REFERENCE / 'idle.png')
    shutil.copy2(str(RUNTIME) + '.meta', REFERENCE / 'idle.png.meta.snapshot')
    write(REFERENCE / 'palette.json', {
        'version': 'idle-v1', 'source_sha256': source_hash,
        'selection': 'Every exact RGB with alpha > 0 in idle only; no quantization or motion union.',
        'visible_color_count': len(colors), 'visible_pixels': sum(hist.values()),
        'colors': [{'index': i, 'hex': hexcolor(c), 'rgb': c, 'count': hist[c],
                    'share': hist[c] / sum(hist.values())} for i, c in enumerate(colors)],
        'alpha_values': sorted(set(im.getchannel('A').getdata())),
    })
    filtered_parts = []
    for part in parts['parts']:
        # These are authored interior samples, never a complete semantic segmentation.
        selected = [c for c in part['colors'] if tuple(c['rgb']) in hist]
        filtered_parts.append({**part, 'colors': selected,
                               'dominant': [c for c in part['dominant'] if c in {hexcolor(v) for v in hist}]})
    write(REFERENCE / 'materials.json', {
        'source_sha256': source_hash, 'sample_source': str(PARTS.relative_to(ROOT)),
        'sample_source_sha256': sha(PARTS),
        'scope': 'Interior samples from this idle, not exhaustive masks or mandatory color proportions.',
        'parts': filtered_parts,
    })
    profile = {
        'version': 'idle-v1', 'source': str(RUNTIME.relative_to(ROOT)), 'source_sha256': source_hash,
        'source_meta_sha256': sha(str(RUNTIME) + '.meta'),
        'materials_sha256': sha(REFERENCE / 'materials.json'),
        'runtime_evidence': 'CleanerSpriteAnimator.EnsureInitialized: idleSprite = walkingFrames[0]',
        'source_canvas': list(im.size), 'source_bbox_exclusive': list(im.getbbox()),
        'source_foot_anchor_top_left': [128, 262],
        'combat_canvas': [640, 512], 'combat_foot_anchor_top_left': [320, 430],
        'idle_placement_on_combat_canvas': [192, 168],
        'pixels_per_unit': 224, 'world_foot_baseline': -23/48,
        'combat_sprite_pivot_normalized': [0.5, (82 + 23/48*224)/512],
        'native_pixel_step': 1, 'default_frame_count': 12,
        'filter': 'Point', 'compression': 'Uncompressed', 'mipmaps': False,
        'alpha_values': [0, 255],
        'form_locks': parts['formLocks'],
        'visual_checks': ['face and hair identity', 'headscarf', 'body and arm proportions',
                          'two apron pockets and X stitch', 'waist bow and tails',
                          'asymmetric skirt folds', 'boots and foot contact',
                          'material shade distribution', 'tool grip and scale',
                          'no frame flicker, clipping, old limb remnants'],
        'generation_backend': 'built-in image_gen with the frozen idle attached',
        'optional_backends': 'IP-Adapter/InstantStyle only after separately configuring a compatible model.',
        'integration': 'Review GIF first; runtime import only when the user requests/approves that version.',
    }
    write(REFERENCE / 'profile.json', profile)
    (REFERENCE / 'palette.hex').write_text('\n'.join(hexcolor(c)[1:] for c in colors) + '\n')
    (REFERENCE / 'palette.gpl').write_text('GIMP Palette\nName: RCG Player Idle v1\nColumns: 8\n# Exact idle colors\n' +
        '\n'.join(f'{c[0]:3} {c[1]:3} {c[2]:3}\t{hexcolor(c)}' for c in colors) + '\n')
    board = Image.new('RGB', (960, 80 + ((len(colors)+7)//8)*52), (36, 39, 43))
    draw = ImageDraw.Draw(board)
    draw.text((16, 14), f'RCG PLAYER / IDLE v1 / {len(colors)} exact colors', fill='white')
    draw.text((16, 37), 'Transparent RGB excluded. No reduction. No additional motion colors or old character colors.', fill='white')
    for i, c in enumerate(colors):
        x, y = 12 + (i % 8)*120, 72 + (i//8)*52
        draw.rectangle((x, y, x+106, y+25), fill=c)
        draw.text((x, y+28), f'{hexcolor(c)}  {hist[c]}px', fill='white')
    board.save(REFERENCE / 'palette.png')
    preview = Image.new('RGBA', (860, 640), (64, 68, 74, 255))
    d = ImageDraw.Draw(preview)
    d.text((16, 12), 'Frozen IDLE / native 1x and nearest-neighbor 2x', fill='white')
    preview.alpha_composite(im, (20, 70))
    preview.alpha_composite(im.resize((im.width*2, im.height*2), Image.Resampling.NEAREST), (320, 50))
    preview.convert('RGB').save(REFERENCE / 'reference-preview.png')
    print(json.dumps({'reference': str(REFERENCE), 'colors': len(colors), 'source_sha256': source_hash}))


def checked_reference():
    profile = read(REFERENCE / 'profile.json')
    if sha(REFERENCE / 'idle.png') != profile['source_sha256']:
        raise ValueError('Frozen reference changed. Restore it or intentionally create a new style version.')
    if sha(ROOT / profile['source']) != profile['source_sha256']:
        raise ValueError('Runtime idle changed. Review the new reference explicitly; no automatic style drift.')
    if sha(str(ROOT / profile['source']) + '.meta') != profile['source_meta_sha256']:
        raise ValueError('Runtime idle import geometry changed; review before using the frozen geometry.')
    animator = (ROOT / 'Assets/_Project/Scripts/Player/CleanerSpriteAnimator.cs').read_text()
    if not re.search(r'idleSprite\s*=\s*walkingFrames\s*!=\s*null\s*\?\s*walkingFrames\[0\]', animator):
        raise ValueError('Runtime idle selection changed. Resolve its actual reference before continuing.')
    match = re.search(r'WalkingResourceRoot\s*=\s*"([^"]+)"', animator)
    expected = 'Assets/_Project/Resources/' + match[1] + '/frame_000.png' if match else ''
    if expected != profile['source']:
        raise ValueError('Runtime walking resource root changed.')
    palette = read(REFERENCE / 'palette.json')
    if sha(REFERENCE / 'materials.json') != profile['materials_sha256']:
        raise ValueError('Frozen material samples changed. Review the reference version explicitly.')
    actual = histogram(Image.open(REFERENCE / 'idle.png'))
    declared = {tuple(c['rgb']): c['count'] for c in palette['colors']}
    if declared != actual or len(palette['colors']) != len(actual) or palette['visible_color_count'] != len(actual):
        raise ValueError('Palette does not exactly match the frozen idle histogram.')
    return profile, palette


def new_job(args):
    profile, palette = checked_reference()
    if not args.action.strip():
        raise ValueError('Action description is required.')
    if not re.fullmatch(r'[\w-]+', args.name):
        raise ValueError('Use a short motion name containing letters, digits, underscores or hyphens.')
    if args.frames < 1 or not math.isfinite(args.duration) or args.duration <= 0:
        raise ValueError('Frame count and duration must be positive.')
    DRAFTS.mkdir(parents=True, exist_ok=True)
    version = 1
    while (DRAFTS / f'{args.name}-v{version:03}').exists():
        version += 1
    job = DRAFTS / f'{args.name}-v{version:03}'
    job.mkdir()
    for folder in ('source', 'raw', 'frames', 'material_masks'):
        (job / folder).mkdir()
    spec = {
        'name': args.name, 'version': version, 'action': args.action.strip(),
        'reference_version': profile['version'], 'reference_sha256': profile['source_sha256'],
        'canvas': profile['combat_canvas'], 'foot_anchor': profile['combat_foot_anchor_top_left'],
        'frame_count': args.frames, 'frame_durations_ms': [args.duration*1000/args.frames]*args.frames,
        'timing_basis': 'draft assumption; preserve existing action timing when replacing a motion',
        'loop': args.loop, 'start_at_idle': True, 'end_at_idle': True,
        'effects': 'separate layers; not included in character RGB whitelist',
        'generation_backend': profile['generation_backend'], 'status': 'brief_created',
        'approval': 'pending', 'game_applied': False,
    }
    write(job / 'motion.json', spec)
    prompt = f'''Use case: identity-preserve
Asset type: RCG player character motion, {args.frames} transparent PNG frames.
Primary request: {args.action.strip()}
Input image 1: frozen idle.png — exact identity, face, clothes, pixel density and shading reference.
Input image 2: reference-preview.png — scale inspection only, never a new style source.
Pose planning: interpret the described action into anticipation, action/contact, follow-through and recovery.
Keep one coherent choreography; draw key poses first and then the in-between poses.
Canvas: {profile['combat_canvas']} pixels per frame; native character scale unchanged.
Standing foot anchor: {profile['combat_foot_anchor_top_left']} from top-left. Source idle placed at [192,168].
Start and finish at the exact placed idle when compatible with this action; record intentional exceptions.
Color palette: use only the {palette['visible_color_count']} exact RGB colors in palette.hex/palette.png.
Preserve material-specific shades from materials.json; no independent per-frame auto exposure or palettes.
Constraints: same face, long brown hair, cream headscarf, olive blouse/skirt, cream apron with two pockets and X stitches,
waist bow and tails, brown boots; preserve arm taper and body proportions. Reuse unchanged pixels when appropriate.
Motion must actually change the described body/tool poses, not translate a fixed full-body cutout or recolor an old motion.
No added props beyond the requested/implied tool. Keep contact, occlusion and anatomy physically coherent.
Transparent background, no labels, no border, no scenery, no shadow plate. Character and requested tools only.
Effects such as dust/water/speed trails belong in separate layers and do not hide character inconsistencies.
Avoid: smooth gradients, blur, antialiasing, new costume, changed face, missing pockets, varying tool scale,
inconsistent pixel sizes, cropped tools, detached hands, old stationary arm remnants, flickering material shading.
Backend note: exact geometry/RGB are a post-generation verification target, not a guarantee of a diffusion prompt.
Save untouched generation outputs in source/ and aligned per-frame PNGs in raw/. Never overwrite the reference.
'''
    (job / 'prompt.txt').write_text(prompt, encoding='utf-8')
    (job / 'brief.md').write_text(f'# {args.name} v{version:03}\n\n동작: {args.action.strip()}\n\n'
        f'기준: idle-v1 / {args.frames}프레임 / 초안 {args.duration:g}초 / 반복 {args.loop}\n\n'
        '기존 동작 교체라면 실제 타이밍을 먼저 확인하고 motion.json에 프레임별 시간을 기록한다. '
        '새 동작은 핵심 자세를 먼저 구성한 뒤 연결 프레임을 만든다. '
        'source에는 생성 원본, raw에는 좌표가 정렬된 원본 PNG, frames에는 팔레트 정규화본을 둔다. '
        '최종 판단에는 대기와의 체형·부위별 색·옷 문양·접지 및 프레임 연속성 육안 검수가 필요하다.\n', encoding='utf-8')
    print(job)


def job_spec(job):
    if job.resolve().is_relative_to(ROOT / 'Assets') or job.resolve().is_relative_to(HERE):
        raise ValueError('Draft processing must stay outside runtime Assets and frozen tooling/reference folders.')
    profile, palette = checked_reference()
    spec = read(job / 'motion.json')
    if spec['reference_sha256'] != profile['source_sha256'] or spec['reference_version'] != profile['version']:
        raise ValueError('Motion belongs to a different reference version.')
    order = playback_order(spec)
    if spec['frame_count'] < 1 or len(spec['frame_durations_ms']) != len(order):
        raise ValueError('Playback order and duration list must agree.')
    if any(not isinstance(v, (float, int)) or not 0 < v < 60000 for v in spec['frame_durations_ms']):
        raise ValueError('Frame durations must be between 0 and 60000 ms.')
    if spec['canvas'] != profile['combat_canvas'] or spec['foot_anchor'] != profile['combat_foot_anchor_top_left']:
        raise ValueError('This profile uses the established combat canvas and anchor. Version geometry changes explicitly.')
    return profile, palette, spec


def playback_order(spec):
    order = spec.get('playback_order', list(range(spec['frame_count'])))
    if not order or any(type(i) is not int or not 0 <= i < spec['frame_count'] for i in order):
        raise ValueError('Playback order must contain valid source frame indexes.')
    if set(order) != set(range(spec['frame_count'])):
        raise ValueError('Every authored source frame must be used by the playback order.')
    return order


def masks_for(job, name, size, materials):
    folder = job / 'material_masks' / name
    result, covered = [], set()
    for path in sorted(folder.glob('*.png')) if folder.exists() else []:
        if path.stem not in materials:
            raise ValueError(f'Unknown material mask: {path.stem}')
        mask = Image.open(path)
        if mask.size != size or mask.mode != 'L' or set(mask.getdata()) - {0, 255}:
            raise ValueError(f'Masks must be binary L-mode PNGs at native canvas size: {path}')
        selected = {i for i, v in enumerate(mask.getdata()) if v}
        if selected & covered:
            raise ValueError(f'Material masks overlap: {path}')
        covered |= selected
        result.append((path.stem, selected))
    return result


def normalize(job):
    _, palette, spec = job_spec(job)
    files = sorted((job / 'raw').glob('*.png'))
    names = [f'frame_{i:03}.png' for i in range(spec['frame_count'])]
    if [p.name for p in files] != names:
        raise ValueError('raw/ must contain exactly the numbered frame_000.png ... sequence.')
    output = job / 'frames'
    if any(output.iterdir()):
        raise ValueError('frames/ is not empty. Create a new job version for a revision.')
    colors = [tuple(c['rgb']) for c in palette['colors']]
    materials = {p['id']: [tuple(c['rgb']) for c in p['colors']] for p in read(REFERENCE / 'materials.json')['parts']}
    prepared, records = [], []
    for path in files:
        im = Image.open(path).convert('RGBA')
        if list(im.size) != spec['canvas']:
            raise ValueError(f'{path.name}: wrong canvas. Align all frames together; never auto-fit each pose.')
        mask_data = masks_for(job, path.stem, im.size, materials)
        data = pixels(im)
        candidates = {i: materials[name] for name, indexes in mask_data for i in indexes}
        cache, changed = {}, 0
        for i, rgba in enumerate(data):
            if not rgba[3]:
                continue
            allowed = candidates.get(i, colors)
            if not allowed:
                raise ValueError('An empty material palette was selected.')
            key = (rgba[:3], tuple(allowed))
            if key not in cache:
                cache[key] = min(allowed, key=lambda c: sum((a-b)**2 for a,b in zip(c, rgba[:3])))
            rgb = cache[key]
            changed += rgb != rgba[:3]
            data[i] = (*rgb, rgba[3])
        im.putdata(data)
        prepared.append((path.name, im))
        records.append({'frame': path.name, 'raw_sha256': sha(path), 'changed_rgb_pixels': changed,
                        'alpha_preserved': True, 'geometry_preserved': True,
                        'material_masks': [name for name, _ in mask_data]})
    for name, im in prepared:
        im.save(output / name)
    write(job / 'normalization.json', {'method': 'deterministic nearest RGB in frozen palette, no dithering',
          'note': 'RGB membership does not prove correct material shading or identity. Alpha is never repaired silently.',
          'frames': records})
    print(f'Normalized {len(prepared)} frames; raw files preserved.')


def idle_on_canvas(profile):
    im = Image.new('RGBA', tuple(profile['combat_canvas']))
    im.alpha_composite(Image.open(REFERENCE / 'idle.png').convert('RGBA'),
                       tuple(profile['idle_placement_on_combat_canvas']))
    return im


def same_visible_rgba(a, b):
    return all(x == y or (x[3] == 0 and y[3] == 0) for x, y in zip(pixels(a), pixels(b)))


def validate(job):
    profile, palette, spec = job_spec(job)
    allowed = {tuple(c['rgb']) for c in palette['colors']}
    material_samples = {p['id']: p for p in read(REFERENCE / 'materials.json')['parts']}
    materials = {name: {tuple(c['rgb']) for c in sample['colors']} for name,sample in material_samples.items()}
    expected = [f'frame_{i:03}.png' for i in range(spec['frame_count'])]
    files = sorted((job / 'frames').glob('*.png'))
    errors, warnings, records = [], [], []
    if [p.name for p in files] != expected:
        errors.append('Frame sequence missing, extra, or incorrectly numbered.')
    idle = idle_on_canvas(profile)
    content_hashes = []
    for path in files:
        im = Image.open(path).convert('RGBA')
        if list(im.size) != spec['canvas']:
            errors.append(f'{path.name}: canvas mismatch')
            continue
        data = pixels(im)
        visible = [p for p in data if p[3]]
        off_palette = sum(p[:3] not in allowed for p in visible)
        partial = sum(p[3] not in (0,255) for p in data)
        bbox = im.getbbox()
        if off_palette or partial or not bbox:
            errors.append(f'{path.name}: palette={off_palette}, partial_alpha={partial}, empty={not bool(bbox)}')
        if bbox and (bbox[0] == 0 or bbox[1] == 0 or bbox[2] == im.width or bbox[3] == im.height):
            errors.append(f'{path.name}: artwork touches canvas edge; verify clipping with a versioned layout change')
        material_results = []
        for name, indexes in masks_for(job, path.stem, im.size, materials):
            selected = [data[i] for i in indexes if data[i][3]]
            bad = sum(p[:3] not in materials[name] for p in selected)
            if bad:
                errors.append(f'{path.name}: {name} has {bad} off-material pixels')
            sample = material_samples[name]
            roles = {tuple(c['rgb']): c['role'] for c in sample['colors']}
            shade_counts = Counter(roles.get(px[:3], 'off_material') for px in selected)
            reference_counts = Counter()
            for c in sample['colors']:
                reference_counts[c['role']] += c['count']
            reference_total = sum(reference_counts.values())
            material_results.append({'material': name, 'checked_pixels': len(selected), 'violations': bad,
                'mean_rgb': [sum(px[k] for px in selected)/len(selected) for k in range(3)] if selected else None,
                'reference_interior_sample_mean_rgb': sample['meanRGB'],
                'shade_role_shares': {role: count/len(selected) for role,count in shade_counts.items()},
                'reference_interior_sample_shade_role_shares': {role: count/reference_total for role,count in reference_counts.items()},
                'interpretation': 'Diagnostic comparison only. Different pose/occlusion can change shade proportions.'})
        if not material_results:
            warnings.append(f'{path.name}: material masks absent; material placement not automatically checked')
        if path.name == expected[playback_order(spec)[0]] and spec.get('start_at_idle') and not same_visible_rgba(im, idle):
            errors.append('First frame differs from exact placed idle; document intentional transition in a new brief.')
        if path.name == expected[playback_order(spec)[-1]] and spec.get('end_at_idle') and not same_visible_rgba(im, idle):
            errors.append('Last frame differs from exact placed idle; document intentional end pose in a new brief.')
        # Ignore irrelevant RGB in fully transparent pixels when detecting repeated pictures.
        canonical = bytes(v for p in data for v in (p if p[3] else (0,0,0,0)))
        content_hashes.append(hashlib.sha256(canonical).hexdigest())
        records.append({'frame': path.name, 'sha256': sha(path), 'visible_pixels': len(visible),
                        'bbox_exclusive': bbox, 'off_palette_pixels': off_palette,
                        'partial_alpha_pixels': partial, 'material_checks': material_results})
    if len(content_hashes) > 1 and len(set(content_hashes)) == 1:
        errors.append('All frames are identical. This is not a completed motion.')
    report = {'technical_checks_passed': not errors, 'errors': errors, 'warnings': warnings,
              'source_frame_count': spec['frame_count'], 'playback_entry_count': len(playback_order(spec)),
              'reference_version': profile['version'], 'reference_sha256': profile['source_sha256'],
              'visual_review': 'required: identity, anatomy, material shading, pixel density, choreography, contact and flicker',
              'approval': spec.get('approval', 'pending'), 'game_applied': spec.get('game_applied', False),
              'frames': records}
    write(job / 'validation.json', report)
    return report


def review(job):
    report = validate(job)
    if not report['technical_checks_passed']:
        raise ValueError('Technical checks failed. Read validation.json; no review exports produced.')
    profile, palette, spec = job_spec(job)
    source_frames = [Image.open(p).convert('RGBA') for p in sorted((job / 'frames').glob('*.png'))]
    frames = [source_frames[i] for i in playback_order(spec)]
    colors = [tuple(c['rgb']) for c in palette['colors']]
    index = {c: i for i,c in enumerate(colors)}
    transparent = len(colors)
    if transparent > 255:
        raise ValueError('Exact GIF preview exceeds 255 visible colors.')
    table = [v for c in colors for v in c] + list(colors[0])*(256-len(colors))
    gif_frames = []
    for im in frames:
        out = Image.new('P', im.size)
        out.putpalette(table)
        out.putdata([index[p[:3]] if p[3] else transparent for p in pixels(im)])
        gif_frames.append(out)
    durations = [max(10, round(ms/10)*10) for ms in spec['frame_durations_ms']]
    save_options = {'save_all': True, 'append_images': gif_frames[1:], 'duration': durations,
                    'transparency': transparent, 'disposal': 2, 'optimize': False}
    if spec['loop']:
        save_options['loop'] = 0
    gif_frames[0].save(job / 'motion.gif', **save_options)
    tiles = [('REFERENCE IDLE', idle_on_canvas(profile))] + [(f'FRAME {i:03}', im) for i,im in enumerate(source_frames)]
    width, height = spec['canvas']
    cols = min(4, len(tiles)); rows = (len(tiles)+cols-1)//cols
    sheet = Image.new('RGBA', (cols*width, rows*(height+28)), (64,68,74,255))
    draw = ImageDraw.Draw(sheet)
    for i,(label,im) in enumerate(tiles):
        x,y = (i%cols)*width, (i//cols)*(height+28)
        draw.text((x+10,y+8), label, fill='white')
        floor = y+28+spec['foot_anchor'][1]
        draw.line((x,floor,x+width-1,floor), fill=(116,124,134,255))
        sheet.alpha_composite(im, (x,y+28))
    sheet.convert('RGB').save(job / 'contact-sheet.png')
    # GIF playback duration may merge identical consecutive frames. Verify all timeline samples.
    with Image.open(job / 'motion.gif') as gif:
        actual, elapsed = [], 0
        for i in range(gif.n_frames):
            gif.seek(i); span = gif.info.get('duration', 0)
            actual.append((elapsed, elapsed+span, gif.convert('RGBA'))); elapsed += span
    if elapsed != sum(durations):
        raise ValueError('GIF total duration changed during export.')
    sample_time = 0
    for im, duration in zip(frames, durations):
        match = next((pic for start,end,pic in actual if start <= sample_time+duration/2 < end), None)
        if match is None or not same_visible_rgba(im, match):
            raise ValueError('GIF round-trip changed visible RGB/alpha or timing; inspect preview before delivery.')
        sample_time += duration
    write(job / 'preview.json', {'gif_visible_rgba_matches_png': True,
          'requested_frame_durations_ms': spec['frame_durations_ms'], 'gif_frame_durations_ms': durations,
          'requested_total_ms': sum(spec['frame_durations_ms']), 'gif_total_ms': elapsed,
          'note': 'GIF has 10ms timing granularity; motion.json preserves original durations. Visual style review remains required.'})
    print(f'Review exported: {job / "motion.gif"}. Visual review and approval remain separate.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='command', required=True)
    commands.add_parser('freeze')
    commands.add_parser('check-reference')
    create = commands.add_parser('new')
    create.add_argument('--name', required=True); create.add_argument('--action', required=True)
    create.add_argument('--frames', type=int, default=12)
    create.add_argument('--duration', type=float, default=1.2)
    create.add_argument('--loop', action='store_true')
    for name in ('normalize', 'validate', 'review'):
        sub = commands.add_parser(name); sub.add_argument('job', type=Path)
    args = parser.parse_args()
    try:
        if args.command == 'freeze': freeze()
        elif args.command == 'check-reference':
            profile, palette = checked_reference()
            print(f'Reference verified: {profile["version"]}, {palette["visible_color_count"]} exact colors.')
        elif args.command == 'new': new_job(args)
        elif args.command == 'normalize': normalize(args.job.resolve())
        elif args.command == 'review': review(args.job.resolve())
        else:
            report = validate(args.job.resolve())
            print(json.dumps({'technical_checks_passed': report['technical_checks_passed'],
                              'errors': report['errors'], 'warnings': len(report['warnings'])}, ensure_ascii=False))
            return 0 if report['technical_checks_passed'] else 1
    except (ValueError, OSError, KeyError, TypeError) as exc:
        print(f'Player pipeline: {exc}', file=sys.stderr)
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main())
