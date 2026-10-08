"""Run the actual quest domain logic without launching/licensing Unity.

Usage: python3 Tools/Validation/run_skill_tree_checks.py [--unity /path/to/Unity.app]
Uses the C# compiler, reference assemblies, and .NET runtime bundled with Unity.
"""
import argparse
import json
from pathlib import Path
import re
import subprocess

root = Path(__file__).resolve().parents[2]
version = re.search(r"m_EditorVersion: (.+)", (root / "ProjectSettings/ProjectVersion.txt").read_text())[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--unity", type=Path, default=Path("/Applications/Unity/Hub/Editor") / version / "Unity.app")
args = parser.parse_args()
scripting = args.unity / "Contents/Resources/Scripting"
compiler = next((scripting / "DotNetSdk/sdk").glob("*/Roslyn/bincore/csc.dll"))
reference_dir = next((scripting / "DotNetSdk/packs/Microsoft.NETCore.App.Ref").glob("*/ref/net8.0"))
runtime_version = reference_dir.parents[1].name
dotnet = scripting / "NetCoreRuntime/dotnet"
output = root.parent / "output/validation/quests"
output.mkdir(parents=True, exist_ok=True)
entry = output / "DomainMain.cs"
entry.write_text('using System; class Program { static void Main() { Console.WriteLine("PASS " + QuestDomainChecks.Run() + " domain checks"); } }\n')
sources = [root / "Assets/_Project/Scripts/Player/SkillTreeDefinition.cs",
           root / "Assets/_Project/Scripts/Data/SkillTreeProgress.cs",
           root / "Assets/_Project/Scripts/Data/SkillLoadoutData.cs",
           root / "Assets/_Project/Scripts/Quests/QuestDefinitions.cs",
           root / "Assets/_Project/Scripts/Quests/QuestProgress.cs",
           root / "Tools/Validation/QuestDomainChecks.cs", entry]
response = output / "DomainChecks.rsp"
response.write_text("\n".join(["-nologo", "-target:exe", f'-out:"{output / "DomainChecks.dll"}"'] +
                              [f'-r:"{path}"' for path in reference_dir.glob("*.dll")] +
                              [f'"{path}"' for path in sources]))
subprocess.run([str(dotnet), str(compiler), "@" + str(response)], check=True)
(output / "DomainChecks.runtimeconfig.json").write_text(json.dumps({"runtimeOptions": {
    "tfm": "net8.0", "framework": {"name": "Microsoft.NETCore.App", "version": runtime_version}}}))
result = subprocess.run([str(dotnet), str(output / "DomainChecks.dll")], text=True,
                        stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
print(result.stdout, end="")
(output / "domain-results.txt").write_text(result.stdout)
raise SystemExit(result.returncode)
