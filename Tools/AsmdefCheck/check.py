#!/usr/bin/env python3
"""
KIỂM TRA COMPILE THEO TỪNG ASMDEF, giống cách Unity biên dịch:

    python Tools/AsmdefCheck/check.py              # có sẵn package Mobile Notifications + LLMUnity
    python Tools/AsmdefCheck/check.py --no-packages # máy chưa cài 2 package đó
    python Tools/AsmdefCheck/check.py --player      # bản build chạy trên máy: không có UNITY_EDITOR, bỏ assembly Editor + test

Vì sao cần: LogicTests, NetStandardCheck, UnityCompileCheck gộp mọi file vào MỘT assembly nên không thấy 2 loại lỗi mà Unity báo:
  - test (hoặc View / App) dùng member `internal` của assembly khác (16/12: CS0117 DuelConfig.At);
  - asmdef thiếu reference tới assembly đang dùng (CS0012 / CS0246).

Cách làm: đọc mọi *.asmdef trong Assets, mỗi asmdef sinh 1 project (đúng file nguồn, đúng references, KHÔNG nối tiếp qua assembly trung gian,
đúng versionDefines), rồi build tất cả. API Unity lấy từ stub của Tools/UnityCompileCheck; test build với NUnit 3.5 (bản Unity dùng).
Project sinh ra nằm trong Tools/AsmdefCheck/obj (không commit).
"""
import json
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
ASSETS = os.path.join(ROOT, "Assets")
# file .cs dùng namespace này thì asmdef phải tự khai reference tương ứng (stub gộp chung 1 assembly nên trình biên dịch không tự thấy)
NEED_REF = [
    (r"\bUnityEngine\.(UI|EventSystems)\b", {"UnityEngine.UI"}),
    (r"\bUnityEngine\.Rendering\.Universal\b", {"Unity.RenderPipelines.Universal.Runtime"}),
    (r"\bUnity\.Notifications\b", {"Unity.Notifications", "Unity.Notifications.Unified", "Unity.Notifications.Android", "Unity.Notifications.iOS"}),
    (r"\bLLMUnity\b", {"undream.llmunity.Runtime"}),
    (r"\bUnityEngine\.Purchasing\b", {"Unity.Purchasing"}),
]


def strip_comments(s):
    """Bỏ chú thích và chữ trong ngoặc kép (tên package hiện trong câu báo không phải là dùng API)."""
    return re.sub(r'"(?:\\.|[^"\\\n])*"|//[^\n]*|/\*.*?\*/', '""', s, flags=re.S)


def load():
    mods, orphans = {}, []
    dirs = {}
    for d, _, files in os.walk(ASSETS):
        for f in files:
            if f.endswith(".asmdef"):
                with open(os.path.join(d, f), encoding="utf-8-sig") as fh:
                    m = json.load(fh)
                m["dir"], m["src"] = d, []
                assert m["name"] not in mods, "trùng tên asmdef " + m["name"]
                mods[m["name"]] = dirs[d] = m
    for d, _, files in os.walk(ASSETS):
        for f in files:
            if not f.endswith(".cs"):
                continue
            p = d
            while p not in dirs and p != ASSETS:
                p = os.path.dirname(p)
            path = os.path.join(d, f)
            (dirs[p]["src"] if p in dirs else orphans).append(path)
    return mods, orphans


def project(m, mods, out, packages, player):
    refs = [r for r in m.get("references", []) if r in mods]
    defines = [] if player else ["UNITY_EDITOR", "UNITY_INCLUDE_TESTS"]
    if packages:
        defines += [v["define"] for v in m.get("versionDefines", [])]
    lines = ['    <ProjectReference Include="../%s/%s.csproj" />' % (r, r) for r in refs]
    if not m.get("noEngineReferences"):
        lines.append('    <ProjectReference Include="../UnityStubs/UnityStubs.csproj" />')
    dlls = m.get("precompiledReferences", [])
    if "Newtonsoft.Json.dll" in dlls:
        lines.append('    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />')
    if "nunit.framework.dll" in dlls:
        lines.append('    <PackageReference Include="NUnit" Version="3.5.0" NoWarn="NU1701" />')
    lines += ['    <Compile Include="%s" />' % os.path.relpath(s, os.path.join(out, m["name"])) for s in sorted(m["src"])]
    write(out, m["name"], defines, lines)


