const fs = require('fs'), path = require('path');
const root = path.resolve(__dirname, '../..');
const archive = path.join(root, '청소부_애니메이션_참고자료/확정');
const profiles = [
  { name:'걷기', id:'locomotion.walk', instruction:'기존 8프레임 걷기 보폭과 순서를 유지한다. 새 의상과 얼굴만 바꾼다.', effect:null, locomotion:true },
  { name:'달리기', id:'locomotion.run', instruction:'기존 8프레임 달리기의 발 착지, 팔과 빗자루 자세, 보폭을 유지한다.', effect:null, locomotion:true },
  { name:'기본공격', id:'attack.floor_sweep', instruction:'허리를 숙이거나 앞으로 이동하지 않는다. 발과 상체는 제자리, 빗자루 머리는 바닥에 붙여 짧게 오른쪽으로 쓸었다 왼쪽으로 복귀한다.', effect:'기본공격', order:[0,1,2,3,3,2,1,0] },
  { name:'쓸기', id:'skill.sweep', instruction:'확정 12프레임의 낮은 준비, 빗자루 올려치기 원호, 마무리 궤적을 그대로 따른다. 기본 공격의 바닥 쓸기와 혼동하지 않는다. 승인된 잔상만 유지한다.', effect:'쓸기' },
  { name:'닦기', id:'skill.wipe', instruction:'확정된 걸레 준비와 머리 위 유지, 빠른 하강, 회복 자세를 그대로 따른다. 구버전 위아래 반복 닦기로 바꾸지 않는다. 14개 재생 항목과 반복 포즈를 유지한다.', effect:'닦기' },
  { name:'쏘기', id:'skill.spray', instruction:'허리에서 분무기를 꺼내 앞으로 겨냥하고 발사한 뒤 내린다. 확정 13개 항목의 순서와 손의 높이를 유지한다. 캐릭터 프레임에 물줄기를 그리지 않는다.', effect:'쏘기' }
];
function phase(profile,i,n) {
  if(profile.name==='기본공격')return i<4?'sweep_right':'return_left';
  if(profile.locomotion)return 'match_canonical_locomotion_pose';
  return 'match_canonical_pose_' + (i+1) + '_of_' + n;
}
const registry = [];
for(const profile of profiles) {
  const folder=path.join(archive,'모션',profile.name);
  const m=JSON.parse(fs.readFileSync(path.join(folder,'manifest.json')));
  const canvas=profile.locomotion?[256,288]:[640,512];
  const feet=profile.locomotion?[128,262]:[320,430];
  const pivot=profile.locomotion?[128,26+23/48*224]:[320,82+23/48*224];
  let elapsed=0;
  const frames=m.sequence.map((file,i)=>{
    const duration=m.settings.frameDurations[i];
    const result={playbackFrame:i+1,referenceFile:'frames/'+file,startSeconds:Number(elapsed.toFixed(4)),durationSeconds:duration,phase:phase(profile,i,m.sequence.length)};
    if(profile.order)result.keyPoseIndex=profile.order[i];
    elapsed+=duration;
    return result;
  });
  const contract={schemaVersion:1,animationId:profile.id,canonicalAppearance:'FormalCleaner',status:'approved',coordinateConvention:{imageOrigin:'top-left',x:'right',y:'down',facing:'right',canvasPixels:canvas,feetPixelAnchor:feet,spritePivotPixelsFromBottomLeft:pivot,pixelsPerUnit:224,worldFootBaseline:-23/48},reference:{sheet:'sheet.png',gif:'preview.gif',manifest:'manifest.json',frameHashes:'manifest.json/sha256'},choreography:{instruction:profile.instruction,frameCount:frames.length,authoringDurationSeconds:Number(elapsed.toFixed(4)),frames},retargeting:{replaceOnly:['face','hair','costume','accessories','character colors'],preserve:['pose order','hand grips','tool direction and tip path','feet baseline','canvas and pivot','phase durations','character scale relative to tool','effect trigger window'],readEveryReferenceFrameBeforeDrawing:true,keepBodyPlanted:profile.name==='기본공격',doNotInventNewMotion:true,renderCharacterAndEffectSeparately:true,realSkeletalRigAvailable:false},effect:profile.effect?{sharedArchive:'../../이펙트/'+profile.effect,contractFile:'../../이펙트/'+profile.effect+'/이펙트규격.json',reuseExactExistingFrames:true,doNotRegenerateForAppearanceChange:true}:null,runtimeTiming:profile.name==='기본공격'?{sampleByNormalizedAttackCycle:true,previewDurationSeconds:1.44,actualDuration:'existing attack speed interval',damageProgress:2/3}:profile.locomotion?{framesPerSecond:profile.name==='걷기'?8:12}:{sampleByNormalizedSkillProgress:true,minimumPlaybackMultiplier:1.15,recoverySeconds:.25}};
  fs.writeFileSync(path.join(folder,'동작규격.json'),JSON.stringify(contract,null,2));
  const rows=frames.map(f=>`| ${f.playbackFrame} | ${f.referenceFile} | ${f.startSeconds.toFixed(2)} | ${f.durationSeconds.toFixed(2)} | ${f.phase} |`).join('\n');
  fs.writeFileSync(path.join(folder,'프레임별동작표.md'),`# ${profile.name} 외형 교체 기준\n\n${profile.instruction}\n\n외형만 바꾸고 원본 프레임의 자세와 궤적을 유지한다. 먼저 preview.gif와 각 PNG를 직접 확인한다.\n그림에는 실제 본/관절 리그가 없으므로 존재하지 않는 관절 좌표를 추정값으로 확정하지 않는다.\n\n- 캔버스: ${canvas.join('x')}\n- 발 기준점: 이미지 좌상단 기준 (${feet.join(', ')})\n- 정식 재생 규격: 동작규격.json\n- 이펙트: ${profile.effect?'확정/이펙트/'+profile.effect+'의 기존 파일 재사용':'없음'}\n\n| 재생 프레임 | 기준 PNG | 시작 초 | 유지 초 | 단계 |\n| --- | --- | --- | --- | --- |\n${rows}\n`);
  if(profile.effect) {
    const effectFolder=path.join(archive,'이펙트',profile.effect);
    const effectManifest=JSON.parse(fs.readFileSync(path.join(effectFolder,'manifest.json')));
    fs.writeFileSync(path.join(effectFolder,'이펙트규격.json'),JSON.stringify({schemaVersion:1,effectId:profile.id+'.effect',sharedAcrossAppearances:true,regenerateOnReskin:false,characterMotionContract:'../../모션/'+profile.name+'/동작규격.json',settings:effectManifest.settings,sequence:effectManifest.sequence,frameHashes:effectManifest.sha256,sampling:'normalized action progress; same clock as character motion',separateFromCharacterPixels:true},null,2));
  }
  registry.push({animationId:profile.id,motionContract:'모션/'+profile.name+'/동작규격.json',effectContract:profile.effect?'이펙트/'+profile.effect+'/이펙트규격.json':null});
}
fs.writeFileSync(path.join(archive,'재사용_목록.json'),JSON.stringify({schemaVersion:1,entries:registry},null,2));
console.log('Wrote six motion contracts, four shared effect contracts and reusable animation index.');
