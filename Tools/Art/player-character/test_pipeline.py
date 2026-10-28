"""Behavioral checks using isolated synthetic fixtures; never generates new character artwork."""
import argparse
from contextlib import redirect_stdout
import importlib.util
import io
import json
from pathlib import Path
import shutil
import tempfile
import unittest
from unittest.mock import patch

from PIL import Image

spec = importlib.util.spec_from_file_location('player_pipeline', Path(__file__).with_name('pipeline.py'))
p = importlib.util.module_from_spec(spec)
spec.loader.exec_module(p)


class PipelineTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory(prefix='rcg-player-tests-')
        self.base = Path(self.tmp.name)
        self.drafts_patch = patch.object(p, 'DRAFTS', self.base / 'drafts')
        self.drafts_patch.start()
        self.addCleanup(self.drafts_patch.stop)
        self.addCleanup(self.tmp.cleanup)
        self.profile, self.palette = p.checked_reference()
        self.idle = p.idle_on_canvas(self.profile)

    def make_job(self, frames=1):
        args = argparse.Namespace(name='test-motion', action='검증용 fixture, 새 동작 제작 아님',
                                  frames=frames, duration=.3, loop=True)
        with redirect_stdout(io.StringIO()) as captured:
            p.new_job(args)
        return Path(captured.getvalue().strip())

    def put_frames(self, job, images, raw=False):
        for i, im in enumerate(images):
            im.save(job / ('raw' if raw else 'frames') / f'frame_{i:03}.png')

    def first_visible(self, im):
        return next((x,y) for y in range(im.height) for x in range(im.width) if im.getpixel((x,y))[3])

    def different(self):
        im = self.idle.copy()
        xy = self.first_visible(im)
        old = im.getpixel(xy)
        rgb = next(tuple(c['rgb']) for c in self.palette['colors'] if tuple(c['rgb']) != old[:3])
        im.putpixel(xy, (*rgb,255))
        return im

    def test_idle_only_palette_and_original_bytes(self):
        original = p.ROOT / self.profile['source']
        self.assertEqual(original.read_bytes(), (p.REFERENCE / 'idle.png').read_bytes())
        self.assertEqual(len(self.palette['colors']), 127)
        self.assertEqual(sum(c['count'] for c in self.palette['colors']), 16741)
        allowed = {tuple(c['rgb']) for c in self.palette['colors']}
        for part in p.read(p.REFERENCE / 'materials.json')['parts']:
            self.assertTrue(all(tuple(c['rgb']) in allowed for c in part['colors']))

    def test_new_jobs_keep_action_and_increment_versions(self):
        a,b = self.make_job(12),self.make_job(12)
        self.assertNotEqual(a,b)
        data = p.read(b / 'motion.json')
        self.assertEqual(data['frame_count'],12)
        self.assertEqual(len(data['frame_durations_ms']),12)
        self.assertEqual(data['action'],'검증용 fixture, 새 동작 제작 아님')
        self.assertIn('127 exact RGB', (b / 'prompt.txt').read_text())

    def test_reference_tamper_fails_without_touching_runtime(self):
        copy = self.base / 'copy'
        shutil.copytree(p.REFERENCE,copy)
        (copy / 'idle.png').write_bytes(b'changed')
        with patch.object(p,'REFERENCE',copy), self.assertRaisesRegex(ValueError,'Frozen reference changed'):
            p.checked_reference()

    def test_material_tamper_is_detected(self):
        copy = self.base / 'copy'
        shutil.copytree(p.REFERENCE,copy)
        (copy / 'materials.json').write_text('{}')
        with patch.object(p,'REFERENCE',copy), self.assertRaisesRegex(ValueError,'material samples changed'):
            p.checked_reference()

    def test_normalize_preserves_alpha_geometry_and_raw(self):
        job = self.make_job()
        im = self.idle.copy(); xy = self.first_visible(im)
        im.putpixel(xy,(0,255,0,127))
        self.put_frames(job,[im],raw=True)
        original_hash = p.sha(job / 'raw/frame_000.png')
        with redirect_stdout(io.StringIO()): p.normalize(job)
        out = Image.open(job / 'frames/frame_000.png').convert('RGBA')
        self.assertEqual(im.size,out.size)
        self.assertEqual(im.getchannel('A').tobytes(),out.getchannel('A').tobytes())
        self.assertEqual(original_hash,p.sha(job / 'raw/frame_000.png'))
        self.assertTrue(set(p.histogram(out)) <= {tuple(c['rgb']) for c in self.palette['colors']})
        self.assertFalse(p.validate(job)['technical_checks_passed'])
        with self.assertRaisesRegex(ValueError,'not empty'): p.normalize(job)

    def test_invalid_sequence_canvas_empty_and_color_rejected(self):
        job = self.make_job(2)
        self.put_frames(job,[self.idle])
        self.assertFalse(p.validate(job)['technical_checks_passed'])
        self.put_frames(job,[Image.new('RGBA',(640,512)),Image.new('RGBA',(2,2))])
        self.assertFalse(p.validate(job)['technical_checks_passed'])
        im = self.idle.copy(); im.putpixel(self.first_visible(im),(0,255,0,255))
        self.put_frames(job,[im,self.idle])
        result = p.validate(job)
        self.assertEqual(result['frames'][0]['off_palette_pixels'],1)
        self.assertFalse(result['technical_checks_passed'])

    def test_identical_fake_motion_and_endpoint_jump_rejected(self):
        job = self.make_job(3)
        self.put_frames(job,[self.idle]*3)
        self.assertIn('All frames are identical. This is not a completed motion.',p.validate(job)['errors'])
        self.put_frames(job,[self.different(),self.different(),self.idle])
        self.assertTrue(any('First frame differs' in e for e in p.validate(job)['errors']))

    def test_exact_gif_round_trip_and_material_unknown_status(self):
        job = self.make_job(3)
        self.put_frames(job,[self.idle,self.different(),self.idle])
        motion = p.read(job / 'motion.json'); motion['frame_durations_ms'] = [83,117,90]
        p.write(job / 'motion.json',motion)
        with redirect_stdout(io.StringIO()): p.review(job)
        result = p.read(job / 'preview.json')
        self.assertTrue(result['gif_visible_rgba_matches_png'])
        self.assertEqual(result['gif_frame_durations_ms'],[80,120,90])
        self.assertEqual(result['gif_total_ms'],290)
        validation = p.read(job / 'validation.json')
        self.assertTrue(validation['technical_checks_passed'])
        self.assertEqual(len(validation['warnings']),3)
        self.assertIn('required',validation['visual_review'])
        self.assertEqual(validation['approval'],'pending')

    def test_material_mask_projection_and_overlap_rejection(self):
        job = self.make_job()
        self.put_frames(job,[self.idle],raw=True)
        motion = p.read(job / 'motion.json'); motion.update(start_at_idle=False,end_at_idle=False)
        p.write(job / 'motion.json',motion)
        folder = job / 'material_masks/frame_000'; folder.mkdir()
        xy = self.first_visible(self.idle)
        mask = Image.new('L',self.idle.size); mask.putpixel(xy,255); mask.save(folder / 'skin_face.png')
        with redirect_stdout(io.StringIO()): p.normalize(job)
        result = p.validate(job)
        self.assertTrue(result['technical_checks_passed'])
        self.assertEqual(result['frames'][0]['material_checks'][0]['checked_pixels'],1)
        mask.save(folder / 'hair.png')
        with self.assertRaisesRegex(ValueError,'overlap'): p.validate(job)

    def test_runtime_location_cannot_be_a_draft(self):
        with self.assertRaisesRegex(ValueError,'outside runtime Assets'):
            p.job_spec(p.ROOT / 'Assets')


if __name__ == '__main__':
    unittest.main()
