// Tô cảnh Leo tháp bằng WebGL2: shader = GLSL đổi từ file .shader thật (Tools/ShaderPreview), hậu kỳ như game (Bloom, Neutral, +0,1 EV, bão hoà +8, vignette).
// Hệ trục kiểu Unity: tay trái, +Z vào trong; mặt trước = chiều kim đồng hồ.
import * as THREE from 'three';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';

const canvas = document.getElementById('c');
const gl = canvas.getContext('webgl2', { antialias: false, preserveDrawingBuffer: true, alpha: false });
gl.getExtension('EXT_color_buffer_float'); gl.getExtension('OES_texture_float_linear');
const aniso = gl.getExtension('EXT_texture_filter_anisotropic');
const text = async u => { const r = await fetch(u); if (!r.ok) throw new Error('thiếu ' + u); return r.text(); };
const bytes = async u => { const r = await fetch(u); if (!r.ok) throw new Error('thiếu ' + u); return r.arrayBuffer(); };

function program(vs, fs, name) {
  const p = gl.createProgram();
  for (const [t, src] of [[gl.VERTEX_SHADER, vs], [gl.FRAGMENT_SHADER, fs]]) {
    const s = gl.createShader(t); gl.shaderSource(s, src); gl.compileShader(s);
    if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error(name + ': ' + gl.getShaderInfoLog(s));
    gl.attachShader(p, s);
  }
  gl.linkProgram(p);
  if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error(name + ' link: ' + gl.getProgramInfoLog(p));
  const u = {}, tex = {}, a = {};
  for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_UNIFORMS); i++) {
    const q = gl.getActiveUniform(p, i), loc = gl.getUniformLocation(p, q.name);
    if (q.type === gl.SAMPLER_2D) { const m = /^SPIRV_Cross_Combined(_\w+?)sampler/.exec(q.name); tex[m ? m[1] : q.name] = loc; }
    else { const k = q.name.split('.').pop().replace('[0]', ''); (u[k] = u[k] || []).push({ loc, type: q.type, n: q.size }); }   // cùng biến nằm ở cả 2 tầng shader
  }
  for (let i = 0; i < gl.getProgramParameter(p, gl.ACTIVE_ATTRIBUTES); i++) { const q = gl.getActiveAttrib(p, i); a[q.name.replace(/^v_/, '')] = gl.getAttribLocation(p, q.name); }
  return { p, u, tex, a, name };
}
const cache = {};
/** spirv-cross đặt tên biến nối 2 tầng khác nhau (_entryPointOutput_x / i_x): đổi về cùng 1 tên theo đuôi. */
async function shader(n) {
  if (cache[n]) return cache[n];
  if (n === 'Unlit') return cache[n] = program(UNLIT_VS, UNLIT_FS, n);
  const vs = (await text('/glsl/' + n + '.vert')).replace(/\b_entryPointOutput_(\w+)/g, 'vary_$1').replace('#version 300 es', '#version 300 es\nprecision highp float;\nprecision highp int;');
  let fs = await text('/glsl/' + n + '.frag');
  for (const m of fs.matchAll(/^in \w+ \w+ ([A-Za-z0-9]+)_(\w+);/gm)) fs = fs.replace(new RegExp('\\b' + m[1] + '_' + m[2] + '\\b', 'g'), 'vary_' + m[2]);
  const sh = cache[n] || program(vs, fs, n);
  if (!sh.def) { const r = await fetch('/glsl/' + n + '.props.json'); sh.def = r.ok ? await r.json() : {}; }   // số mặc định trong khối Properties của shader
  return cache[n] = sh;
}

function set(sh, name, v) {
  if (!sh.u[name] || v === undefined || v === null) return;
  const a = Array.isArray(v) || v instanceof Float32Array ? v : [v];
  for (const q of sh.u[name]) if (q.n > 1) gl.uniform4fv(q.loc, a); else switch (q.type) {   // mảng: chỉ có mảng đèn điểm (float4)
    case gl.FLOAT: gl.uniform1f(q.loc, a[0]); break;
    case gl.FLOAT_VEC2: gl.uniform2f(q.loc, a[0], a[1]); break;
    case gl.FLOAT_VEC3: gl.uniform3f(q.loc, a[0], a[1], a[2]); break;
    case gl.FLOAT_VEC4: gl.uniform4f(q.loc, a[0], a[1], a[2] ?? 0, a[3] ?? 1); break;
    case gl.FLOAT_MAT4: gl.uniformMatrix4fv(q.loc, false, a); break;   // hàng trước (shader nhân v * M)
    case gl.INT: gl.uniform1i(q.loc, a[0]); break;
  }
}

