#!/usr/bin/env python3
"""Biên dịch file .shader của game (URP, HLSL) ngoài Unity: soát lỗi cú pháp / kiểu và đổi sang GLSL ES 3.0 cho trình xem trước WebGL.

  python3 Tools/ShaderPreview/compile.py                 soát mọi shader trong Assets/PawAI/Resources/Shaders
  python3 Tools/ShaderPreview/compile.py --out <thư mục>  soát + ghi <tên>.vert / <tên>.frag (GLSL ES 3.0) + <tên>.props.json (số mặc định)

Cần: apt install glslang-tools spirv-cross. Hàm URP dùng bản giả tối thiểu trong Tools/ShaderPreview/urp (tên + kiểu như URP),
nên "đạt" ở đây = đúng cú pháp HLSL + gọi đúng các hàm đã có trong bản giả; Unity vẫn là nơi biên dịch cuối cùng.
"""
import json, os, re, subprocess, sys, tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(os.path.dirname(HERE))
SHADERS = os.path.join(ROOT, "Assets/PawAI/Resources/Shaders")


def passes(src):
    """(tên pass, phần chung HLSLINCLUDE, thân HLSLPROGRAM) của từng pass."""
    inc = "\n".join(re.findall(r"HLSLINCLUDE(.*?)ENDHLSL", src, re.S))
    out = []
    for m in re.finditer(r'Name\s+"([^"]+)".*?HLSLPROGRAM(.*?)ENDHLSL', src, re.S):
        out.append((m.group(1), inc, m.group(2)))
    return out


def include(code, seen=None):
    """Bung #include: gói URP → bản giả, .hlsl của game → file thật."""
    seen = seen if seen is not None else set()

    def sub(m):
        p = m.group(1)
        if "render-pipelines" in p:
            f = os.path.join(HERE, "urp", os.path.basename(p))
        else:
            f = os.path.join(SHADERS, p)
        if not os.path.exists(f):
            raise SystemExit("thiếu include: " + p)
        if f in seen:
            return ""
        seen.add(f)
        return include(open(f, encoding="utf-8").read(), seen)

    return re.sub(r'#include\s+"([^"]+)"', sub, code)


def run(cmd):
    r = subprocess.run(cmd, capture_output=True, text=True)
    return r.returncode, r.stdout + r.stderr


def orphan_samplers(glsl):
    """Bộ lọc sampler_X dùng cho ảnh khác mà cùng khâu đó không đọc ảnh X: Metal / GLES / Vulkan của Unity báo "Unrecognized sampler"
    (HLSLcc tìm bộ lọc theo tên ảnh). Tên kiểu sampler_LinearRepeat là bộ lọc có sẵn của Unity, không cần ảnh."""
    pairs = set(re.findall(r"SPIRV_Cross_Combined(\w+?)(sampler_\w+)", glsl))
    used = {tex for tex, _ in pairs}
    inline = lambda s: re.search(r"point|linear|trilinear", s, re.I) and re.search(r"clamp|repeat|mirror", s, re.I)
    return sorted({"%s (dùng cho %s)" % (s, t) for t, s in pairs if s[len("sampler"):] not in used and not inline(s)})


def compile_pass(name, inc, body, defines, tmp, out=None):
    vs = re.search(r"#pragma\s+vertex\s+(\w+)", body).group(1)
    fs = re.search(r"#pragma\s+fragment\s+(\w+)", body).group(1)
    code = include(inc + "\n" + body)
    code = re.sub(r"^\s*#pragma\s+(multi_compile|shader_feature|vertex|fragment|target|multi_compile_\w+).*$", "", code, flags=re.M)
    code = "\n".join("#define %s 1" % d for d in defines) + "\n" + code
    path = os.path.join(tmp, re.sub(r"\W", "_", name) + ".hlsl")
    open(path, "w", encoding="utf-8").write(code)
    errors = []
    glsl = {}
    for stage, entry in (("vert", vs), ("frag", fs)):
        spv = path + "." + stage + ".spv"
        rc, log = run(["glslangValidator", "-D", "-V", "--target-env", "vulkan1.0", "-S", stage, "-e", entry, "--auto-map-bindings", "--auto-map-locations", "-o", spv, path])
        if rc != 0:
            errors.append("[%s %s] %s" % (name, stage, "\n".join(l for l in log.splitlines() if "ERROR" in l)[:1500]))
            continue
        rc, log = run(["spirv-cross", "--es", "--version", "300", "--glsl-emit-ubo-as-plain-uniforms", spv])
        if rc != 0:
            errors.append("[%s %s] spirv-cross: %s" % (name, stage, log[:600]))
            continue
        glsl[stage] = log
        for s in orphan_samplers(log):
            errors.append("[%s %s] bộ lọc %s mà không đọc ảnh cùng tên: Unity sẽ báo Unrecognized sampler" % (name, stage, s))
    if out and len(glsl) == 2:
        for stage, text in glsl.items():
            open(out + "." + stage, "w", encoding="utf-8").write(text)
    return errors


def defaults(src):
    """Số mặc định trong khối Properties (Color đổi sRGB → linear như Unity ở không gian màu Linear, trừ màu [HDR]), để ảnh xem trước dùng đúng số của shader."""
    lin = lambda c: c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    o = {}
    for attr, name, kind, val in re.findall(r'((?:\[[^\]\n]*\]\s*)*)(_\w+)\s*\("[^"\n]*",\s*(\w+(?:\([^)\n]*\))?)\s*\)\s*=\s*(\([^)\n]*\)|[-\d.]+)', src):
        if val.startswith("("):
            v = [float(x) for x in val.strip("()").split(",")]
            o[name] = [round(lin(c), 6) for c in v[:3]] + v[3:4] if kind == "Color" and "HDR" not in attr else (v + [0, 0, 0, 0])[:4]
        else:
            o[name] = float(val)
    return o


def main():
    out = None
    args = sys.argv[1:]
    if "--out" in args:
        i = args.index("--out")
        out = args[i + 1]
        del args[i:i + 2]
        os.makedirs(out, exist_ok=True)
    names = args or sorted(f for f in os.listdir(SHADERS) if f.endswith(".shader"))
    bad = 0
    with tempfile.TemporaryDirectory() as tmp:
        for f in names:
            f = f if f.endswith(".shader") else f + ".shader"
            src = open(os.path.join(SHADERS, f), encoding="utf-8").read()
            errs = []
            ps = passes(src)
            for i, (name, inc, body) in enumerate(ps):
                target = os.path.join(out, f[:-7]) if out and i == 0 else None
                lights = ["_ADDITIONAL_LIGHTS"] if "_ADDITIONAL_LIGHTS" in body else []   # bản có đèn điểm: bản xem trước dùng bản này
                errs += compile_pass(f[:-7] + "_" + name, inc, body, lights, tmp, target)
                if lights and not out:
                    errs += compile_pass(f[:-7] + "_" + name, inc, body, [], tmp)
            if out:
                json.dump(defaults(src), open(os.path.join(out, f[:-7] + ".props.json"), "w"))
            print(("ĐẠT  " if not errs else "LỖI  ") + f + " (%d pass)" % len(ps))
            for e in errs:
                print("     " + e.replace("\n", "\n     "))
            bad += len(errs)
    print("SHADER " + ("ĐẠT" if bad == 0 else "CÓ LỖI: %d" % bad))
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
