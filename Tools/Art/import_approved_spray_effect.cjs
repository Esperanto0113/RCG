const fs = require('fs');
const path = require('path');
const crypto = require('crypto');
const root = path.resolve(__dirname, '../..');
const draft = path.join(root, '청소부_애니메이션_참고자료/임시/쏘기/물기둥-v2');
const source = fs.existsSync(draft) ? draft : path.join(root, '청소부_애니메이션_참고자료/확정/이펙트/쏘기/source');
const folder = 'Assets/_Project/Art/Effects/Skills/SprayWaterColumn';
const assetPath = 'Assets/_Project/Data/SkillEffects/Spray_WaterColumn.asset';
const guid = value => crypto.createHash('md5').update('approved-water-column-v2:' + value).digest('hex');
const manifest = JSON.parse(fs.readFileSync(path.join(source, 'manifest.json')));
const template = fs.readFileSync(path.join(root, 'Assets/_Project/Art/Effects/Skills/WipePaleDown/frame_000.png.meta'), 'utf8');
fs.mkdirSync(path.join(root, folder), { recursive: true });
for (const frame of manifest.frames) {
  const file = folder + '/' + frame.file;
  fs.copyFileSync(path.join(source, 'frames', frame.file), path.join(root, file));
  if (!fs.existsSync(path.join(root, file + '.meta'))) {
    fs.writeFileSync(path.join(root, file + '.meta'), template.replace(/^guid: .*$/m, 'guid: ' + guid(file))
      .replace(/spritePivot: \{[^}]+\}/, 'spritePivot: {x: 0.10714286, y: 0.5}')
      .replace(/spritePixelsToUnits: \d+/, 'spritePixelsToUnits: 128'));
  }
}
if (!fs.existsSync(path.join(root, folder + '.meta'))) fs.writeFileSync(path.join(root, folder + '.meta'), `fileFormatVersion: 2\nguid: ${guid(folder)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
const header = fs.readFileSync(path.join(root, 'Assets/_Project/Data/SkillEffects/Wipe_PaleDown.asset'), 'utf8').split('  frames:\n')[0].replace('m_Name: Wipe_PaleDown', 'm_Name: Spray_WaterColumn');
const frames = manifest.frames.map(frame => {
  const meta = fs.readFileSync(path.join(root, folder, frame.file + '.meta'), 'utf8');
  return '  - {fileID: 21300000, guid: ' + meta.match(/^guid: ([a-f0-9]+)$/m)[1] + ', type: 3}';
});
fs.writeFileSync(path.join(root, assetPath), header + '  frames:\n' + frames.join('\n') + '\n  frameDurations:\n' + manifest.frames.map(frame => '  - ' + frame.durationMs / 1000).join('\n') + '\n  startProgress: 0.24\n  endProgress: 0.54\n  anchor: 0\n  positionOffset: {x: 0.36, y: 0.695, z: -0.15}\n  scale: 0.7\n  horizontalScale: 0.85714286\n  rotationDegrees: 0\n  sortingOrder: 100\n');
if (!fs.existsSync(path.join(root, assetPath + '.meta'))) fs.writeFileSync(path.join(root, assetPath + '.meta'), `fileFormatVersion: 2\nguid: ${guid(assetPath)}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
console.log('Imported ' + manifest.frames.length + ' water-column frames; asset GUID: ' + guid(assetPath));