function texture(w, h, data, opt = {}) {
  const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t);
  gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false);
  gl.texImage2D(gl.TEXTURE_2D, 0, opt.srgb ? gl.SRGB8_ALPHA8 : gl.RGBA8, w, h, 0, gl.RGBA, gl.UNSIGNED_BYTE, data);
  gl.generateMipmap(gl.TEXTURE_2D);
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
  const wr = opt.clamp ? gl.CLAMP_TO_EDGE : gl.REPEAT;
  gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, wr); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, wr);
  return t;
}
const texs = {};
async function gameTex(name, srgb, clamp) {   // Unity: hàng đầu mảng điểm ảnh = đáy ảnh = v 0 → giống GL khi không lật
  if (texs[name]) return texs[name];
  let b; try { b = await bytes('/scene/tex_' + name + '.bin'); } catch (e) { return texs[name] = texture(1, 1, new Uint8Array([255, 255, 255, 255]), {}); }   // cảnh không có ảnh này (vd sân không có trời mây)
  const dv = new DataView(b), w = dv.getInt32(0, true), h = dv.getInt32(4, true);
  return texs[name] = texture(w, h, new Uint8Array(b, 8), { srgb, clamp });
}
async function imageTex(url) {   // giải mã giữ nguyên RGB dưới alpha thấp (ảnh nền: alpha = độ cao), lật cho hàng đầu = đáy ảnh như Unity
  if (texs[url]) return texs[url];
  const r = await fetch(url); if (!r.ok) throw new Error('thiếu ' + url);
  const i = await createImageBitmap(await r.blob(), { premultiplyAlpha: 'none', colorSpaceConversion: 'none', imageOrientation: 'flipY' });
  const t = texture(i.width, i.height, null, { srgb: !/Detail|Noise|Caustic|_Coat|_Mark/.test(url), clamp: /Atlas/.test(url) });
  gl.bindTexture(gl.TEXTURE_2D, t); gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL, false); gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, false); gl.pixelStorei(gl.UNPACK_COLORSPACE_CONVERSION_WEBGL, gl.NONE);
  gl.texImage2D(gl.TEXTURE_2D, 0, /Detail|Noise|Caustic|_Coat|_Mark/.test(url) ? gl.RGBA8 : gl.SRGB8_ALPHA8, gl.RGBA, gl.UNSIGNED_BYTE, i); gl.generateMipmap(gl.TEXTURE_2D);
  if (aniso) gl.texParameterf(gl.TEXTURE_2D, aniso.TEXTURE_MAX_ANISOTROPY_EXT, 4);
  return texs[url] = t;
}

/** Ảnh vật liệu tự mang: "file:ModelTextures/x.jpg" = file trong Resources, còn lại = ảnh dựng bằng code đã xuất ra tex_<tên>.bin. */
const ownTex = n => n.startsWith('file:') ? imageTex('/res/' + n.slice(5)) : gameTex(n.replace('raw:', ''), !n.startsWith('raw:'), !/Ground|Detail|Noise|Shadow|Caustic|Ring/.test(n));

// ---------------------------------------------------------------- toán (ma trận hàng trước)
const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const norm = a => { const l = Math.hypot(...a) || 1; return [a[0] / l, a[1] / l, a[2] / l]; };
function mul(a, b) { const o = new Array(16).fill(0); for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) for (let k = 0; k < 4; k++) o[r * 4 + c] += a[r * 4 + k] * b[k * 4 + c]; return o; }
function view(eye, look, up = [0, 1, 0]) {
  const f = norm(sub(look, eye)), r = norm(cross(up, f)), u = cross(f, r);   // hệ tay trái
  return [r[0], r[1], r[2], -dot(r, eye), u[0], u[1], u[2], -dot(u, eye), -f[0], -f[1], -f[2], dot(f, eye), 0, 0, 0, 1];
}
function persp(fov, asp, n, f) { const t = 1 / Math.tan(fov * Math.PI / 360); return [t / asp, 0, 0, 0, 0, t, 0, 0, 0, 0, -(f + n) / (f - n), -2 * f * n / (f - n), 0, 0, -1, 0]; }
function ortho(r, n, f) { return [1 / r, 0, 0, 0, 0, 1 / r, 0, 0, 0, 0, -2 / (f - n), -(f + n) / (f - n), 0, 0, 0, 1]; }
function invert(m) { const M = new THREE.Matrix4().set(...m).invert().elements; const o = []; for (let r = 0; r < 4; r++) for (let c = 0; c < 4; c++) o.push(M[c * 4 + r]); return o; }

// ---------------------------------------------------------------- lưới
const ATTR = { positionOS: [3, 0], normalOS: [3, 3], color: [4, 6], uv0: [2, 10], uv: [2, 10], uv1: [4, 12], uv3: [2, 12], opacity: [2, 12], rest: [4, 12], comb: [3, 6], fur: [1, 9] };
function bind(sh, m) {
  gl.bindBuffer(gl.ARRAY_BUFFER, m.vb);
  for (let i = 0; i < 12; i++) gl.disableVertexAttribArray(i);
  for (const [n, loc] of Object.entries(sh.a)) {
    const d = ATTR[n]; if (!d) { gl.vertexAttrib4f(loc, 0, 0, 0, 0); continue; }
    gl.enableVertexAttribArray(loc); gl.vertexAttribPointer(loc, d[0], gl.FLOAT, false, 64, d[1] * 4);
  }
  gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, m.ib);
}
function buffer(kind, data) { const b = gl.createBuffer(); gl.bindBuffer(kind, b); gl.bufferData(kind, data, gl.STATIC_DRAW); return b; }

