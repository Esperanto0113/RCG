"""Validate project-bound original animation atlases without modifying image pixels."""
import hashlib,json
from pathlib import Path
from PIL import Image
root=Path(__file__).resolve().parents[2]
manifest=json.loads((root/'Docs/Design/chapter-original-art/animation-manifest.json').read_text())
errors=[]; hashes=set(); frames=0
for job in manifest['jobs']:
    key=job['id'];base=root/'Assets/_Project/Resources/ChapterArt/Animations'
    try:
        path=base/(key+'_sheet.png'); data=json.loads((base/(key+'.json')).read_text())
        digest=hashlib.sha256(path.read_bytes()).hexdigest()
        assert digest not in hashes,'duplicate atlas';hashes.add(digest)
        assert data.get('geometryVersion')==2,'stale frame geometry'
        assert len(data['frames'])==16,'frame count'
        with Image.open(path) as image:
            # Lossless PNG recompression changes file bytes, not the generated artwork.
            with Image.open(job['source']) as source:
                assert image.size==source.size and image.mode==source.mode and image.tobytes()==source.tobytes(),'generated pixels changed'
            assert 'A' in image.getbands(),'missing transparency'
            for index,frame in enumerate(data['frames']):
                x,y,w,h=(frame[k] for k in ('x','y','width','height'))
                assert min(x,y)>=0 and min(w,h)>0 and x+w<=image.width and y+h<=image.height,'frame outside atlas'
                if index==15:
                    assert w==h==1 and image.getchannel('A').getpixel((x,image.height-y-1))==0,'terminal death frame is visible'
                    continue
                quads=frame['meshQuads'];assert quads and len(quads)%4==0 and len(quads)<65536,'invalid mesh'
                for q in range(0,len(quads),4):
                    qx,qy,qw,qh=quads[q:q+4]
                    assert min(qx,qy)>=0 and min(qw,qh)>0 and qx+qw<=w and qy+qh<=h,'mesh outside frame'
            frames+=16
        for clip in ('idle','attack','hit','death'):
            assert data[clip]==manifest['clips'][clip],'combat timing mismatch'
    except Exception as error:errors.append({'id':key,'error':str(error)})
result={'sheets':len(hashes),'expectedSheets':91,'frames':frames,'expectedFrames':1456,'errors':errors}
(root/'Docs/Design/chapter-original-art/animation-file-validation.json').write_text(json.dumps(result,ensure_ascii=False,indent=2))
print(json.dumps(result,ensure_ascii=False));raise SystemExit(1 if errors or len(hashes)!=91 else 0)
