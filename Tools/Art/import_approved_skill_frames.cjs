// Pack the approved review poses without redrawing them. Run with NODE_PATH pointing to sharp.
const fs = require('fs'), path = require('path'), crypto = require('crypto');
const sharp = require('sharp');
const root = path.resolve(__dirname, '../..');
const drafts = path.join(root, '청소부_애니메이션_참고자료/임시');
const art = 'Assets/_Project/Resources/Characters/FormalCleaner/skills';
const guid = value => crypto.createHash('md5').update('approved-skills-v1:' + value).digest('hex');
const template = fs.readFileSync(path.join(root, 'Assets/_Project/Resources/Characters/FormalCleaner/walk/frame_000.png.meta'), 'utf8');
function write(relative, content) {
  const file = path.join(root, relative); fs.mkdirSync(path.dirname(file), {recursive:true}); fs.writeFileSync(file, content);
}
function meta(relative) {
  write(relative + '.meta', template.replace(/^guid: .*$/m, 'guid: ' + guid(relative))
    .replace('spritePivot: {x: 0.5, y: 0.46296296}', 'spritePivot: {x: 0.5, y: 0.36979167}')
    .replace(/maxTextureSize: 512/g, 'maxTextureSize: 1024'));
}
const configs = [
 {name:'Sweep', folder:'쓸기', files:Array.from({length:12},(_,i)=>`aligned-12-frame-${String(i+1).padStart(2,'0')}.png`), scale:.82,x:350,y:470,order:[0,1,2,3,4,5,6,7,8,9,10,11],ms:[150,80,50,50,60,70,80,90,80,70,70,180]},
 {name:'Wipe',prepared:'../output/cleaner-motions/wipe-overhead-v2',files:Array.from({length:12},(_,i)=>`frame_${String(i).padStart(3,'0')}.png`),order:[5,4,6,7,0,1,8,9,2,3,10,4,11,5],ms:[60,60,60,80,250,30,20,30,90,90,80,100,90,140]},
 {name:'Spray',folder:'뿌리기',files:Array.from({length:10},(_,i)=>`v2-aligned-pose-${String(i+1).padStart(2,'0')}.png`),scale:.61,x:210,y:400,order:[0,6,1,7,2,3,7,1,8,4,0,9,5],ms:[120,70,60,60,150,90,60,60,70,70,60,90,350]}
];
function asset(name, script, frames, ms, extra='') {
 return `%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!114 &11400000\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n  m_GameObject: {fileID: 0}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {fileID: 11500000, guid: ${script}, type: 3}\n  m_Name: ${name}\n  m_EditorClassIdentifier: \n  frames:\n${frames.map(f=>`  - {fileID: 21300000, guid: ${guid(f)}, type: 3}`).join('\n')}\n  frameDurations:\n${ms.map(t=>'  - '+t/1000).join('\n')}\n${extra}`;
}
function saveAsset(relative, content) {
 write(relative,content); write(relative+'.meta',`fileFormatVersion: 2\nguid: ${guid(relative)}\nNativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n`);
}
(async()=>{
 if (process.argv.includes('--effect-only')) throw new Error('This tool imports character motions only. Import approved effects separately.');
 const wipeOnly = process.argv.includes('--wipe-only');
 for(const cfg of configs.filter(c=>!wipeOnly || c.name==='Wipe')) {
  const frames=[];
  for(let i=0;i<cfg.files.length;i++) {
   if(cfg.prepared) {
    const relative=`${art}/${cfg.name}/frame_${String(i).padStart(3,'0')}.png`;
    write(relative,fs.readFileSync(path.join(root,cfg.prepared,cfg.files[i])));meta(relative);frames.push(relative);
    continue;
   }
   const {data,info}=await sharp(path.join(drafts,cfg.folder,cfg.files[i])).ensureAlpha().raw().toBuffer({resolveWithObject:true});
   // The review sheets use a cool neutral matte; all approved character/trail colors are warm.
   for(let p=0;p<data.length;p+=4) {
    const [r,g,b]=data.subarray(p,p+3);
    if(b>=r && b>=g && b<110 && b-r<40) data[p+3]=0;
   }
   const resized=await sharp(data,{raw:{width:info.width,height:info.height,channels:4}}).resize({width:Math.round(info.width*cfg.scale),kernel:'nearest'}).raw().toBuffer({resolveWithObject:true});
   const out=Buffer.alloc(640*512*4),dx=Math.round(320-cfg.x*cfg.scale),dy=Math.round(430-cfg.y*cfg.scale);
   for(let y=0;y<resized.info.height;y++) for(let x=0;x<resized.info.width;x++) {
    const xx=x+dx,yy=y+dy;if(xx<0||xx>=640||yy<0||yy>=512)continue;
    resized.data.copy(out,(yy*640+xx)*4,(y*resized.info.width+x)*4,(y*resized.info.width+x)*4+4);
   }
   const relative=`${art}/${cfg.name}/frame_${String(i).padStart(3,'0')}.png`;
   write(relative,await sharp(out,{raw:{width:640,height:512,channels:4}}).png().toBuffer());meta(relative);frames.push(relative);
  }
  saveAsset(`Assets/_Project/Data/SkillMotions/Formal_${cfg.name}.asset`,asset('Formal_'+cfg.name,'a24e6a21b3ff5897aaaf62a493af56a9',cfg.order.map(i=>frames[i]),cfg.ms));
 }
 for(const file of fs.readdirSync(path.join(root,'Assets/_Project/Data/Skills'))) {
  if(!file.endsWith('.asset'))continue;
  const relative='Assets/_Project/Data/Skills/'+file;let text=fs.readFileSync(path.join(root,relative),'utf8');
  const family=configs.find(c=>file.startsWith(c.name+'_'));if(!family || !/actionDuration: [0-9.]+/.test(text))continue;
  if(wipeOnly && family.name!=='Wipe')continue;
  text=text.replace(/  motion: .*\n/,`  motion: {fileID: 11400000, guid: ${guid(`Assets/_Project/Data/SkillMotions/Formal_${family.name}.asset`)}, type: 2}\n`);
  write(relative,text);
 }
 console.log(wipeOnly ? 'Packed Wipe overhead motion: 12 poses / 14 playback entries; existing effect bindings retained.' : 'Packed 34 character poses and bound motions; existing effect bindings retained.');
})();