const loader = new FBXLoader(), models = {};
async function actor(a, res) {
  const url = '/res/' + a.path + '.fbx';
  if (!models[url]) models[url] = await loader.loadAsync(url);
  const root = models[url]; root.updateMatrixWorld(true);
  const V = [], v = new THREE.Vector3(), n = new THREE.Vector3(), nm = new THREE.Matrix3();
  let lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9];
  const parts = [];
  root.traverse(o => {
    if (!o.isMesh || /col|lid/i.test(o.name)) return;
    const g = o.geometry, P = g.attributes.position, N = g.attributes.normal, U = g.attributes.uv, start = V.length / 16;
    nm.getNormalMatrix(o.matrixWorld);
    for (let i = 0; i < P.count; i++) {
      v.fromBufferAttribute(P, i); if (o.isSkinnedMesh) o.applyBoneTransform(i, v); v.applyMatrix4(o.matrixWorld);
      n.fromBufferAttribute(N, i).applyMatrix3(nm).normalize();
      const p = [-v.x, v.y, v.z];                      // FBX tay phải → Unity tay trái (lật X)
      for (let k = 0; k < 3; k++) { lo[k] = Math.min(lo[k], p[k]); hi[k] = Math.max(hi[k], p[k]); }
      V.push(p[0], p[1], p[2], -n.x, n.y, n.z, 1, 1, 1, 1, U ? U.getX(i) : 0, U ? U.getY(i) : 0, 0, 0, 0, 0);
    }
    const idx = g.index ? Array.from(g.index.array) : Array.from({ length: P.count }, (_, i) => i), I = [];
    for (let i = 0; i < idx.length; i += 3) I.push(start + idx[i], start + idx[i + 2], start + idx[i + 1]);
    parts.push(...I);
  });
  // về cỡ thật, chân ở gốc; chỗ đứng: cả ma trận (a.model, hàng trước) hoặc vị trí + góc quay (Unity: quanh Y theo chiều kim đồng hồ)
  const k = a.height / (hi[1] - lo[1]), cx = (lo[0] + hi[0]) / 2, cz = (lo[2] + hi[2]) / 2;
  for (let i = 0; i < V.length; i += 16) { V[i] = (V[i] - cx) * k; V[i + 1] = (V[i + 1] - lo[1]) * k; V[i + 2] = (V[i + 2] - cz) * k; }
  let model = a.model;
  if (!model) { const ang = a.yaw * Math.PI / 180, c = Math.cos(ang), s = Math.sin(ang); model = [c, 0, s, a.pos[0], 0, 1, 0, a.pos[1], -s, 0, c, a.pos[2], 0, 0, 0, 1]; }
  const name = a.path.split('/').pop(), m = { name, cast: !a.ghost, vb: buffer(gl.ARRAY_BUFFER, new Float32Array(V)), ib: buffer(gl.ELEMENT_ARRAY_BUFFER, new Uint32Array(parts)), model };
  if (a.ghost) return { ...m, subs: [{ mat: 'Ghost', at: 0, count: parts.length }], props: { _Color: a.ghost, _FloorY: a.floor } };
  return { ...m, subs: [{ mat: 'Skin', at: 0, count: parts.length }], tex: await imageTex('/res/ModelTextures/' + (a.tex || name + '_Albedo') + '.jpg'), tint: a.tintLinear, fur: a.fur, props: a.props || undefined };
}

// ---------------------------------------------------------------- hậu kỳ
const QUAD = `#version 300 es
precision highp float; out vec2 uv; void main(){ vec2 p = vec2((gl_VertexID<<1)&2, gl_VertexID&2); uv = p; gl_Position = vec4(p*2.-1.,0.,1.); }`;
const PRE = `#version 300 es
precision highp float; in vec2 uv; uniform sampler2D t; uniform float th; out vec4 o;
void main(){ vec3 c = min(texture(t,uv).rgb, 65000.); float knee = th*.5, br = max(c.r,max(c.g,c.b)); float s = clamp(br-th+knee,0.,2.*knee); s = s*s/(4.*knee+1e-4);
 c *= max(br-th, s)/max(br,1e-4); o = vec4(c,1.); }`;
