const fs = require('fs'), path = require('path'), crypto = require('crypto');
const root = path.resolve(__dirname, '../..');
const draft = path.join(root, '청소부_애니메이션_참고자료/임시/기본공격/작은먼지쓸기-v3');
const source = fs.existsSync(draft) ? draft : path.join(root, '청소부_애니메이션_참고자료/확정/모션/기본공격/source');
const motionRoot = 'Assets/_Project/Resources/Characters/FormalCleaner/basicAttack';
const effectRoot = 'Assets/_Project/Art/Effects/Skills/BasicSweepDust';
const motionAsset = 'Assets/_Project/Data/SkillMotions/Formal_BasicAttack.asset';
const effectAsset = 'Assets/_Project/Resources/CombatAnimations/BasicSweepDust.asset';
const guid = value => crypto.createHash('md5').update('basic-floor-sweep-v3:' + value).digest('hex');
function write(file, content) { fs.mkdirSync(path.dirname(path.join(root,file)), {recursive:true}); fs.writeFileSync(path.join(root,file),content); }
function directory(dir) {
  fs.mkdirSync(path.join(root,dir),{recursive:true});
  if (!fs.existsSync(path.join(root,dir+'.meta'))) write(dir+'.meta',`fileFormatVersion: 2\nguid: ${guid(dir)}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
}
const template = fs.readFileSync(path.join(root,'Assets/_Project/Resources/Characters/FormalCleaner/skills/Sweep/frame_000.png.meta'),'utf8');
directory(motionRoot); directory(effectRoot); directory('Assets/_Project/Resources/CombatAnimations');
for (const [folder, sourceFolder] of [[motionRoot,'frames'],[effectRoot,'dust']]) for(let i=0;i<8;i++) {
  const file=folder+`/frame_${String(i).padStart(3,'0')}.png`;
  fs.copyFileSync(path.join(source,sourceFolder,path.basename(file)),path.join(root,file));
  if (!fs.existsSync(path.join(root,file+'.meta'))) write(file+'.meta',template.replace(/^guid: .*$/m,'guid: '+guid(file)));
}
function asset(file, headerSource, name, frameRoot, extra) {
  const header=fs.readFileSync(path.join(root,headerSource),'utf8').split('  frames:\n')[0].replace(/m_Name: .*/, 'm_Name: '+name);
  write(file,header+'  frames:\n'+Array.from({length:8},(_,i)=>`  - {fileID: 21300000, guid: ${guid(frameRoot+`/frame_${String(i).padStart(3,'0')}.png`)}, type: 3}`).join('\n')+'\n  frameDurations:\n'+Array(8).fill('  - 0.18').join('\n')+'\n'+extra);
  if(!fs.existsSync(path.join(root,file+'.meta'))) write(file+'.meta',`fileFormatVersion: 2\nguid: ${guid(file)}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
}
asset(motionAsset,'Assets/_Project/Data/SkillMotions/Formal_Spray.asset','Formal_BasicAttack',motionRoot,'');
asset(effectAsset,'Assets/_Project/Data/SkillEffects/Wipe_PaleDown.asset','BasicSweepDust',effectRoot,'  startProgress: 0\n  endProgress: 1\n  anchor: 0\n  positionOffset: {x: 0, y: 0.5, z: -0.05}\n  scale: 1\n  horizontalScale: 1\n  rotationDegrees: 0\n  sortingOrder: 11\n');
console.log('Imported eight base motion poses and eight separate small-dust frames.');
