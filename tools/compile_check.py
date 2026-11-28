# Unity 스크립트 컴파일 검사 (Unity를 열지 않고 오류만 확인)
# Unity가 만든 Assembly-CSharp-Editor.csproj의 참조(DLL)·정의를 그대로 쓰고,
# 컴파일할 파일 목록만 지금 Assets 아래의 모든 .cs로 바꿔서 dotnet build 한다.
import re, os, subprocess, sys, glob, tempfile
PROJ = r"C:\DungeonProto\DungeonEscape\DungeonEscape"
src = open(os.path.join(PROJ, "Assembly-CSharp-Editor.csproj"), encoding="utf-8-sig").read()
src = re.sub(r'\s*<Compile Include="[^"]*" />', "", src)
src = re.sub(r'\s*<ProjectReference Include="[^"]*" />', "", src)
src = re.sub(r'\s*<None Include="[^"]*" />', "", src)
files = [f for f in glob.glob(os.path.join(PROJ, "Assets", "**", "*.cs"), recursive=True)]
items = "\n".join(f'    <Compile Include="{f}" />' for f in files)
# 패키지(Input System, Cinemachine, UGUI 등)는 Unity가 컴파일해 둔 DLL을 참조
for dll in glob.glob(os.path.join(PROJ, "Library", "ScriptAssemblies", "*.dll")):
    name = os.path.splitext(os.path.basename(dll))[0]
    if name.startswith("Assembly-CSharp"):
        continue
    items += f'\n    <Reference Include="{name}"><HintPath>{dll}</HintPath><Private>false</Private></Reference>'
src = src.replace("</Project>", f"  <ItemGroup>\n{items}\n  </ItemGroup>\n</Project>", 1)
out = os.path.join(PROJ, "Temp", "CompileCheck")
os.makedirs(out, exist_ok=True)
path = os.path.join(out, "CompileCheck.csproj")
src = re.sub(r"<OutputPath>[^<]*</OutputPath>", lambda m: "<OutputPath>" + os.path.join(out, "bin") + os.sep + "</OutputPath>", src)
src = re.sub(r"<AssemblyName>[^<]*</AssemblyName>", "<AssemblyName>CompileCheck</AssemblyName>", src)
open(path, "w", encoding="utf-8").write(src)
env = dict(os.environ, DOTNET_CLI_UI_LANGUAGE="en", VSLANG="1033")
r = subprocess.run(["dotnet", "build", path, "-nologo", "-v", "q", "-clp:NoSummary"], capture_output=True, text=True, encoding="utf-8", errors="replace", env=env)
lines = [l for l in (r.stdout + r.stderr).splitlines() if " error " in l or "error CS" in l]
seen = []
for l in lines:
    l = re.sub(r"\s*\[[^\]]*CompileCheck\.csproj\]", "", l).replace(PROJ + "\\", "")
    if l not in seen: seen.append(l)
print("\n".join(seen) if seen else f"COMPILE OK ({len(files)} files)")
sys.exit(1 if seen else 0)