const DOWN = `#version 300 es
precision highp float; in vec2 uv; uniform sampler2D t; uniform vec2 px; out vec4 o;
void main(){ vec3 c = vec3(0.); float w=0.; for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++){ float k = exp(-float(i*i+j*j)*.35); c += texture(t,uv+vec2(i,j)*px).rgb*k; w+=k; } o = vec4(c/w,1.); }`;
const UP = `#version 300 es
precision highp float; in vec2 uv; uniform sampler2D t, lo; uniform float sc; out vec4 o;
void main(){ o = vec4(mix(texture(t,uv).rgb, texture(lo,uv).rgb, sc),1.); }`;
const FINAL = `#version 300 es
precision highp float; in vec2 uv; uniform sampler2D t, b; uniform float bi, ex, sat, vig, asp; out vec4 o;
vec3 nc(vec3 x){ const float a=.2,b=.29,c=.24,d=.272,e=.02,f=.3; return ((x*(a*x+c*b)+d*e)/(x*(a*x+b)+d*f))-e/f; }
void main(){ vec3 c = texture(t,uv).rgb + texture(b,uv).rgb*bi;
 vec2 d = abs(uv-.5)*vig*3.; d.x *= 1.; float v = pow(clamp(1.-dot(d,d),0.,1.), 1.0); c *= v;
 c *= exp2(ex); float l = dot(c, vec3(.2126729,.7151522,.0721750)); c = max(vec3(0.), l + (c-l)*sat);
 vec3 ws = 1./nc(vec3(5.3)); c = nc(c*ws)*ws; c = clamp(c,0.,1.);
 o = vec4(mix(c*12.92, 1.055*pow(max(c,1e-5),vec3(1./2.4))-.055, step(.0031308,c)),1.); }`;
let post;
function target(w, h, fmt = gl.RGBA16F) {
  const t = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, t); gl.texImage2D(gl.TEXTURE_2D, 0, fmt, w, h, 0, gl.RGBA, gl.HALF_FLOAT, null);
  for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.LINEAR], [gl.TEXTURE_MAG_FILTER, gl.LINEAR], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
  const f = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, f); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, t, 0);
  return { t, f, w, h };
}
function pass(sh, to, binds, u = {}) {
  gl.bindFramebuffer(gl.FRAMEBUFFER, to ? to.f : null); gl.viewport(0, 0, to ? to.w : canvas.width, to ? to.h : canvas.height);
  gl.useProgram(sh.p); gl.disable(gl.DEPTH_TEST); gl.disable(gl.BLEND); gl.disable(gl.CULL_FACE);
  Object.entries(binds).forEach(([n, t], i) => { gl.activeTexture(gl.TEXTURE0 + i); gl.bindTexture(gl.TEXTURE_2D, t.t || t); gl.uniform1i(gl.getUniformLocation(sh.p, n), i); });
  for (const [n, v] of Object.entries(u)) { const l = gl.getUniformLocation(sh.p, n); if (Array.isArray(v)) gl.uniform2f(l, ...v); else gl.uniform1f(l, v); }
  gl.drawArrays(gl.TRIANGLES, 0, 3);
}

const SHADOW_VS = `#version 300 es
in vec4 positionOS; in vec2 uv0; uniform mat4 M, VP; out vec2 uv; void main(){ uv = uv0; gl_Position = (positionOS*M)*VP; }`;
const SHADOW_FS = `#version 300 es
precision highp float; in vec2 uv; uniform sampler2D leaf; uniform float cut; out vec4 o; void main(){ if (cut > 0. && texture(leaf,uv).a < cut) discard; o = vec4(1.); }`;
const UNLIT_VS = `#version 300 es
in vec4 positionOS; in vec4 color; uniform mat4 unity_ObjectToWorld, unity_MatrixVP; out vec4 c; void main(){ c = color; gl_Position = (positionOS*unity_ObjectToWorld)*unity_MatrixVP; }`;
const UNLIT_FS = `#version 300 es
precision highp float; in vec4 c; out vec4 o; void main(){ o = vec4(c.rgb,1.); }`;
let shadowProg;

