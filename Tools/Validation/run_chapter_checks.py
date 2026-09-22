"""Compile all runtime scripts with Unity's actual references, then test the chapter rules."""
from pathlib import Path
import subprocess, tempfile, json, re
root = Path(__file__).resolve().parents[2]
version = re.search(r'm_EditorVersion: (.+)', (root/'ProjectSettings/ProjectVersion.txt').read_text())[1]
scripting = Path('/Applications/Unity/Hub/Editor') / version / 'Unity.app/Contents/Resources/Scripting'
dotnet = scripting/'NetCoreRuntime/dotnet'
compiler = next((scripting/'DotNetSdk/sdk').glob('*/Roslyn/bincore/csc.dll'))
out = Path(tempfile.mkdtemp(prefix='rcg-chapter-checks-'))
rsp = max((root/'Library/Bee/artifacts').glob('*/Assembly-CSharp.rsp'), key=lambda p:p.stat().st_mtime)
lines = [line for line in rsp.read_text().splitlines() if not line.startswith(('-out:', '-refout:', '/analyzer:', '-analyzer:')) and not line.strip('"').endswith('.cs')]
lines += [f'-out:"{out}/Assembly-CSharp.dll"']
lines += [f'"{p}"' for p in (root/'Assets').rglob('*.cs') if 'Editor' not in p.parts]
response=out/'Runtime.rsp'; response.write_text('\n'.join(lines))
subprocess.run([str(dotnet), str(compiler), '@'+str(response)], cwd=root, check=True)
print('PASS runtime C# compilation')
editor_rsp = max((root/'Library/Bee/artifacts').glob('*/Assembly-CSharp-Editor.rsp'), key=lambda p:p.stat().st_mtime)
editor_lines = []
for line in editor_rsp.read_text().splitlines():
    if line.startswith(('-out:', '-refout:', '/analyzer:', '-analyzer:')) or line.strip('"').endswith('.cs'):
        continue
    if line.startswith('-r:') and line.endswith('/Assembly-CSharp.ref.dll"'):
        line = f'-r:"{out}/Assembly-CSharp.dll"'
    editor_lines.append(line)
editor_lines += [f'-out:"{out}/Assembly-CSharp-Editor.dll"']
editor_lines += [f'"{p}"' for p in (root/'Assets').rglob('*.cs') if 'Editor' in p.parts]
response=out/'Editor.rsp'; response.write_text('\n'.join(editor_lines))
subprocess.run([str(dotnet), str(compiler), '@'+str(response)], cwd=root, check=True)
print('PASS editor C# compilation')

refs=next((scripting/'DotNetSdk/packs/Microsoft.NETCore.App.Ref').glob('*/ref/net8.0'))
response=out/'Domain.rsp'
response.write_text('\n'.join(['-nologo','-target:exe',f'-out:"{out}/Checks.dll"']+[f'-r:"{p}"' for p in refs.glob('*.dll')]+[f'"{root}/Assets/_Project/Scripts/Progression/ChapterProgress.cs"',f'"{root}/Tools/Validation/ChapterProgressChecks.cs"']))
subprocess.run([str(dotnet), str(compiler), '@'+str(response)],check=True)
(out/'Checks.runtimeconfig.json').write_text(json.dumps({'runtimeOptions':{'tfm':'net8.0','framework':{'name':'Microsoft.NETCore.App','version':refs.parents[1].name}}}))
subprocess.run([str(dotnet),str(out/'Checks.dll')],check=True)
print('Validation output:',out)
