// Đọc lưới + xương của model thú (FBX) cho Tools/UiPreview: node Tools/TowerPreview/rig.js <thư mục ra> <tên model> ... → <tên>.json
// (đỉnh đã đổi sang trục Unity, cao 1, chân ở gốc như engine.js đặt model; xương ăn nhiều nhất của từng đỉnh; chỗ đứng của từng xương).
// Cần biến THREE_DIR = thư mục gói three (như shot.js).
const http = require('http'), fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [out, ...names] = process.argv.slice(2);
const roots = { '/res/': path.resolve(__dirname, '../../Assets/PawAI/Resources/Pets/Species'), '/three/': path.resolve(process.env.THREE_DIR || 'node_modules/three') };
const html = `<!doctype html><script type="importmap">{"imports":{"three":"/three/build/three.module.js","three/addons/":"/three/examples/jsm/"}}</script><script type="module">
import * as THREE from 'three';
import { FBXLoader } from 'three/addons/loaders/FBXLoader.js';
window.rig = async name => {
  const root = await new FBXLoader().loadAsync('/res/' + name + '.fbx'); root.updateMatrixWorld(true);
  const V = [], B = [], bones = [], at = new Map(), v = new THREE.Vector3(), lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9];
  root.traverse(o => { if (o.isBone && !at.has(o.name)) { at.set(o.name, bones.length); v.setFromMatrixPosition(o.matrixWorld); bones.push({ name: o.name, pos: [-v.x, v.y, v.z] }); } });
  root.traverse(o => {
    if (!o.isMesh || /col|lid/i.test(o.name)) return;
    const P = o.geometry.attributes.position, I = o.geometry.attributes.skinIndex, W = o.geometry.attributes.skinWeight;
    for (let i = 0; i < P.count; i++) {
      v.fromBufferAttribute(P, i); if (o.isSkinnedMesh) o.applyBoneTransform(i, v); v.applyMatrix4(o.matrixWorld);
      const p = [-v.x, v.y, v.z]; for (let k = 0; k < 3; k++) { lo[k] = Math.min(lo[k], p[k]); hi[k] = Math.max(hi[k], p[k]); }
      V.push(...p);
      let best = -1, w = 0; if (I) for (let k = 0; k < 4; k++) { const q = W.getComponent(i, k); if (q > w) { w = q; best = I.getComponent(i, k); } }
      B.push(best < 0 ? -1 : at.get(o.skeleton.bones[best].name) ?? -1);
    }
  });
  const k = 1 / (hi[1] - lo[1]), c = [(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2], r = x => Math.round(x * 1e4) / 1e4;
  for (let i = 0; i < V.length; i++) V[i] = r((V[i] - c[i % 3]) * k);
  for (const b of bones) b.pos = b.pos.map((x, j) => r((x - c[j]) * k));
  return { name, verts: V, bone: B, bones };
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
(async () => {
  await new Promise(ok => server.listen(0, '127.0.0.1', ok));
  const br = await chromium.launch(), p = await br.newPage();
  p.on('pageerror', e => console.log('LỖI', e.message));
  await p.goto('http://127.0.0.1:' + server.address().port + '/');
  await p.waitForFunction('window.ready === true', null, { timeout: 60000 });
  fs.mkdirSync(out, { recursive: true });
  for (const n of names) {
    const d = await p.evaluate(x => window.rig(x), n);
    fs.writeFileSync(path.join(out, n + '.json'), JSON.stringify(d));
    console.log(n, d.verts.length / 3, 'đỉnh', d.bones.length, 'xương');
  }
  await br.close(); server.close();
})();