const LEAF = 'file:Garden/Textures/FoliageAtlas.png';
const MAT = {   // vật liệu → shader, số mặc định trong file .shader, texture
  Arena: { sh: 'PawAIArena', p: { _DetailScale: 0.9, _Detail: 0.85, _OwnGlow: 0, _LitFloor: 100, _LockTint: [1, 1, 1, 1], _Cull: 2 }, t: { _DetailTex: 'file:Garden/Textures/SurfaceDetail.png' } },
  ArenaCloth: { sh: 'PawAIArena', p: { _DetailScale: 0.9, _Detail: 0.5, _OwnGlow: 0, _LitFloor: 100, _LockTint: [1, 1, 1, 1], _Cull: 0 }, t: { _DetailTex: 'file:Garden/Textures/SurfaceDetail.png' }, two: true },
  Halo: { sh: 'PawAIArenaFlow', p: { _Mode: 3, _Level: 1, _Scale: 0.12, _Speed: 1 }, t: { _NoiseTex: 'WaterNoise' }, two: true, blend: 'pre', q: 8 },
  Runes: { sh: 'PawAIArenaFlow', p: { _Mode: 4, _Level: 1, _Scale: 0.12, _Speed: 1, _ColA: [0, 0, 0, 0] }, t: { _NoiseTex: 'WaterNoise' }, two: true, blend: 'pre', q: 4 },
  Solid: { sh: 'PawAIScenery', p: { _DetailScale: 0.9, _Detail: 0.85, _GlowMode: 0 }, t: { _DetailTex: 'file:Garden/Textures/SurfaceDetail.png' } },
  Foliage: { sh: 'PawAIFoliage', p: { _Cutoff: 0.45, _Translucency: 0.55, _Wrap: 0.5, _WindScale: 1, _Flutter: 0.5, _See: 1, _Thin: 1, _Blossom: 1 }, t: { _LeafTex: LEAF }, two: true, a2c: true },
  Grass: { sh: 'PawAIGrass', p: { _Translucency: 0.45, _Wrap: 0.6, _WindScale: 1 }, t: {}, two: true },
  Water: { sh: 'PawAIWater', p: { _WaveStrength: 0.7, _Sparkle: 1, _RingAt: [0, 0, 0, 1], _RingBlur: 0.6 }, t: { _NoiseTex: 'WaterNoise' }, blend: 'alpha', q: 5 },
  Flow: { sh: 'PawAIArenaFlow', p: { _Mode: 0, _Level: 1 }, t: { _NoiseTex: 'WaterNoise' }, two: true, q: 1 },
  Door: { sh: 'PawAIArenaFlow', p: { _Mode: 2, _Level: 0.2, _Scale: 0.12, _Speed: 1 }, t: { _NoiseTex: 'WaterNoise' }, two: true, blend: 'pre', q: 6 },
  Motes: { sh: 'PawAIArenaMotes', p: {}, t: {}, two: true, blend: 'pre', q: 10 },
  Sky: { sh: 'PawAISky', p: {}, t: { _CloudTex: 'Cloud', _NoiseTex: 'WaterNoise' }, two: true, blend: 'alpha', q: -2 },
  Cloud: { sh: 'PawAISky', p: {}, t: { _CloudTex: 'Cloud', _NoiseTex: 'WaterNoise' }, two: true, blend: 'alpha', q: -1 },
  Ridge: { sh: 'PawAISky', p: {}, t: { _CloudTex: 'Cloud', _NoiseTex: 'WaterNoise' }, two: true, blend: 'alpha', q: -0.5 },
  Skin: { sh: 'ModelSkin', p: { _BaseMap_ST: [1, 1, 0, 0], _BaseColor: [1, 1, 1, 1], _FurColor: [1, 1, 1, 1], _FurRef: 0.8, _TintAmount: 0, _GlowFromTex: 0.8, _WetLine: -1000, _DirtColor: [0.1, 0.05, 0.02, 1], _Wrap: 0.45, _FuzzScale: 0.8 }, t: {} },
  Fur: { sh: 'ModelFur', p: { _BaseMap_ST: [1, 1, 0, 0], _BaseColor: [1, 1, 1, 1], _FurColor: [1, 1, 1, 1], _WetLine: -1000, _DirtColor: [0.1, 0.05, 0.02, 1], _Wrap: 0.45, _FuzzScale: 0.8, _FurLen: 1 }, t: { _FurNoise: 'raw:FurNoise' }, blend: 'alpha', depth: true, q: 3 },   // lớp vỏ lông (Tools/PetPreview ghi tex_FurNoise.bin)
  Whisker: { sh: 'ModelWhisker', p: { _BaseColor: [1, 1, 1, 1] }, t: {}, two: true, blend: 'alpha', depth: true, q: 3.5 },
  Creature: { sh: 'CreatureSkin', p: { _BaseColor: [1, 1, 1, 1], _DirtColor: [0.1, 0.05, 0.02, 1], _Dirt: 0, _Wet: 0, _WetLine: -1000, _RainWet: 0, _Wrap: 0.45, _FuzzScale: 1, _GlowScale: 2.2, _GlowPulse: 0, _Flash: 0 }, t: {} },
  Eye: { sh: 'Gen1Eye', p: { _IrisColor: [0.03, 0.45, 0.54, 1], _Side: 1, _PupilSize: [0.2, 0.27, 0, 0], _Highlight: 2 }, t: {} },
  Ghost: { sh: 'PawAIGhost', p: { _Fill: 0.16, _Rim: 1.7 }, t: {}, blend: 'add', q: 7 },
  // --- vườn (Tools/GardenShot): cùng shader, số mặc định của vườn
  Terrain: { sh: 'PawAITerrain', p: { _GrassMean: [0.0795, 0.17, 0.023, 0], _Tiling: [0.4167, 0.4167, 0.5, 0.3333], _SandTint: [1.75, 2.2, 2.45, 0], _MudTint: [0.3, 0.38, 0.42, 0], _DeepTint: [0.16, 0.44, 0.34, 0], _Relief: [1.1, 1.5, 1.6, 0.5], _Blend: 0.16, _Caustics: 1.5 },
    t: { _GrassTex: 'file:Garden/Textures/Ground_Grass.png', _DirtTex: 'file:Garden/Textures/Ground_Dirt.png', _PebbleTex: 'file:Garden/Textures/Ground_Pebble.png', _RockTex: 'file:Garden/Textures/Ground_Rock.png', _CausticTex: 'file:Garden/Textures/Caustics.png' } },
  Garden: { sh: 'PawAIScenery', p: { _DetailScale: 1, _Detail: 0.9, _Relief: 0.014, _GlowMode: 0, _GlowColor: [2.4, 1.9, 1.2, 1] }, t: { _DetailTex: 'file:Garden/Textures/SurfaceDetail.png' } },
  Lit: { sh: 'PawAIScenery', p: { _DetailScale: 2, _Detail: 0, _GlowMode: 0 }, t: { _DetailTex: 'file:Garden/Textures/SurfaceDetail.png' } },   // khối cơ bản URP Lit: gần đúng
  Unlit: { sh: 'Unlit', p: {}, t: {} },
  Model: { sh: 'PawAIModel', p: { _BaseMap_ST: [1, 1, 0, 0], _BaseColor: [1, 1, 1, 1], _AlphaClip: 0, _Cutoff: 0.5, _Sway: 0, _Trunk: 0.25, _Flutter: 0, _PetPush: 0, _BakedWind: 0, _ModelMinY: 0, _ModelHeight: 1, _Translucency: 0, _Gloss: 0.1, _Wrap: 0.3, _Glow: 0 }, t: {} },
  LitTex: { sh: 'PawAIModel', p: { _BaseMap_ST: [1, 1, 0, 0], _BaseColor: [1, 1, 1, 1], _AlphaClip: 0, _Cutoff: 0.5, _Sway: 0, _Trunk: 0.25, _Flutter: 0, _PetPush: 0, _BakedWind: 0, _ModelMinY: 0, _ModelHeight: 1, _Translucency: 0, _Gloss: 0.05, _Wrap: 0, _Glow: 0 }, t: {} },   // đồ vật URP Lit có ảnh: gần đúng
  Koi: { sh: 'PawAIKoi', p: {}, t: { _MainTex: 'Koi' }, two: true, blend: 'alpha', q: 5.5 },
  Critter: { sh: 'PawAICritter', p: { _BaseMap_ST: [1, 1, 0, 0], _BaseColor: [1, 1, 1, 1], _Bend: [0, 0, 0, 0], _Swing: [0, 0, 0, 0], _Knee: [0, 0, 0, 0], _Wrap: 0.35, _Gloss: 0.05 }, t: {} },
  Mist: { sh: 'PawAIMist', p: {}, t: { _NoiseTex: 'WaterNoise' }, two: true, blend: 'alpha', q: 5.8 },
  SunShaft: { sh: 'PawAISunShaft', p: { _Color: [1, 0.92, 0.72, 1], _Intensity: 0 }, t: {}, two: true, blend: 'pre1', q: 6 },
  Cine: { sh: 'PawAICine', p: {}, t: {}, two: true, blend: 'alpha', q: 2 },
  CineFloor: { sh: 'PawAICine', p: {}, t: {}, two: true, blend: 'alpha', q: 2.1 },
  Fx: { sh: 'GlowAdd', p: { _Gain: 1, _Hot: 1 }, t: { _MainTex: 'GlowAtlas' }, two: true, blend: 'pre', q: 9 },
};

