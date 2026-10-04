const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');
const crypto = require('crypto');
const sharp = require('sharp');
const root = path.resolve(__dirname, '../..');
const archive = path.join(root, '청소부_애니메이션_참고자료/확정');
const yamlReader = 's=File.read(ARGV[0]); s=s.lines.reject{|l| l.start_with?("%", "---")}.join; puts JSON.generate(YAML.safe_load(s))';
function readAsset(file) {
  return JSON.parse(execFileSync('ruby', ['-ryaml', '-rjson', '-e', yamlReader, file], { encoding: 'utf8' })).MonoBehaviour;
}
function copy(file, dest) {
  fs.copyFileSync(file, dest);
  if (!fs.readFileSync(file).equals(fs.readFileSync(dest))) throw Error('Archive copy mismatch: ' + file);
}
async function save(kind, name, folder, asset, fps) {
  const target = path.join(archive, kind, name);
  fs.mkdirSync(path.join(target, 'frames'), { recursive: true });
  const files = fs.readdirSync(folder).filter(file => /^frame_\d+\.png$/.test(file)).sort();
  const byGuid = new Map();
  const hashes = {};
  for (const file of files) {
    copy(path.join(folder, file), path.join(target, 'frames', file));
    const meta = path.join(folder, file + '.meta');
    if (fs.existsSync(meta)) {
      copy(meta, path.join(target, 'frames', file + '.meta'));
      byGuid.set(fs.readFileSync(meta, 'utf8').match(/^guid: ([a-f0-9]+)$/m)[1], file);
    }
    hashes[file] = crypto.createHash('sha256').update(fs.readFileSync(path.join(folder, file))).digest('hex');
  }
  const settings = asset ? readAsset(asset) : { frameDurations: files.map(() => 1 / fps) };
  const sequence = asset ? settings.frames.map(frame => byGuid.get(frame.guid)) : files;
  if (sequence.some(file => !file)) throw Error('Missing frame in ' + name);
  if (asset) copy(asset, path.join(target, path.basename(asset)));
  const m = await sharp(path.join(folder, files[0])).metadata();
  const raw = [], rects = [], sheetWidth = (m.width + 128) * 4;
  const sheetHeight = (m.height + 64) * Math.ceil(files.length / 4);
  const canvas = Buffer.alloc(sheetWidth * sheetHeight * 4);
  for (let i = 0; i < files.length; i++) {
    const pixels = await sharp(path.join(folder, files[i])).ensureAlpha().raw().toBuffer();
    const x = i % 4 * (m.width + 128) + 64, y = Math.floor(i / 4) * (m.height + 64) + 32;
    for (let row = 0; row < m.height; row++) pixels.copy(canvas, ((y + row) * sheetWidth + x) * 4, row * m.width * 4, (row + 1) * m.width * 4);
    rects.push({ file: files[i], x, y, width: m.width, height: m.height });
  }
  for (const file of sequence) raw.push(await sharp({ create: { width: m.width, height: m.height, channels: 3, background: '#30353b' } }).composite([{ input: path.join(folder, file) }]).removeAlpha().raw().toBuffer());
  await sharp(canvas, { raw: { width: sheetWidth, height: sheetHeight, channels: 4 } }).png().toFile(path.join(target, 'sheet.png'));
  await sharp(Buffer.concat(raw), { raw: { width: m.width, height: m.height * sequence.length, channels: 3, pageHeight: m.height } }).gif({ loop: 0, delay: settings.frameDurations.map(t => Math.round(t * 1000)), effort: 7 }).toFile(path.join(target, 'preview.gif'));
  fs.writeFileSync(path.join(target, 'manifest.json'), JSON.stringify({ runtimeFolder: path.relative(root, folder), sequence, settings, frames: rects, sha256: hashes }, null, 2));
  console.log(`${kind}/${name}: ${files.length} unique frames, ${sequence.length} playback entries`);
}
async function main() {
  const character = path.join(root, 'Assets/_Project/Resources/Characters/FormalCleaner');
  for (const [name, folder, fps] of [['걷기', 'walk', 8], ['달리기', 'run', 12]]) await save('모션', name, path.join(character, folder), null, fps);
  await save('모션', '기본공격', path.join(character, 'basicAttack'), path.join(root, 'Assets/_Project/Data/SkillMotions/Formal_BasicAttack.asset'));
  for (const [name, family] of [['쓸기', 'Sweep'], ['닦기', 'Wipe'], ['쏘기', 'Spray']]) await save('모션', name, path.join(character, 'skills', family), path.join(root, `Assets/_Project/Data/SkillMotions/Formal_${family}.asset`));
  for (const [name, folder, asset] of [['쓸기', 'SweepDustWave', 'Sweep_DustWave'], ['닦기', 'WipePaleDown', 'Wipe_PaleDown'], ['쏘기', 'SprayWaterColumn', 'Spray_WaterColumn']]) await save('이펙트', name, path.join(root, 'Assets/_Project/Art/Effects/Skills', folder), path.join(root, 'Assets/_Project/Data/SkillEffects', asset + '.asset'));
  await save('이펙트', '기본공격', path.join(root, 'Assets/_Project/Art/Effects/Skills/BasicSweepDust'), path.join(root, 'Assets/_Project/Resources/CombatAnimations/BasicSweepDust.asset'));
}
main().catch(error => { console.error(error); process.exitCode = 1; });
