"""Inspect generated originals without altering image pixels. Requires Pillow."""
from pathlib import Path
from PIL import Image
import json,hashlib,sys
root=Path(__file__).resolve().parents[2]
manifest=root/'Docs/Design/chapter-original-art/manifest.json'
data=json.loads(manifest.read_text())
partial='--partial' in sys.argv
errors=[]; seen={}; results=[]
for job in data['jobs']:
    path=root/job['destination']
    if job['status']!='done' or not path.exists():
        if not partial: errors.append(job['destination']+' missing')
        continue
    digest=hashlib.sha256(path.read_bytes()).hexdigest()
    if digest in seen: errors.append(job['id']+' duplicates '+seen[digest])
    seen[digest]=job['kind']+'/'+job['id']
    with Image.open(path) as im:
        row={'id':job['id'],'kind':job['kind'],'width':im.width,'height':im.height,'sha256':digest}
        if job['kind']=='monster':
            if 'A' not in im.getbands(): errors.append(job['id']+' has no alpha')
            else:
                alpha=im.getchannel('A');hist=alpha.histogram();bbox=alpha.getbbox()
                row.update(alphaExtrema=alpha.getextrema(),transparentFraction=hist[0]/(im.width*im.height),bounds=bbox)
                if not bbox or hist[0]/(im.width*im.height)<.05: errors.append(job['id']+' needs transparency review')
        elif im.width<=im.height: errors.append(job['id']+' background is not panoramic')
        results.append(row)
report={'completed':len(results),'expected':len(data['jobs']),'errors':errors,'assets':results}
(root/'Docs/Design/chapter-original-art/file-validation.json').write_text(json.dumps(report,ensure_ascii=False,indent=2))
print(json.dumps({k:v for k,v in report.items() if k!='assets'},ensure_ascii=False))
sys.exit(bool(errors))
