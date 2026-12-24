// Tô các cảnh UI (JSON do Tools/UiPreview ghi) thành PNG bằng Chromium: node Tools/UiPreview/shot.js <thư mục> [tên cảnh...]
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');
const dir = path.resolve(process.argv[2] || 'ui-out');
const only = process.argv.slice(3);
const fonts = path.resolve(__dirname, '../../Assets/PawAI/Resources/Fonts');

const page = `<!doctype html><meta charset="utf-8"><style>
@font-face{font-family:Title;src:url("file://${fonts}/PawAI-Title.ttf")}
@font-face{font-family:Body;src:url("file://${fonts}/PawAI-Body.ttf")}
body{margin:0;background:#000}canvas{display:block}</style><canvas id="c"></canvas><script>
const cache = new Map();
async function img(src) {
  if (!cache.has(src)) cache.set(src, new Promise((ok, no) => { const i = new Image(); i.onload = () => ok(i); i.onerror = () => no(new Error('thiếu ' + src)); i.src = src; }));
  return cache.get(src);
}
const rgba = c => 'rgba(' + c.slice(0, 3).map(v => Math.round(v * 255)).join(',') + ',' + c[3] + ')';
function tint(i, w, h, c, draw) {          // vẽ hình (trắng / màu) rồi nhân màu
  const t = document.createElement('canvas'); t.width = Math.max(1, w); t.height = Math.max(1, h);
  const g = t.getContext('2d'); draw(g);
  g.globalCompositeOperation = 'multiply'; g.fillStyle = 'rgb(' + c.slice(0, 3).map(v => Math.round(v * 255)).join(',') + ')';
  const m = document.createElement('canvas'); m.width = t.width; m.height = t.height; m.getContext('2d').drawImage(t, 0, 0);
  g.fillRect(0, 0, t.width, t.height);
  g.globalCompositeOperation = 'destination-in'; g.drawImage(m, 0, 0);
  return t;
}
function layout(g, o, size) {
  g.font = size + 'px ' + o.font;
  const mt = g.measureText('Ấgy'), lh = (mt.fontBoundingBoxAscent + mt.fontBoundingBoxDescent) * (o.ls || 1), lines = [];
  for (const para of o.text.split('\\n')) {
    if (!o.wrap) { lines.push(para); continue; }
    let cur = '';
    for (const w of para.split(' ')) {
      const t = cur ? cur + ' ' + w : w;
      if (cur && g.measureText(t).width > o.r[2] + 0.5) { lines.push(cur); cur = w; } else cur = t;
    }
    lines.push(cur);
  }
  let wide = 0; for (const l of lines) wide = Math.max(wide, g.measureText(l).width);
  return { lines, lh, asc: mt.fontBoundingBoxAscent, h: lh * lines.length, wide };
}
window.render = async function (scene, base) {
  await Promise.all(['Title', 'Body'].map(f => document.fonts.load('40px ' + f)));
  const S = scene.pxW / scene.w, cv = document.getElementById('c'), W = scene.w, H = scene.h;
  cv.width = scene.pxW; cv.height = scene.pxH;
  const g = cv.getContext('2d'); g.textBaseline = 'alphabetic';
  g.fillStyle = '#5b6a86'; g.fillRect(0, 0, cv.width, cv.height);
  if (scene.backdrop) { const b = await img(base + scene.backdrop); cache.delete(base + scene.backdrop); g.drawImage(b, 0, 0, cv.width, cv.height); }
  for (const o of scene.items) {
    g.save();
    if (o.clip) { g.beginPath(); g.rect(o.clip[0] * S, (H - o.clip[3]) * S, (o.clip[2] - o.clip[0]) * S, (o.clip[3] - o.clip[1]) * S); g.clip(); }
    const [a, b, c, d, e, f] = o.m;        // gốc dưới trái, y lên → gốc trên trái, y xuống
    g.setTransform(a * S, -b * S, -c * S, d * S, e * S, (H - f) * S);
    let [x, y, w, h] = o.r; y = -(y + h);  // khung trong hệ y xuống
    if (o.t === 'img') {
      if (w < 0.01 || h < 0.01) { g.restore(); continue; }
      if (o.type === 3) {
        const [method, amt, origin] = o.fill;
        g.beginPath();
        if (method === 0) g.rect(origin ? x + w * (1 - amt) : x, y, w * amt, h);
        else if (method === 1) g.rect(x, origin ? y : y + h * (1 - amt), w, h * amt);
        else { const cx = x + w / 2, cy = y + h / 2, st = [Math.PI / 2, 0, -Math.PI / 2, Math.PI][origin], cw = o.fill[3]; g.moveTo(cx, cy); g.arc(cx, cy, w + h, st, st + (cw ? 1 : -1) * Math.PI * 2 * amt, !cw); g.closePath(); }
        g.clip();
      }
      if (!o.s) { g.fillStyle = rgba(o.c); g.fillRect(x, y, w, h); g.restore(); continue; }
      const i = await img(base + o.s), B = o.b || [0, 0, 0, 0], sc = Math.max(0.05, Math.hypot(a, b) * S), sy = Math.max(0.05, Math.hypot(c, d) * S);
      g.globalAlpha = o.c[3];
      const sliced = (o.type === 1 || o.type === 3) && (B[0] || B[1] || B[2] || B[3]);
      const pw = Math.min(4096, Math.ceil(w * sc)), ph = Math.min(4096, Math.ceil(h * sy));
      if (sliced) {
        const t = tint(i, pw, ph, o.c, q => {
          let L = B[0] / o.k * sc, D = B[1] / o.k * sy, R = B[2] / o.k * sc, T = B[3] / o.k * sy;
          if (L + R > pw) { const z = pw / (L + R); L *= z; R *= z; } if (T + D > ph) { const z = ph / (T + D); T *= z; D *= z; }
          const X = [0, Math.round(L), Math.round(pw - R), pw], Y = [0, Math.round(T), Math.round(ph - D), ph];
          const U = [0, B[0], o.sw - B[2], o.sw], V = [0, B[3], o.sh - B[1], o.sh];
          for (let r = 0; r < 3; r++) for (let k = 0; k < 3; k++)
            if (X[k + 1] > X[k] && Y[r + 1] > Y[r]) {   // dải giữa có thể rộng 0 điểm ảnh (viền ăn hết hình): lấy đúng 1 cột / hàng ở mép
              const zu = U[k + 1] <= U[k], zv = V[r + 1] <= V[r];
              q.drawImage(i, zu ? U[k] - 1 : U[k], zv ? V[r] - 1 : V[r], zu ? 1 : U[k + 1] - U[k], zv ? 1 : V[r + 1] - V[r], X[k], Y[r], X[k + 1] - X[k], Y[r + 1] - Y[r]);
            }
        });
        g.drawImage(t, x, y, w, h);
      } else if (o.type === 2) {
        const t = tint(i, o.sw, o.sh, o.c, q => q.drawImage(i, 0, 0));
        const p = g.createPattern(t, 'repeat'); p.setTransform(new DOMMatrix([1 / o.k, 0, 0, 1 / o.k, x, y + h])); g.fillStyle = p; g.fillRect(x, y, w, h);
      } else {
        if (o.aspect) { const ar = o.sw / o.sh; if (w / h > ar) { const nw = h * ar; x += (w - nw) / 2; w = nw; } else { const nh = w / ar; y += (h - nh) / 2; h = nh; } }
        const t = tint(i, o.sw, o.sh, o.c, q => q.drawImage(i, 0, 0));
        g.imageSmoothingQuality = 'high'; g.drawImage(t, x, y, w, h);
      }
    } else {
      let size = o.size, L;
      if (o.fit) { size = o.fit[1]; for (; size > o.fit[0]; size--) { L = layout(g, o, size); if (L.h <= h + 0.5 && L.wide <= w + 0.5) break; } }
      L = layout(g, o, size);
      const col = o.align % 3, row = Math.floor(o.align / 3);
      const y0 = row === 0 ? y : row === 1 ? y + (h - L.h) / 2 : y + h - L.h;
      const put = (dx, dy, c) => {
        g.fillStyle = rgba(c);
        L.lines.forEach((l, n) => { const lw = g.measureText(l).width; g.fillText(l, (col === 0 ? x : col === 1 ? x + (w - lw) / 2 : x + w - lw) + dx, y0 + n * L.lh + L.asc - dy); });
      };
      for (const q of (o.fx || []).slice().reverse()) if (q.o) for (const [p, r] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) put(q.x * p, q.y * r, q.c); else put(q.x, q.y, q.c);
      put(0, 0, o.c);
    }
    g.restore();
  }
};
</script>`;

(async () => {
  const html = path.join(dir, '_page' + process.pid + '.html');
  fs.writeFileSync(html, page);
  const names = fs.readdirSync(dir).filter(f => f.endsWith('.json')).map(f => f.slice(0, -5)).filter(n => !only.length || only.includes(n));
  const br = await chromium.launch({ args: ['--allow-file-access-from-files'] });
  await Promise.all(names.map(async n => {
    const scene = JSON.parse(fs.readFileSync(path.join(dir, n + '.json'), 'utf8'));
    const p = await br.newPage({ viewport: { width: scene.pxW, height: scene.pxH }, deviceScaleFactor: 1 });
    p.on('pageerror', e => console.log('LỖI', n, e.message)); p.on('console', m => { if (m.type() === 'error') console.log('LỖI', n, m.text()); });
    await p.goto('file://' + html);
    await p.evaluate(([s, b]) => window.render(s, b), [scene, 'file://' + dir + '/']);
    await p.locator('#c').screenshot({ path: path.join(dir, n + '.png') });
    await p.close();
    console.log('ảnh', path.join(dir, n + '.png'));
  }));
  await br.close();
  fs.unlinkSync(html);
})();
