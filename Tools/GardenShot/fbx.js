// Đọc model FBX của vườn (Resources/Garden/**, vài con thú) ra lưới + cây phần theo trục Unity cho Tools/GardenShot:
//   THREE_DIR=<gói three> node Tools/GardenShot/fbx.js <thư mục ra> [lọc theo tên]
// Mỗi file → <thư mục ra>/<đường dẫn, "/" thành "__">.json + .bin (vị trí 3, pháp tuyến 3, uv 2 số thực mỗi đỉnh rồi chỉ số tam giác).
// File ra còn mới hơn FBX thì bỏ qua.
const http = require('http'), fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [out, filter] = process.argv.slice(2);
const res = path.resolve(__dirname, '../../Assets/PawAI/Resources');
const roots = { '/res/': res, '/three/': path.resolve(process.env.THREE_DIR || 'node_modules/three') };
const html = `<!doctype html><script type="importmap">{"imports":{"three":"/three/build/three.module.js","three/addons/":"/three/examples/jsm/"}}</script><script type="module">
import * as THREE from 'three';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';
import { mergeVertices } from 'three/addons/utils/BufferGeometryUtils.js';
const b64 = a => { const u = new Uint8Array(a.buffer, a.byteOffset, a.byteLength); let s = ''; for (let i = 0; i < u.length; i += 32768) s += String.fromCharCode(...u.subarray(i, i + 32768)); return btoa(s); };
window.dump = async url => {
  const root = await new FBXLoader().loadAsync(url); root.updateMatrixWorld(true);
  const nodes = [], v = new THREE.Vector3(), n = new THREE.Vector3(), nm = new THREE.Matrix3();
  root.traverse(o => {
    if (o === root || o.isBone) return;
    v.setFromMatrixPosition(o.matrixWorld);
    const at = [-v.x, v.y, v.z], node = { name: o.name, at };
    if (o.isMesh) {
      let g = o.geometry; for (const k of Object.keys(g.attributes)) if (!['position', 'normal', 'uv', 'skinIndex', 'skinWeight'].includes(k)) g.deleteAttribute(k);
      const groups = g.groups.length ? g.groups.slice() : null;
      if (!g.index) { g = mergeVertices(g, 1e-5); if (groups) g.groups = groups; }
      const P = g.attributes.position, N = g.attributes.normal, U = g.attributes.uv, V = new Float32Array(P.count * 8);
      nm.getNormalMatrix(o.matrixWorld);
      for (let i = 0; i < P.count; i++) {
        v.fromBufferAttribute(P, i); if (o.isSkinnedMesh) o.applyBoneTransform(i, v); v.applyMatrix4(o.matrixWorld);
        n.fromBufferAttribute(N, i).applyMatrix3(nm).normalize();
        V.set([-v.x - at[0], v.y - at[1], v.z - at[2], -n.x, n.y, n.z, U ? U.getX(i) : 0, U ? U.getY(i) : 0], i * 8);   // FBX tay phải → Unity tay trái (lật X)
      }
      const I = g.index.array, T = new Uint32Array(I.length);
      for (let i = 0; i < I.length; i += 3) { T[i] = I[i]; T[i + 1] = I[i + 2]; T[i + 2] = I[i + 1]; }
      const mats = (Array.isArray(o.material) ? o.material : [o.material]).map(m => m.name || 'Material');
      node.mesh = { verts: P.count, tris: T.length / 3, V: b64(V), T: b64(T), groups: (g.groups.length ? g.groups : [{ start: 0, count: T.length, materialIndex: 0 }]).map(q => ({ start: q.start, count: q.count, mat: q.materialIndex || 0 })), mats };
    }
    nodes.push(node);
  });
  return { nodes, unit: root.userData.unitScaleFactor || 0 };
};
window.ready = true;
</script>`;
const server = http.createServer((q, r) => {
  const u = decodeURIComponent(q.url.split('?')[0]);
  if (u === '/') { r.writeHead(200, { 'content-type': 'text/html' }); return r.end(html); }
  const k = Object.keys(roots).find(p => u.startsWith(p)), f = k && path.join(roots[k], u.slice(k.length));
  if (!f || !f.startsWith(roots[k]) || !fs.existsSync(f)) { r.writeHead(404); return r.end(); }
  r.writeHead(200, { 'content-type': f.endsWith('.js') ? 'text/javascript' : 'application/octet-stream' }); fs.createReadStream(f).pipe(r);
});
const list = d => fs.readdirSync(path.join(res, d), { withFileTypes: true }).flatMap(e => e.isDirectory() ? list(d + '/' + e.name) : e.name.endsWith('.fbx') ? [d + '/' + e.name.slice(0, -4)] : []);
(async () => {
  fs.mkdirSync(out, { recursive: true });
  const all = [...list('Garden'), 'Pets/Species/Cat_Baby', 'Pets/Species/Cat_Teen'].filter(n => fs.existsSync(path.join(res, n + '.fbx')) && (!filter || n.includes(filter)));
  const todo = all.filter(n => { const f = path.join(out, n.replace(/\//g, '__') + '.json'); return !fs.existsSync(f) || fs.statSync(f).mtimeMs < fs.statSync(path.join(res, n + '.fbx')).mtimeMs; });
  if (!todo.length) { console.log('model: ' + all.length + ' file, không có gì mới'); return; }
  await new Promise(ok => server.listen(0, '127.0.0.1', ok));
  const br = await chromium.launch(), p = await br.newPage();
  p.on('pageerror', e => console.log('LỖI', e.message));
  await p.goto('http://127.0.0.1:' + server.address().port + '/');
  await p.waitForFunction('window.ready === true', null, { timeout: 60000 });
  for (const n of todo) {
    const d = await p.evaluate(x => window.dump(x), '/res/' + n + '.fbx'), base = path.join(out, n.replace(/\//g, '__'));
    const bin = []; let at = 0, tris = 0;
    for (const o of d.nodes) if (o.mesh) { const V = Buffer.from(o.mesh.V, 'base64'), T = Buffer.from(o.mesh.T, 'base64'); o.mesh.V = at; at += V.length; o.mesh.T = at; at += T.length; bin.push(V, T); tris += o.mesh.tris; }
    fs.writeFileSync(base + '.bin', Buffer.concat(bin)); fs.writeFileSync(base + '.json', JSON.stringify(d));
    console.log(n, tris, 'tam giác', d.nodes.map(o => o.name).slice(0, 8).join(' '), 'unit', d.unit);
  }
  await br.close(); server.close();
})();