window.shot = async function (name, camName, o = {}) {
  const S = JSON.parse(await text('/scene/' + name + '.json')), bin = await bytes('/scene/' + (S.main || name) + '.bin'), L = S.look;
  const W = o.w || 1080, H = o.h || 1920, T = o.time ?? S.time ?? 3.2;
  canvas.width = W; canvas.height = H;
  const bins = { '': bin }; for (const m of S.meshes) if (m.bin && !bins[m.bin]) bins[m.bin] = await bytes('/scene/' + m.bin + '.bin');   // phim: cảnh chung 1 file, mỗi khung 1 file con vật
  const shared = {}, share = (kind, at, len, f = '') => shared[f + at] || (shared[f + at] = buffer(kind, new Uint8Array(bins[f], at, len)));   // lưới dùng lại nhiều chỗ: 1 bộ đệm
  const meshes = S.meshes.map(m => ({ ...m, vb: share(gl.ARRAY_BUFFER, m.at, m.verts * 64, m.bin), ib: share(gl.ELEMENT_ARRAY_BUFFER, m.subs[0].at, m.subs.reduce((n, q) => n + q.count, 0) * 4, m.bin), subs: m.subs.map(q => ({ ...q, at: q.at - m.subs[0].at })) }));
  if (o.actors !== false) for (const a of S.actors || []) meshes.push(await actor(a));
  const cam = typeof camName === 'string' ? S.cams[camName] : camName;
  const V = view(cam.eye, cam.look, cam.up), P = persp(cam.fov, W / H, 0.3, S.far || 120), VP = mul(P, V);

  // bóng đổ của mặt trời
  const SM = 3072, sr = o.shadowRange || S.shadowRange || 15, c = o.shadowCenter || S.shadowCenter || [0, 0, 0], se = [c[0] + L.toSun[0] * 40, c[1] + L.toSun[1] * 40, c[2] + L.toSun[2] * 40];
  const SVP = mul(ortho(sr, 1, 90), view(se, c, Math.abs(L.toSun[1]) > 0.98 ? [0, 0, 1] : [0, 1, 0]));
  const st = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, st); gl.texImage2D(gl.TEXTURE_2D, 0, gl.DEPTH_COMPONENT32F, SM, SM, 0, gl.DEPTH_COMPONENT, gl.FLOAT, null);
  for (const [k, v] of [[gl.TEXTURE_MIN_FILTER, gl.NEAREST], [gl.TEXTURE_MAG_FILTER, gl.NEAREST], [gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE], [gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE]]) gl.texParameteri(gl.TEXTURE_2D, k, v);
  const sf = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, sf); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.TEXTURE_2D, st, 0); gl.drawBuffers([gl.NONE]); gl.readBuffer(gl.NONE);
  shadowProg = shadowProg || program(SHADOW_VS, SHADOW_FS, 'shadow');
  gl.viewport(0, 0, SM, SM); gl.enable(gl.DEPTH_TEST); gl.depthMask(true); gl.clear(gl.DEPTH_BUFFER_BIT); gl.disable(gl.CULL_FACE); gl.disable(gl.BLEND); gl.enable(gl.POLYGON_OFFSET_FILL); gl.polygonOffset(1.5, 2);
  const leafOf = m => (m.texs || {})._LeafTex ? ownTex(m.texs._LeafTex) : ownTex(LEAF);   // chỉ nạp ảnh lá khi cảnh có thẻ lá đổ bóng
  gl.useProgram(shadowProg.p); set(shadowProg, 'VP', SVP); gl.activeTexture(gl.TEXTURE0); gl.uniform1i(shadowProg.tex.leaf, 0);
  gl.bindTexture(gl.TEXTURE_2D, texs.white = texs.white || texture(1, 1, new Uint8Array([255, 255, 255, 255])));
  for (const m of meshes) if (m.cast) {
    if (m.subs.some(q => q.mat === 'Foliage')) { const t = await leafOf(m); gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, t); }
    bind(shadowProg, m); set(shadowProg, 'M', m.model); for (const q of m.subs) { set(shadowProg, 'cut', q.mat === 'Foliage' ? 0.45 : 0); gl.drawElements(gl.TRIANGLES, q.count, gl.UNSIGNED_INT, q.at); }
  }
  gl.disable(gl.POLYGON_OFFSET_FILL);

  // khung chính HDR + khử răng cưa 4×
  const mf = gl.createFramebuffer(), cr = gl.createRenderbuffer(), dr = gl.createRenderbuffer();
  gl.bindFramebuffer(gl.FRAMEBUFFER, mf);
  gl.bindRenderbuffer(gl.RENDERBUFFER, cr); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, 4, gl.RGBA16F, W, H); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.RENDERBUFFER, cr);
  gl.bindRenderbuffer(gl.RENDERBUFFER, dr); gl.renderbufferStorageMultisample(gl.RENDERBUFFER, 4, gl.DEPTH_COMPONENT24, W, H); gl.framebufferRenderbuffer(gl.FRAMEBUFFER, gl.DEPTH_ATTACHMENT, gl.RENDERBUFFER, dr);
  if (gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) throw new Error('khung HDR hỏng');
  gl.viewport(0, 0, W, H); gl.clearColor(L.fog[0], L.fog[1], L.fog[2], 1); gl.depthMask(true); gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
  gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL); gl.frontFace(gl.CW); gl.cullFace(gl.BACK);

  const near = (L.lights || []).map(l => ({ ...l, d: Math.hypot(l.at[0] - cam.look[0], l.at[2] - cam.look[2]) })).sort((a, b) => a.d - b.d).slice(0, 8), pos = new Float32Array(32), col = new Float32Array(32);
  near.forEach((l, i) => { pos.set([...l.at, 1 / (l.range * l.range)], i * 4); col.set([...l.color.slice(0, 3), 1], i * 4); });
  const globals = { _ScreenParams: [W, H, 1 + 1 / W, 1 + 1 / H], _PvLightPos: pos, _PvLightCol: col, _PvLightCount: near.length, _Time: [T / 20, T, T * 2, T * 3], unity_MatrixVP: VP, _WorldSpaceCameraPos: cam.eye, unity_FogParams: [L.fogStart, L.fogEnd, 1, 0], unity_FogColor: L.fog, _ProjZ: [-P[10], P[11], 0, 0],
    _MainLightPosition: [...L.toSun, 0], _MainLightColor: L.sun, _MainLightWorldToShadow: SVP, _MainLightShadowParams: [L.shadow, 1 / SM, 0.0012, 0],
    _AmbSky: L.ambSky, _AmbEquator: L.ambSide, _AmbGround: L.ambGround, ...L.globals, ...(o.globals || {}) };
  const draws = [];
  for (const m of meshes) { if (m.name.startsWith('Hidden') && !o.all) continue; for (const q of m.subs) if (!o.only || q.mat === o.only) draws.push({ m, q, d: MAT[q.mat] }); }
  draws.sort((a, b) => (a.d.q || 0) - (b.d.q || 0));
  for (const { m, q, d } of draws) {
    const sh = await shader(d.sh);
    gl.useProgram(sh.p);
    for (const [k, v] of Object.entries(globals)) set(sh, k, v);
    set(sh, 'unity_ObjectToWorld', m.model); set(sh, 'unity_WorldToObject', m.inv || (m.inv = invert(m.model)));
    for (const [k, v] of Object.entries({ ...sh.def, ...d.p, ...((L.mats || {})[q.mat] || {}), ...(m.props || {}) })) set(sh, k, v);
    if (m.tint) set(sh, '_BaseColor', m.tint);
    if (m.fur) { set(sh, '_FurColor', m.fur); set(sh, '_TintAmount', 1); }
    let unit = 0;
    for (const [k, loc] of Object.entries(sh.tex)) {
      gl.activeTexture(gl.TEXTURE0 + unit);
      const n = d.t[k], own = (m.texs || {})[k] || (L.texs || {})[k];
      gl.bindTexture(gl.TEXTURE_2D, k === '_MainLightShadowmapTexture' ? st : own ? await ownTex(own) : k === '_BaseMap' ? m.tex : n && n.startsWith('file:') ? await ownTex(n) : n === 'GlowAtlas' ? await gameTex('GlowAtlas', false, true) : n && n.startsWith('raw:') ? await gameTex(n.slice(4)) : n ? await gameTex(n, n === 'Cloud', n === 'Cloud') : await gameTex('Cloud', true, true));
      gl.uniform1i(loc, unit++);
    }
    if (d.two) gl.disable(gl.CULL_FACE); else gl.enable(gl.CULL_FACE);
    if (d.a2c) gl.enable(gl.SAMPLE_ALPHA_TO_COVERAGE); else gl.disable(gl.SAMPLE_ALPHA_TO_COVERAGE);
    if (d.blend) { gl.enable(gl.BLEND); gl.blendFunc(d.blend === 'alpha' ? gl.SRC_ALPHA : gl.ONE, d.blend === 'add' || d.blend === 'pre1' ? gl.ONE : gl.ONE_MINUS_SRC_ALPHA); gl.depthMask(!!d.depth); } else { gl.disable(gl.BLEND); gl.depthMask(true); }
    bind(sh, m);
    if (o.debug) { const r = {}; for (const [k, l] of Object.entries(sh.u)) r[k] = l.map(z => { const v = gl.getUniform(sh.p, z.loc); return v && v.length ? Array.from(v).map(x => +x.toFixed(2)).join(' ') : v; }); console.log(m.name, q.mat, q.count, JSON.stringify(sh.a), JSON.stringify(r)); }
    gl.drawElements(gl.TRIANGLES, q.count, gl.UNSIGNED_INT, q.at);
  }
  gl.depthMask(true); gl.disable(gl.SAMPLE_ALPHA_TO_COVERAGE);

  // hậu kỳ
  post = post || { pre: program(QUAD, PRE, 'pre'), down: program(QUAD, DOWN, 'down'), up: program(QUAD, UP, 'up'), fin: program(QUAD, FINAL, 'fin') };
  const hdr = target(W, H);
  gl.bindFramebuffer(gl.READ_FRAMEBUFFER, mf); gl.bindFramebuffer(gl.DRAW_FRAMEBUFFER, hdr.f); gl.blitFramebuffer(0, 0, W, H, 0, 0, W, H, gl.COLOR_BUFFER_BIT, gl.NEAREST);
  let w = W >> 1, h = H >> 1; const mips = [target(w, h)];
  pass(post.pre, mips[0], { t: hdr }, { th: 1.05 });
  for (let i = 1; i < 7; i++) { const a = mips[i - 1]; w = Math.max(2, w >> 1); h = Math.max(2, h >> 1); const b = target(w, h); pass(post.down, b, { t: a }, { px: [1 / a.w, 1 / a.h] }); mips.push(b); }
  let lo = mips[mips.length - 1];
  for (let i = mips.length - 2; i >= 0; i--) { const b = target(mips[i].w, mips[i].h); pass(post.up, b, { t: mips[i], lo }, { sc: 0.7 }); lo = b; }
  pass(post.fin, null, { t: hdr, b: lo }, { bi: L.bloom ?? 0.6, ex: 0.1, sat: 1 + (L.saturation ?? 8) / 100, vig: 0.18, asp: W / H });
  const e = gl.getError(); if (e) console.error('GL lỗi ' + e + ' ở ' + name);
  for (const m of meshes) { gl.deleteBuffer(m.vb); gl.deleteBuffer(m.ib); }
  for (const t of [hdr, ...mips]) { gl.deleteTexture(t.t); gl.deleteFramebuffer(t.f); }
  gl.deleteTexture(st);
  return VP;
};
window.ready = true;
