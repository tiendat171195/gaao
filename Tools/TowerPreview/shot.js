// Chụp cảnh 3D: node Tools/TowerPreview/shot.js <thư mục cảnh> <thư mục GLSL> <tên cảnh>:<camera>[:rộng x cao] ... (ảnh ghi vào thư mục cảnh)
// PAGES = số trang tô cùng lúc (mặc định 4). Cần biến THREE_DIR = thư mục gói three (npm i three) để đọc model FBX.
const http = require('http'), fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const [scene, glsl, ...shots] = process.argv.slice(2);
const roots = { '/scene/': path.resolve(scene), '/glsl/': path.resolve(glsl), '/res/': path.resolve(__dirname, '../../Assets/PawAI/Resources'), '/three/': path.resolve(process.env.THREE_DIR || 'node_modules/three'), '/tool/': __dirname };
const html = `<!doctype html><meta charset="utf-8"><style>body{margin:0;background:#000}canvas{display:block}</style><canvas id="c"></canvas>
<script type="importmap">{"imports":{"three":"/three/build/three.module.js","three/addons/":"/three/examples/jsm/"}}</script><script type="module" src="/tool/engine.js"></script>`;
const type = f => f.endsWith('.js') ? 'text/javascript' : f.endsWith('.jpg') ? 'image/jpeg' : f.endsWith('.png') ? 'image/png' : 'application/octet-stream';
const server = http.createServer((q, r) => {
  const u = decodeURIComponent(q.url.split('?')[0]);
  if (u === '/') { r.writeHead(200, { 'content-type': 'text/html' }); return r.end(html); }
  const k = Object.keys(roots).find(p => u.startsWith(p)), f = k && path.join(roots[k], u.slice(k.length));
  if (!f || !f.startsWith(roots[k]) || !fs.existsSync(f)) { r.writeHead(404); return r.end(); }
  r.writeHead(200, { 'content-type': type(f) }); fs.createReadStream(f).pipe(r);
});
(async () => {
  await new Promise(ok => server.listen(0, '127.0.0.1', ok));
  const br = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const queue = shots.slice(); let bad = 0;
  await Promise.all(Array.from({ length: Math.min(+process.env.PAGES || 4, queue.length) }, async () => {
    const p = await br.newPage({ viewport: { width: 1080, height: 1920 } });
    p.on('pageerror', e => { bad++; console.log('LỖI', e.message); }); p.on('console', m => { if (m.type() === 'error') console.log('LỖI', m.text()); });
    await p.goto('http://127.0.0.1:' + server.address().port + '/');
    await p.waitForFunction('window.ready === true', null, { timeout: 60000 });
    while (queue.length) {
      const [name, cam, size] = queue.shift().split(':'), [w, h] = (size || '1080x1920').split('x').map(Number), t0 = Date.now();
      try {
        await p.evaluate(([n, c, w, h]) => window.shot(n, c, { w, h }), [name, cam, w, h]);
        const data = await p.evaluate(() => document.getElementById('c').toDataURL('image/png'));
        const f = path.join(scene, name + '_' + cam + '.png');
        fs.writeFileSync(f, Buffer.from(data.split(',')[1], 'base64'));
        console.log('ảnh', f, ((Date.now() - t0) / 1000).toFixed(1) + 's');
      } catch (e) { bad++; console.log('LỖI', name, cam, e.message.slice(0, 700)); }
    }
    await p.close();
  }));
  await br.close(); server.close(); process.exit(bad ? 1 : 0);
})();