def write(out, name, defines, lines):
    d = os.path.join(out, name)
    os.makedirs(d, exist_ok=True)
    text = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9.0</LangVersion>
    <Nullable>disable</Nullable>
    <AssemblyName>%s</AssemblyName>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <DisableTransitiveProjectReferences>true</DisableTransitiveProjectReferences>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <DefineConstants>%s</DefineConstants>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
%s
  </ItemGroup>
</Project>
""" % (name, ";".join(defines), "\n".join(lines))
    path = os.path.join(d, name + ".csproj")
    if not os.path.exists(path) or open(path, encoding="utf-8").read() != text:
        with open(path, "w", encoding="utf-8") as f:
            f.write(text)


def main():
    packages, player = "--no-packages" not in sys.argv, "--player" in sys.argv
    mods, orphans = load()
    if player:
        mods = {k: m for k, m in mods.items() if m.get("includePlatforms") != ["Editor"]}
    bad = ["%s: file .cs không thuộc asmdef nào" % os.path.relpath(p, ROOT) for p in orphans]
    for m in mods.values():
        for r in m.get("references", []):
            if r.startswith("PawAI.") and r not in mods:
                bad.append("%s: reference tới asmdef không có thật: %s" % (m["name"], r))
            if r in mods and mods[r].get("includePlatforms") == ["Editor"] and m.get("includePlatforms") != ["Editor"]:
                bad.append("%s: assembly chạy trên máy lại reference assembly Editor %s" % (m["name"], r))
        for s in m["src"]:
            with open(s, encoding="utf-8-sig") as f:
                code = strip_comments(f.read())
            for pat, need in NEED_REF:
                if re.search(pat, code) and not need & set(m.get("references", [])):
                    bad.append("%s: dùng %s nhưng %s chưa reference %s" % (os.path.relpath(s, ROOT), pat.replace("\\b", "").replace("\\", ""), m["name"], " / ".join(sorted(need))))
    out = os.path.join(HERE, "obj", "gen" + ("" if packages else "-nopkg") + ("-player" if player else ""))
    stubs = os.path.join(ROOT, "Tools", "UnityCompileCheck")
    write(out, "UnityStubs", ["UNITY_EDITOR", "PAWAI_NOTIFICATIONS", "PAWAI_LLM"],
          ['    <Compile Include="%s" />' % os.path.relpath(os.path.join(stubs, f), os.path.join(out, "UnityStubs")) for f in ("UnityStubs.cs", "LlmUnityStubs.cs", "IapStubs.cs")])
    for m in mods.values():
        project(m, mods, out, packages, player)
    write(out, "All", [], ['    <ProjectReference Include="../%s/%s.csproj" />' % (n, n) for n in sorted(mods)])
    r = subprocess.run(["dotnet", "build", os.path.join(out, "All"), "-nologo", "-v", "q", "-clp:NoSummary"], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
    seen = sorted({re.sub(r" \[[^\]]*\]$", "", ln.strip()) for ln in r.stdout.splitlines() if ": error " in ln or ": warning " in ln})
    for ln in bad + seen:
        print(ln.replace(ROOT + os.sep, ""))
    if r.returncode and not seen:
        print(r.stdout)
    ok = not bad and r.returncode == 0
    print("%s · %d asmdef, %d file" % ("ĐẠT" if ok else "LỖI: %d" % (len(bad) + len(seen)), len(mods), sum(len(m["src"]) for m in mods.values())))
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
