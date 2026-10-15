"""Apply the user's selected 30 icons, preserving Unity metadata and originals.

Run from anywhere with Pillow installed. Refuses to overwrite a prior backup.
"""
from pathlib import Path
from PIL import Image
import hashlib, json, shutil

ROOT=Path(__file__).resolve().parents[1]
PROJECT=ROOT.parents[2]
DESIGN=ROOT.parent
LIVE=PROJECT/'Assets/_Project/Resources/UI/PixelWorkshop'
BASE=DESIGN/'ui-icons-2026-10-15-v3'
CHEVRON=DESIGN/'ui-upgrade-chevron-2026-10-15'
BACKUP=PROJECT/'Trash/ui-icons-before-2026-10-15'

def sha(path):return hashlib.sha256(path.read_bytes()).hexdigest()

def main():
    catalog=json.loads((BASE/'manifest.json').read_text())['icons']
    approval=json.loads((CHEVRON/'review-state.json').read_text())
    assert approval['gold']['status']=='approved'
    assert sha(PROJECT/approval['gold']['file'])==approval['gold']['sha256']
    protected={str(f.relative_to(PROJECT)):sha(f) for f in LIVE.glob('*') if f.is_file()}
    selected=[]
    for item in catalog:
        source=CHEVRON/'png/px-upgrade.png' if item['id']=='upgrade' else BASE/item['file']
        target=PROJECT/item['original'];meta=Path(str(target)+'.meta')
        assert target.exists() and meta.exists()
        assert Image.open(source).size==Image.open(target).size==tuple(item['size'])
        if item['id']!='upgrade':assert sha(source)==item['sha256']
        else:assert sha(source)==approval['upgrade']['sha256']
        selected.append(dict(id=item['id'],label=item['label'],source=str(source.relative_to(PROJECT)),
                             target=item['original'],size=item['size'],before=sha(target),
                             after=sha(source),meta_sha256=sha(meta)))
    assert len(selected)==30 and not any(i['id'] in ('skill','sweep','wipe','spray') for i in selected)
    if BACKUP.exists():raise RuntimeError('Backup already exists; use application.json to inspect or restore instead of overwriting it.')
    BACKUP.mkdir(parents=True)
    for item in selected:
        target=PROJECT/item['target']
        shutil.copy2(target,BACKUP/target.name)
        shutil.copy2(str(target)+'.meta',BACKUP/(target.name+'.meta'))
    for item in selected:shutil.copyfile(PROJECT/item['source'],PROJECT/item['target'])
    for item in selected:
        target=PROJECT/item['target'];assert sha(target)==item['after']
        assert sha(Path(str(target)+'.meta'))==item['meta_sha256']
        assert sha(BACKUP/target.name)==item['before']
    allowed={item['target'] for item in selected}
    for path,before in protected.items():
        if path not in allowed:assert sha(PROJECT/path)==before,path
    result=dict(applied=True,date='2026-10-15',backup=str(BACKUP.relative_to(PROJECT)),
                selection='v3 common icons and badges; approved v3 gold; latest double-chevron upgrade',
                unchanged='All existing .meta GUIDs, skill artwork, UI frame sprites, source code, scenes and data',icons=selected)
    (ROOT/'application.json').write_text(json.dumps(result,ensure_ascii=False,indent=2))
    (BACKUP/'backup-manifest.json').write_text(json.dumps(result,ensure_ascii=False,indent=2))
    approval['upgrade']['status']='approved';approval['applied']=True
    approval['application_manifest']=str((ROOT/'application.json').relative_to(PROJECT))
    (CHEVRON/'review-state.json').write_text(json.dumps(approval,ensure_ascii=False,indent=2))
    print(f'Applied {len(selected)} icons; all metadata and excluded sprites preserved. Backup: {BACKUP}')

if __name__=='__main__':main()
