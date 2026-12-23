"""Bộ đồ nghề dựng model vườn bằng code trong Blender (22/12): ghép khối vát cạnh (ván, đá, ngói, ống, khối tiện, tấm vải), mỗi khối nhớ
khung vân riêng + hạt giống, rồi tô ảnh màu bằng numpy theo từng ô ảnh: vân gỗ dọc thớ, đá, sơn bong, ngói gỗ, vải, sắt; cộng bóng khuất
(AO, bắn tia BVH), mép mòn sáng, chân dính đất, rêu ở mặt hứng mưa. Không dùng ảnh ngoài, không cần Cycles (bản Blender 4.0 Ubuntu nướng ra ảnh đen).

Tọa độ lúc dựng = Unity: x phải, y lên, z vào trong, mặt trước nhìn về -Z (phía camera vườn). Đơn vị mét.
Dùng trong garden_build.py. Mặt khối: thứ tự đỉnh tùy ý, tự lật cho hướng ra ngoài theo pháp tuyến đã cho.
"""
import bpy, math, os
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree


def rot(axis, deg):
    a = math.radians(deg)
    c, s = math.cos(a), math.sin(a)
    if axis == 'x':
        return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
    if axis == 'y':
        return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
    return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])


def norm(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


class Kit:
    """Gom các khối của 1 model. `part` = tên phần chuyển động riêng ('' = thân)."""

    def __init__(self, seed=1):
        self.V, self.N, self.L, self.S, self.F, self.FM, self.FE, self.FP = [], [], [], [], [], [], [], []
        self.n = 0
        self.rnd = np.random.RandomState(seed)
        self.part = ''
        self.pivot = {'': np.zeros(3)}
        self.mats = []

    def add(self, V, N, F, mat, L, E=None, seed=None, R=None, T=None):
        V, N = np.asarray(V, float), np.asarray(N, float)
        if R is not None:
            V, N = V @ np.asarray(R).T, N @ np.asarray(R).T
        if T is not None:
            V = V + np.asarray(T, float)
        if mat not in self.mats:
            self.mats.append(mat)
        k = self.mats.index(mat)
        s = self.rnd.rand() if seed is None else seed
        for i, f in enumerate(F):
            p = V[f]
            g = np.cross(p[1] - p[0], p[2] - p[0])
            if len(f) > 3:
                g = g + np.cross(p[2] - p[0], p[3] - p[0])
            if g @ N[f].sum(0) < 0:
                f = f[::-1]
            self.F.append([a + self.n for a in f])
            self.FM.append(k)
            self.FE.append(0.0 if E is None else E[i])
            self.FP.append(self.part)
        self.V.append(V); self.N.append(N); self.L.append(np.asarray(L, float)); self.S.append(np.full(len(V), s))
        self.n += len(V)

    # ---------------------------------------------------------------- khối
    def box(self, size, mat, T=(0, 0, 0), R=None, bevel=0.008, grain=0, jit=0.0, warp=None, seed=None, taper=1.0):
        """Hộp vát cạnh. `grain` = trục của thớ gỗ trong khung hộp (0 x, 1 y, 2 z). `jit` = xô lệch 8 góc (m). `taper` = đầu +grain nhỏ lại."""
        h = np.asarray(size, float) / 2
        b = min(bevel, h.min() * 0.6)
        V, N, key = [], [], []
        for a in range(3):
            u, v = (a + 1) % 3, (a + 2) % 3
            for s in (-1, 1):
                for su in (-1, 1):
                    for sv in (-1, 1):
                        p = np.zeros(3); p[a] = s * h[a]; p[u] = su * (h[u] - b); p[v] = sv * (h[v] - b)
                        q = np.zeros(3); q[a] = s
                        c = [0, 0, 0]; c[a] = s; c[u] = su; c[v] = sv
                        V.append(p); N.append(q); key.append((a, tuple(c)))
        V, N = np.array(V), np.array(N)
        idx = {k: i for i, k in enumerate(key)}
        corners = [(x, y, z) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)]
        if jit > 0:
            off = {c: self.rnd.uniform(-jit, jit, 3) for c in corners}
            V = V + np.array([off[k[1]] for k in key])
        F, E = [], []
        for a in range(3):
            u, v = (a + 1) % 3, (a + 2) % 3
            for s in (-1, 1):
                def at(su, sv, a=a, u=u, v=v, s=s):
                    c = [0, 0, 0]; c[a] = s; c[u] = su; c[v] = sv
                    return idx[(a, tuple(c))]
                F.append([at(-1, -1), at(1, -1), at(1, 1), at(-1, 1)]); E.append(0.0)
        if b > 1e-5:
            for a in range(3):          # cạnh chạy dọc trục a, giữa mặt u và mặt v
                u, v = (a + 1) % 3, (a + 2) % 3
                for su in (-1, 1):
                    for sv in (-1, 1):
                        c0 = [0, 0, 0]; c0[a] = -1; c0[u] = su; c0[v] = sv
                        c1 = list(c0); c1[a] = 1
                        F.append([idx[(u, tuple(c0))], idx[(u, tuple(c1))], idx[(v, tuple(c1))], idx[(v, tuple(c0))]]); E.append(1.0)
            for c in corners:
                F.append([idx[(0, c)], idx[(1, c)], idx[(2, c)]]); E.append(1.0)
        L = V[:, [grain, (grain + 1) % 3, (grain + 2) % 3]].copy()
        if taper != 1.0:
            t = (V[:, grain] / h[grain] + 1) / 2
            k = 1 + (taper - 1) * t
            for o in ((grain + 1) % 3, (grain + 2) % 3):
                V[:, o] *= k
        if warp is not None:
            V = warp(V)
        self.add(V, N, F, mat, L, E, seed, R, T)

    def beam(self, a, b, w, t, mat, up=(0, 1, 0), bevel=0.006, over=0.0, jit=0.0, taper=1.0, seed=None):
        """Thanh gỗ từ a tới b: rộng w (ngang), dày t (theo `up`)."""
        a, b = np.asarray(a, float), np.asarray(b, float)
        d = b - a
        ln = np.linalg.norm(d)
        x = d / ln
        y = np.asarray(up, float) - x * (np.asarray(up, float) @ x)
        if np.linalg.norm(y) < 1e-4:
            y = np.array([0, 0, 1.0]) - x * x[2]
        y = norm(y)
        z = np.cross(x, y)
        self.box((ln + over * 2, t, w), mat, (a + b) / 2, np.stack([x, y, z], 1), bevel, 0, jit, None, seed, taper)

    def sweep(self, path, w, t, mat, side=(0, 0, 1), seed=None):
        """Thanh cong liền một mạch theo path: mặt cắt chữ nhật rộng w (theo `side`), dày t. Dùng khi ghép nhiều `beam` để lộ khe ở khớp."""
        P, z = np.asarray(path, float), norm(np.asarray(side, float))
        n = len(P)
        seg = [norm(P[i + 1] - P[i]) for i in range(n - 1)]
        out = []
        for i in range(n):
            a, b = seg[max(0, i - 1)], seg[min(n - 2, i)]
            q = norm(np.cross(a + b, z))
            out.append(q / max(0.5, q @ norm(np.cross(b, z))))       # cắt vát ở khớp
        run = np.concatenate([[0], np.cumsum(np.linalg.norm(P[1:] - P[:-1], axis=1))])
        s = self.rnd.rand() if seed is None else seed
        for u, v, across in (((1, -1), (1, 1), w), ((-1, 1), (-1, -1), w), ((1, 1), (-1, 1), t), ((-1, -1), (1, -1), t)):
            V, N, L = [], [], []
            for i in range(n):
                for k, (ho, hz) in enumerate((u, v)):
                    V.append(P[i] + out[i] * ho * t / 2 + z * hz * w / 2)
                    N.append(norm(out[i]) * (u[0] if u[0] == v[0] else 0) + z * (u[1] if u[1] == v[1] else 0))
                    L.append((run[i], k * across, 0.0))
            self.add(V, N, [[2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2] for i in range(n - 1)], mat, L, None, s)
        for i, q in ((0, -seg[0]), (n - 1, seg[-1])):
            V = [P[i] + out[i] * ho * t / 2 + z * hz * w / 2 for ho, hz in ((1, -1), (1, 1), (-1, 1), (-1, -1))]
            self.add(V, [q] * 4, [[0, 1, 2, 3]], mat, [(run[i], 0, 0), (run[i], w, 0), (run[i], w, t), (run[i], 0, t)], [1.0], s)

    def lathe(self, prof, sides, mat, T=(0, 0, 0), R=None, smooth=True, cap=(True, True), scale=(1, 1), shape=None, a0=0.0, warp=None):
        """Khối tiện quanh trục y: prof = [(bán kính, cao)...] từ dưới lên. `shape(góc, i)` = hệ số bán kính."""
        prof = [np.array(p, float) for p in prof]
        V, N, L, F, E = [], [], [], [], []
        run = np.concatenate([[0], np.cumsum([np.linalg.norm(prof[i + 1] - prof[i]) for i in range(len(prof) - 1)])])
        for i in range(len(prof) - 1):
            p0, p1 = prof[i], prof[i + 1]
            d = p1 - p0
            nn = norm(np.array([d[1], -d[0]]))
            def pn(j):
                if not smooth:
                    return nn
                acc = np.zeros(2)
                for q in (j - 1, j):
                    if 0 <= q < len(prof) - 1:
                        e = prof[q + 1] - prof[q]
                        m = norm(np.array([e[1], -e[0]]))
                        if m @ nn > 0.6:
                            acc += m
                return norm(acc) if np.linalg.norm(acc) > 1e-6 else nn
            n0, n1 = pn(i), pn(i + 1)
            for k in range(sides):
                base = len(V)
                for (kk, p, q, r) in ((k, p0, n0, run[i]), (k + 1, p0, n0, run[i]), (k + 1, p1, n1, run[i + 1]), (k, p1, n1, run[i + 1])):
                    a = a0 + kk * 2 * math.pi / sides
                    an = a if smooth else a0 + (k + 0.5) * 2 * math.pi / sides
                    s = shape(a, i if p is p0 else i + 1) if shape else 1.0
                    V.append((math.cos(a) * p[0] * scale[0] * s, p[1], math.sin(a) * p[0] * scale[1] * s))
                    N.append((math.cos(an) * q[0], q[1], math.sin(an) * q[0]))
                    L.append((r, kk / sides * 2 * math.pi * max(p0[0], p1[0]), p[0]))
                F.append([base, base + 1, base + 2, base + 3]); E.append(0.0)
        for top, on in ((0, cap[0]), (1, cap[1])):
            p = prof[-1] if top else prof[0]
            if not on or p[0] < 1e-4:
                continue
            base = len(V)
            for k in range(sides):
                a = a0 + k * 2 * math.pi / sides
                s = shape(a, len(prof) - 1 if top else 0) if shape else 1.0
                q = (math.cos(a) * p[0] * scale[0] * s, p[1], math.sin(a) * p[0] * scale[1] * s)
                V.append(q); N.append((0, 1 if top else -1, 0)); L.append((q[0], q[2], q[1]))
            F.append(list(range(base, base + sides))); E.append(0.0)
        V = np.array(V, float)
        if warp is not None:
            V = warp(V)
        self.add(V, norm(np.array(N)), F, mat, L, E, None, R, T)

    def tube(self, path, radii, sides, mat, seed=None, cap=True, squash=1.0, capmat=None):
        path = np.asarray(path, float)
        n = len(path)
        t = norm(np.array([path[min(i + 1, n - 1)] - path[max(i - 1, 0)] for i in range(n)]))
        ref = np.array([0, 1.0, 0]) if abs(t[0][1]) < 0.9 else np.array([1.0, 0, 0])
        u = norm(np.cross(ref, t[0]))
        run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))])
        V, N, L, F = [], [], [], []
        for i in range(n):
            u = norm(u - t[i] * (u @ t[i]))
            w = np.cross(t[i], u)
            r = radii[i] if hasattr(radii, '__len__') else radii
            for k in range(sides + 1):
                a = k * 2 * math.pi / sides
                d = u * math.cos(a) + w * math.sin(a) * squash
                V.append(path[i] + d * r); N.append(norm(d)); L.append((run[i], math.cos(a) * r, math.sin(a) * r))
        m = sides + 1
        for i in range(n - 1):
            for k in range(sides):
                F.append([i * m + k, i * m + k + 1, (i + 1) * m + k + 1, (i + 1) * m + k])
        s0 = self.rnd.rand() if seed is None else seed
        self.add(V, N, F, mat, L, None, s0)
        if cap:
            for i, s in ((0, -1), (n - 1, 1)):
                self.add([V[i * m + k] for k in range(sides)], [t[i] * s] * sides, [list(range(sides))], capmat or mat, [(0.0, L[i * m + k][1], L[i * m + k][2]) for k in range(sides)], None, s0)

    def prism(self, poly, depth, mat, T=(0, 0, 0), R=None, grain=1, seed=None):
        """Tấm phẳng hình đa giác trong mặt xy, dày `depth` theo z."""
        p = np.asarray(poly, float)
        n = len(p)
        V = [(x, y, -depth / 2) for x, y in p] + [(x, y, depth / 2) for x, y in p]
        N = [(0, 0, -1)] * n + [(0, 0, 1)] * n
        F = [list(range(n)), list(range(n, 2 * n))]
        c = p.mean(0)
        for i in range(n):
            j = (i + 1) % n
            e = p[j] - p[i]
            q = norm(np.array([e[1], -e[0], 0.0]))
            if q[:2] @ ((p[i] + p[j]) / 2 - c) < 0:
                q = -q
            b = len(V)
            V += [(*p[i], -depth / 2), (*p[j], -depth / 2), (*p[j], depth / 2), (*p[i], depth / 2)]
            N += [q] * 4
            F.append([b, b + 1, b + 2, b + 3])
        V = np.array(V)
        self.add(V, N, F, mat, V[:, [grain, (grain + 1) % 3, (grain + 2) % 3]], None, seed, R, T)

    def sheet(self, P, mat, seed=None, thick=0.004):
        """Tấm vải: lưới điểm P[i][j] (3D), 2 mặt."""
        P = np.asarray(P, float)
        a, b = P.shape[:2]
        du = np.gradient(P, axis=0); dv = np.gradient(P, axis=1)
        n = norm(np.cross(du, dv))
        L = np.stack(np.meshgrid(np.linspace(0, 1, a), np.linspace(0, 1, b), indexing='ij') + [np.zeros((a, b))], -1)
        F = [[i * b + j, (i + 1) * b + j, (i + 1) * b + j + 1, i * b + j + 1] for i in range(a - 1) for j in range(b - 1)]
        s = self.rnd.rand() if seed is None else seed
        for side in (1, -1):
            self.add((P + n * side * thick / 2).reshape(-1, 3), (n * side).reshape(-1, 3), F, mat, L.reshape(-1, 3), None, s)

    def rock(self, size, mat, T, R=None, cuts=9, seed=None):
        """Đá tự nhiên: khối cầu bị nhiều mặt phẳng cắt."""
        s = 3
        V, F = _geodesic(s)
        for _ in range(cuts):
            d = norm(self.rnd.normal(size=3)); k = self.rnd.uniform(0.62, 0.9)
            over = np.maximum(0, V @ d - k)
            V = V - over[:, None] * d * 0.92
        N = np.zeros_like(V)
        for f in F:
            g = np.cross(V[f[1]] - V[f[0]], V[f[2]] - V[f[0]])
            g = g if g @ V[f].mean(0) > 0 else -g
            for i in f:
                N[i] += g
        h = np.asarray(size, float) / 2
        self.add(V * h, norm(norm(N) / h), F, mat, V * h, None, seed, R, T)


def _geodesic(f):
    t = (1 + 5 ** 0.5) / 2
    v = norm(np.array([(-1, t, 0), (1, t, 0), (-1, -t, 0), (1, -t, 0), (0, -1, t), (0, 1, t), (0, -1, -t), (0, 1, -t), (t, 0, -1), (t, 0, 1), (-t, 0, -1), (-t, 0, 1)], float))
    tri = [(0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11), (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8), (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9), (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)]
    P, F, key = [], [], {}
    def at(p):
        p = norm(p); k = tuple(np.round(p, 5))
        if k not in key:
            key[k] = len(P); P.append(p)
        return key[k]
    for a, b, c in tri:
        g = {}
        for i in range(f + 1):
            for j in range(f + 1 - i):
                g[i, j] = at(v[a] * (f - i - j) + v[b] * i + v[c] * j)
        for i in range(f):
            for j in range(f - i):
                F.append([g[i, j], g[i + 1, j], g[i, j + 1]])
                if i + j < f - 1:
                    F.append([g[i + 1, j], g[i + 1, j + 1], g[i, j + 1]])
    return np.array(P), F


# -------------------------------------------------------------------------------------- nhiễu
def _h(i, j, k, s):
    n = (i * 73856093) ^ (j * 19349663) ^ (k * 83492791) ^ (s * 2654435761)
    n = (n ^ (n >> 13)) * 1274126177 & 0xffffffff
    return ((n ^ (n >> 16)) & 0xffffff) / 16777215.0


def noise(P, s=0):
    """Nhiễu mượt 0..1 theo điểm 3D."""
    P = np.asarray(P, float) + 311.7
    i = np.floor(P).astype(np.int64)
    f = P - i
    f = f * f * (3 - 2 * f)
    o = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                w = (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
                o = o + w * _h(i[:, 0] + a, i[:, 1] + b, i[:, 2] + c, s)
    return o


def fbm(P, oct=3, s=0):
    o, a, t = 0, 0.5, 0
    for k in range(oct):
        o = o + a * noise(np.asarray(P) * 2 ** k, s + k); t += a; a *= 0.5
    return o / t


def step(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def hexc(h):
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def mix(a, b, t):
    t = np.asarray(t)
    if t.ndim == 1:
        t = t[:, None]
    return a + (b - a) * t


class Tx:
    """Dữ liệu từng ô ảnh của 1 loại chất liệu: P chỗ trong model, L khung vân, N pháp tuyến, S hạt giống khối, E mép vát, A bóng khuất."""
    pass


def wood(t, dark, mid, light, rings=95, gray=0.25, wear=0.22, vary=0.16, moss=0.0):
    """Gỗ: vòng năm kéo dài theo thớ, sợi mảnh, mắt gỗ, vết nứt; mép vát sáng, bạc màu theo mưa nắng."""
    s = t.S
    L = t.L.copy()
    L[:, 0] += s * 37.0
    cy, cz = (np.modf(s * 13.7)[0] - 0.5) * 0.5, 0.06 + np.modf(s * 29.3)[0] * 0.22
    bend = (fbm(L * [1.6, 9, 9], 2, 3) - 0.5) * 0.05
    # mắt gỗ: vài chỗ thớ uốn quanh
    kx = np.floor(L[:, 0] / 0.55)
    kr = _h(kx.astype(np.int64), (s * 999).astype(np.int64), np.zeros(len(s), np.int64), 5)
    kd = np.hypot((L[:, 0] - (kx + 0.2 + 0.6 * kr) * 0.55) * 0.55, L[:, 1] - (kr - 0.5) * 0.09)
    knot = np.where(kr > 0.55, np.exp(-(kd / 0.013) ** 2), 0)
    halo = np.where(kr > 0.55, np.exp(-(kd / 0.03) ** 2), 0)
    r = np.hypot(L[:, 1] - cy, L[:, 2] - cz) + bend + halo * 0.02
    ring = 0.5 + 0.5 * np.sin(2 * np.pi * rings * r)
    ring = ring ** 1.6
    fibre = noise(L * [7, 210, 210], 7)
    fibre2 = noise(L * [2.2, 60, 60], 8)
    low = fbm(t.P * 2.3 + s[:, None] * 19, 2, 9)
    k = np.clip(0.18 + ring * 0.3 + fibre * 0.32 + (fibre2 - 0.5) * 0.5 + (low - 0.5) * 0.4, 0, 1)
    c = mix(hexc(dark), hexc(mid), step(0.0, 0.5, k))
    c = mix(c, hexc(light), step(0.45, 1.0, k))
    c = mix(c, hexc(dark) * 0.55, np.clip(knot * 1.1, 0, 1))
    crack = step(0.74, 0.8, noise(L * [3.2, 85, 85], 11)) * step(0.45, 0.6, noise(L * [2, 12, 12], 12))
    c = mix(c, hexc(dark) * 0.35, crack * 0.75)
    grey = np.clip(gray + (low - 0.5) * 0.9 + (t.N[:, 1] > 0.6) * 0.12, 0, 0.85)
    c = mix(c, np.array([0.33, 0.31, 0.28]) * (0.55 + 0.6 * k)[:, None], grey)
    c = c * (1 + (np.modf(s * 51.3)[0] - 0.5) * 2 * vary)[:, None]
    c = c * (1 + t.E * wear * (0.5 + fibre))[:, None]
    return add_moss(t, c, moss)


def stone(t, base='#A29C90', dark='#6E695F', light='#C7C1B3', moss=0.4, vary=0.14, lichen=0.5):
    P = t.L + t.S[:, None] * 41
    a, b, g = fbm(P * 5, 3, 21), fbm(P * 17, 3, 22), noise(P * 130, 23)
    k = np.clip(0.5 + (a - 0.5) * 1.1 + (b - 0.5) * 0.9 + (g - 0.5) * 0.35, 0, 1)
    c = mix(hexc(dark), hexc(base), step(0.05, 0.55, k))
    c = mix(c, hexc(light), step(0.55, 1.0, k))
    crack = 1 - step(0.0, 0.05, np.abs(fbm(P * 7 + 9, 3, 24) - 0.5))
    c = c * (1 - crack * 0.35)[:, None]
    li = step(0.66, 0.74, fbm(P * 9 + 5, 2, 25)) * lichen
    c = mix(c, np.array([0.47, 0.47, 0.36]), li * 0.55)
    c = c * (1 + (np.modf(t.S * 51.3)[0] - 0.5) * 2 * vary)[:, None] * mix(np.array([1.0]), np.array([1.04]), t.S).reshape(-1, 1)
    c = c * (1 + t.E * 0.16)[:, None]
    return add_moss(t, c, moss)


def add_moss(t, c, amount):
    """Rêu: mặt hứng mưa + khe kẽ + gần đất."""
    if amount <= 0:
        return c
    n = fbm(t.P * 7, 3, 31)
    f = noise(t.P * 95, 32)
    m = step(0.5, 0.68, n + (f - 0.5) * 0.18 + 0.2 * np.clip(t.N[:, 1], -0.4, 1) + (0.75 - t.A) * 0.25 + 0.12 * step(0.35, 0.0, t.P[:, 1]) - 0.32 + amount * 0.36)
    g = mix(hexc('#3F4A1C'), hexc('#7C8C3A'), np.clip(f * 0.8 + (n - 0.4), 0, 1))
    return mix(c, g, m * 0.92)


def paint(t, base='#E9E3D3', under='#8E8069', peel=0.3):
    """Ván sơn đã cũ: vệt nước chảy, bong ở mép dưới ván + chỗ ngẫu nhiên lộ gỗ bạc."""
    w = wood(t, '#6F6354', under, '#A99B85', gray=0.55, wear=0.0, vary=0.05)
    s = t.S[:, None] * 23
    fib = noise(t.L * [9, 110, 110] + s, 41)
    n = 0.62 * fbm(t.L * [7, 34, 34] + s, 3, 42) + 0.38 * fbm(t.P * 3.2 + 7, 2, 44)
    streak = fbm(t.P * [26, 1.6, 26], 3, 43)
    c = hexc(base) * (0.9 + 0.12 * fib + 0.1 * (n - 0.5))[:, None] * (1 + (t.S - 0.5) * 0.1)[:, None]
    c = mix(c, hexc('#B4A98F') * 0.92, step(0.5, 0.78, streak) * 0.5)
    q = n + (fib - 0.5) * 0.1 + t.E * 0.06 + (0.7 - t.A) * 0.12 - 0.06 + peel * 0.2
    c = mix(c, c * 0.8, step(0.56, 0.62, q))                    # viền sơn rộp trước khi bong
    return mix(c, w, step(0.61, 0.66, q))


def cloth(t, base='#EADFC6'):
    """Vải bố: sợi dệt, đường may, chỗ ngả vàng. L = (dọc 0..1, ngang 0..1)."""
    a, b = t.L[:, 0], t.L[:, 1]
    weave = noise(t.P * 240, 51)
    st = fbm(t.P * 4 + 3, 3, 52)
    c = hexc(base) * (0.9 + 0.16 * weave)[:, None]
    c = mix(c, hexc('#C9AE80'), step(0.45, 0.8, st) * 0.45)
    seam = np.minimum(np.abs((a * 5) % 1 - 0.5) * 2, 1)
    c = c * (1 - 0.16 * step(0.94, 0.99, seam))[:, None]
    edge = np.minimum(np.minimum(b, 1 - b) * 0.3, np.minimum(a, 1 - a))
    return c * (0.8 + 0.2 * step(0.0, 0.02, edge))[:, None]


def iron(t, base='#3A3835', rust=0.35):
    n = fbm(t.P * 30, 3, 61)
    c = hexc(base) * (0.7 + 0.6 * n)[:, None]
    c = mix(c, hexc('#7A4526'), step(0.55, 0.75, n) * rust)
    return c * (1 + t.E * 0.5)[:, None]


def bark(t, dark='#3B2F25', mid='#6A5747', light='#8F7C69', moss=0.15):
    """Vỏ cây: rãnh dọc nứt nẻ. L = (dọc, ngang, ngang)."""
    s = t.S[:, None] * 17
    f = np.abs(fbm(t.L * [5, 46, 46] + s, 3, 91) - 0.5) * 2
    g = fbm(t.L * [16, 60, 60] + s, 2, 92)
    c = mix(mix(hexc(dark), hexc(mid), step(0.03, 0.22, f)), hexc(light), step(0.3, 0.75, f) * (0.35 + 0.65 * g))
    return add_moss(t, c * (1 + (t.S - 0.5) * 0.25)[:, None], moss)


def clay(t, base='#B5673F', salt=0.4):
    """Đất nung: loang ẩm, vệt vôi trắng."""
    n, g = fbm(t.P * 9, 3, 95), noise(t.P * 120, 96)
    c = hexc(base) * (0.72 + 0.5 * n + 0.12 * (g - 0.5))[:, None]
    c = mix(c, hexc('#D9C6B2'), step(0.52, 0.75, fbm(t.P * [14, 5, 14] + 3, 3, 97)) * salt)
    return add_moss(t, c * (1 + t.E * 0.12)[:, None], 0.22)


def rope(t, base='#A98B5E', pitch=0.05):
    """Thừng bện 3 tao: vệt xoắn chéo quanh dây + sợi xơ. L của ống = (dọc dây, cos, sin)."""
    a = np.arctan2(t.L[:, 2], t.L[:, 1])
    k = 0.5 + 0.5 * np.sin(a * 3 + t.L[:, 0] * 2 * np.pi / pitch * 3)
    f = noise(t.P * 260, 101)
    return hexc(base) * (0.42 + 0.62 * k ** 0.7 + 0.22 * (f - 0.5))[:, None]


def silk(t, base, center, ribs, tint='#FFE7B8'):
    """Lụa căng trên nan tre (lồng đèn): nan sẫm chạy dọc, hoa văn gấm chìm, giữa bụng sáng hơn 2 đầu. `center` = (x, đáy, đỉnh, z) của bầu lồng."""
    a = np.arctan2(t.P[:, 2] - center[3], t.P[:, 0] - center[0])
    v = np.clip((t.P[:, 1] - center[1]) / (center[2] - center[1]), 0, 1)
    c = hexc(base) * (0.94 + 0.1 * noise(t.P * [420, 90, 420], 111))[:, None]
    c = mix(c, hexc(tint) * 0.9, np.exp(-((v - 0.45) / 0.3) ** 2) * 0.22)
    # gấm: bông tròn so le, chỉ nhạt hơn nền một chút
    u, w = a / (2 * np.pi) * ribs, v * 7
    row = np.floor(w)
    d = np.hypot((u + 0.5 * (row % 2)) % 1 - 0.5, (w - row - 0.5) * 0.9)
    petal = 0.2 + 0.055 * np.cos(np.arctan2((w - row - 0.5) * 0.9, (u + 0.5 * (row % 2)) % 1 - 0.5) * 5)
    c = mix(c, mix(hexc(base), hexc(tint), np.full(len(d), 0.45)), step(petal + 0.02, petal - 0.02, d) * 0.4)
    rib = np.abs(((a / (2 * np.pi) * ribs + 0.5) % 1) - 0.5) / ribs * 2 * np.pi * np.hypot(t.P[:, 0] - center[0], t.P[:, 2] - center[3])   # khoảng cách tới nan (m)
    c = c * (1 - 0.5 * step(0.0045, 0.0015, rib) - 0.12 * step(0.018, 0.0, rib))[:, None]
    return c * (0.72 + 0.28 * step(0.0, 0.12, np.minimum(v, 1 - v)))[:, None]


def flat(t, hexs, vary=0.08):
    return hexc(hexs) * (1 + (fbm(t.P * 12, 2, 71) - 0.5) * 2 * vary)[:, None]


# -------------------------------------------------------------------------------------- lưới + ảnh
def u2b(v):
    v = np.asarray(v, float)
    return np.stack([-v[..., 0], -v[..., 2], v[..., 1]], -1)


def ambient(points, normals, bvh, rays=26, reach=0.55, seed=3):
    """Bóng khuất 0..1: bắn tia theo nửa cầu quanh pháp tuyến (khung Blender), vật càng gần càng tối."""
    r = np.random.RandomState(seed)
    k = (np.arange(rays) + 0.5) / rays
    phi = np.arange(rays) * 2.399963
    ct, st = np.sqrt(1 - k), np.sqrt(k)
    hemi = np.stack([np.cos(phi) * st, np.sin(phi) * st, ct], 1)
    out = np.ones(len(points))
    spin = r.rand(len(points)) * 6.28318
    for i, (p, n) in enumerate(zip(points, normals)):
        a = np.array([0, 0, 1.0]) if abs(n[2]) < 0.9 else np.array([1.0, 0, 0])
        u = np.cross(a, n); u /= np.linalg.norm(u); v = np.cross(n, u)
        c, s = math.cos(spin[i]), math.sin(spin[i])
        uu, vv = u * c + v * s, v * c - u * s
        D = hemi[:, :1] * uu + hemi[:, 1:2] * vv + hemi[:, 2:] * n
        o = Vector(p + n * 0.004)
        q = 0.0
        for d in D:
            h = bvh.ray_cast(o, Vector(d), reach)
            if h[3] is not None:
                q += 1 - (h[3] / reach) ** 0.7
        out[i] = 1 - q / rays
    return out


_BARY = {}


def _bary(m):
    if m not in _BARY:      # lưới điểm trong tam giác, xáo thứ tự để gặp chỗ hở sớm
        g = [((i + 0.33) / (m + 1), (j + 0.33) / (m + 1)) for i in range(m + 1) for j in range(m + 1 - i)]
        _BARY[m] = [(1 - a - b, a, b) for a, b in np.random.RandomState(1).permutation(g)]
    return _BARY[m]


def _level(ground):
    """`ground` = True: mặt đất ở 0; số thực: mặt đất ở độ cao đó (thảm cát chìm mép dưới đất, đất thật có thể trũng hơn)."""
    return ground if isinstance(ground, float) else 0.0


def _visible(V, N, B, tri, sel, ground, rays=22, far=6.0):
    """Tam giác nào nhìn thấy được từ ngoài: bắn tia từ lưới điểm trên mặt, còn 1 tia thoát là còn thấy."""
    vb, fb = B.tolist(), tri[sel].tolist()
    lv = _level(ground)
    if ground:
        k = len(vb); vb += [(-9, -9, lv), (9, -9, lv), (9, 9, lv), (-9, 9, lv)]; fb += [[k, k + 1, k + 2], [k, k + 2, k + 3]]
    bvh = BVHTree.FromPolygons(vb, fb)
    k = (np.arange(rays) + 0.5) / rays
    phi = np.arange(rays) * 2.399963
    hemi = np.stack([np.cos(phi) * np.sqrt(k), np.sin(phi) * np.sqrt(k), np.sqrt(1 - k)], 1)
    out = np.zeros(len(sel), bool)
    for q, f in enumerate(tri[sel]):
        p = B[f]
        n = np.cross(p[1] - p[0], p[2] - p[0]); n = -n / max(np.linalg.norm(n), 1e-12)   # khung Blender soi gương: đảo dấu
        a = np.array([0, 0, 1.0]) if abs(n[2]) < 0.9 else np.array([1.0, 0, 0])
        u = np.cross(a, n); u /= np.linalg.norm(u); v = np.cross(n, u)
        D = hemi[:, :1] * u + hemi[:, 1:2] * v + hemi[:, 2:] * n
        m = int(np.clip(max(np.linalg.norm(p[1] - p[0]), np.linalg.norm(p[2] - p[1]), np.linalg.norm(p[0] - p[2])) / 0.035, 2, 12))
        for w in _bary(m):
            o = p[0] * w[0] + p[1] * w[1] + p[2] * w[2]
            if ground and o[2] < lv - 0.001:
                continue
            o = Vector(o + n * 0.0015)
            if any(bvh.ray_cast(o, Vector(d), far)[3] is None for d in D):
                out[q] = True
                break
    return out


def _raster(uv, R):
    """Mỗi tam giác UV → các ô ảnh nằm trong + trọng tâm. Trả (tam giác, hàng, cột, W)."""
    T, Y, X, W = [], [], [], []
    for ti, t in enumerate(uv * R - 0.5):
        x0, y0 = np.floor(t.min(0) - 1).astype(int); x1, y1 = np.ceil(t.max(0) + 1).astype(int)
        xs, ys = np.meshgrid(np.arange(max(x0, 0), min(x1, R - 1) + 1), np.arange(max(y0, 0), min(y1, R - 1) + 1))
        xs, ys = xs.ravel(), ys.ravel()
        a, b, c = t
        v0, v1 = b - a, c - a
        d = v0[0] * v1[1] - v1[0] * v0[1]
        if abs(d) < 1e-9:
            continue
        w1 = ((xs - a[0]) * v1[1] - v1[0] * (ys - a[1])) / d
        w2 = (v0[0] * (ys - a[1]) - (xs - a[0]) * v0[1]) / d
        w0 = 1 - w1 - w2
        e = -0.7 / max(1.0, math.sqrt(abs(d)))
        ok = (w0 >= e) & (w1 >= e) & (w2 >= e)
        if not ok.any():
            continue
        w = np.clip(np.stack([w0[ok], w1[ok], w2[ok]], 1), 0, None)
        T.append(np.full(ok.sum(), ti)); Y.append(ys[ok]); X.append(xs[ok]); W.append(w / w.sum(1, keepdims=True))
    return np.concatenate(T), np.concatenate(Y), np.concatenate(X), np.concatenate(W)


def _spread(col, mask, steps):
    """Loang màu ra ngoài mép đảo UV (khỏi viền tối khi thu nhỏ)."""
    for _ in range(steps):
        acc = np.zeros_like(col); cnt = np.zeros(mask.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            m = np.roll(mask, (dy, dx), (0, 1)); acc += np.roll(col, (dy, dx), (0, 1)) * m[..., None]; cnt += m
        new = ~mask & (cnt > 0)
        col[new] = acc[new] / cnt[new][:, None]
        mask = mask | new
    return col


def finish(kit, name, shaders, tex=1024, work='/tmp', ground=True, ao=0.85, reach=0.55, dirt=0.35, margin=0.002, pack='CONCAVE', front_z=True):
    """Gộp khối → lưới Blender (mỗi phần 1 object, gốc = trục của phần), mở UV chung, tô ảnh, trả danh sách object."""
    V, N, L, S = np.concatenate(kit.V), norm(np.concatenate(kit.N)), np.concatenate(kit.L), np.concatenate(kit.S)
    out = (lambda v: u2b(np.asarray(v, float) * [-1, 1, -1])) if front_z else u2b
    B = out(V)
    names = sorted(set(kit.FP))
    tri, tm, te, tp = [], [], [], []
    for f, m, e, p in zip(kit.F, kit.FM, kit.FE, kit.FP):
        for i in range(1, len(f) - 1):
            tri.append((f[0], f[i], f[i + 1])); tm.append(m); te.append(e); tp.append(names.index(p))
    tri, tm, te, tp = np.array(tri), np.array(tm), np.array(te), np.array(tp)
    full = len(tri)
    area = np.linalg.norm(np.cross(V[tri[:, 1]] - V[tri[:, 0]], V[tri[:, 2]] - V[tri[:, 0]]), axis=1)
    keep = area > 1e-9
    tri, tm, te, tp = tri[keep], tm[keep], te[keep], tp[keep]
    seen = np.ones(len(tri), bool)
    for pi, pn in enumerate(names):          # mặt không tia nào thoát ra ngoài = không bao giờ nhìn thấy
        sel = np.where(tp == pi)[0]
        seen[sel] = _visible(V, N, B, tri, sel, ground if pn == '' else False)
    tri, tm, te, tp = tri[seen], tm[seen], te[seen], tp[seen]
    nt = len(tri)
    me = bpy.data.meshes.new(name)
    me.from_pydata(B.tolist(), [], tri[:, ::-1].tolist())   # soi gương trục → đảo chiều quấn
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for o in bpy.context.selected_objects:
        o.select_set(False)
    ob.select_set(True); bpy.context.view_layer.objects.active = ob
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(50), island_margin=margin, area_weight=0.0, scale_to_bounds=False)
    bpy.ops.uv.select_all(action='SELECT')
    bpy.ops.uv.pack_islands(margin=margin, rotate=True, shape_method=pack)
    bpy.ops.object.mode_set(mode='OBJECT')
    assert len(me.polygons) == nt, 'mặt hỏng: %d / %d' % (len(me.polygons), nt)
    buf = np.zeros(nt * 6, np.float32); me.uv_layers.active.data.foreach_get('uv', buf)
    uv = buf.reshape(nt, 3, 2)[:, ::-1].astype(float)        # theo đúng thứ tự đỉnh của `tri`
    T, Y, X, W = _raster(uv, tex)
    g = lambda A: (A[tri[T]] * W[..., None]).sum(1) if A.ndim > 1 else (A[tri[T]] * W).sum(1)
    t = Tx(); t.P, t.L, t.N, t.S, t.E = g(V), g(L), norm(g(N)), S[tri[T][:, 0]], te[T].astype(float)
    mt, pt = tm[T], tp[T]
    # bóng khuất: tính thưa (1 / 9 ô ảnh) rồi nội suy theo chỗ gần nhất trên ảnh
    t.A = np.ones(len(T))
    for pi in range(len(names)):
        vb, fb = B.tolist(), tri[tp == pi].tolist()
        if ground and names[pi] == '':
            k, lv = len(vb), _level(ground); vb += [(-9, -9, lv), (9, -9, lv), (9, 9, lv), (-9, 9, lv)]; fb += [[k, k + 1, k + 2], [k, k + 2, k + 3]]
        bvh = BVHTree.FromPolygons(vb, fb)
        sel = np.where((pt == pi) & (X % 3 == 1) & (Y % 3 == 1))[0]
        val = ambient(out(t.P[sel]), out(t.N[sel]), bvh, reach=reach)
        q = tex // 3 + 1
        low = np.zeros((q, q, 1)); m = np.zeros((q, q), bool)
        low[Y[sel] // 3, X[sel] // 3, 0] = val; m[Y[sel] // 3, X[sel] // 3] = True
        low = _spread(low, m, 4)[..., 0]
        me2 = pt == pi
        fx, fy = (X[me2] - 1) / 3, (Y[me2] - 1) / 3
        x0, y0 = np.clip(np.floor(fx).astype(int), 0, q - 2), np.clip(np.floor(fy).astype(int), 0, q - 2)
        ax, ay = np.clip(fx - x0, 0, 1), np.clip(fy - y0, 0, 1)
        t.A[me2] = (low[y0, x0] * (1 - ax) + low[y0, x0 + 1] * ax) * (1 - ay) + (low[y0 + 1, x0] * (1 - ax) + low[y0 + 1, x0 + 1] * ax) * ay
    col = np.zeros((len(T), 3))
    for i, m in enumerate(kit.mats):
        sel = mt == i
        if not sel.any():
            continue
        u = Tx()
        for a in 'PLNSEA':
            setattr(u, a, getattr(t, a)[sel])
        col[sel] = shaders[m](u)
    col *= mix(np.ones(1), t.A[:, None], ao)
    if dirt > 0 and ground:   # chân dính đất ẩm
        k = step(0.28, 0.0, t.P[:, 1] + (fbm(t.P * 6, 2, 81) - 0.5) * 0.2) * dirt * (pt == names.index('') if '' in names else 1)
        col = mix(col, col * np.array([0.62, 0.56, 0.44]), k)
    img = np.zeros((tex, tex, 3)); mask = np.zeros((tex, tex), bool)
    img[Y, X] = col; mask[Y, X] = True
    cover = mask.mean()
    img = _spread(img, mask, 6)
    img[~mask & (img.sum(2) == 0)] = col.mean(0)
    s = np.clip(img, 0, 1); s = np.where(s <= 0.0031308, s * 12.92, 1.055 * np.power(s, 1 / 2.4) - 0.055)
    im = bpy.data.images.new(name + '_Albedo', tex, tex, alpha=False)
    im.pixels.foreach_set(np.concatenate([s, np.ones((tex, tex, 1))], 2).astype(np.float32).ravel())
    path = os.path.join(work, name + '_Albedo.jpg')
    im.filepath_raw = path; im.file_format = 'JPEG'
    bpy.context.scene.render.image_settings.quality = 90
    im.save(); im.filepath = path; im.reload()
    mat = bpy.data.materials.new(name + '_Mat'); mat.use_nodes = True
    b = mat.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 0.85
    tn = mat.node_tree.nodes.new('ShaderNodeTexImage'); tn.image = im
    mat.node_tree.links.new(tn.outputs['Color'], b.inputs['Base Color'])
    # tách phần
    obs = []
    for pi, pn in enumerate(names):
        sel = np.where(tp == pi)[0]
        ids = np.unique(tri[sel]); back = -np.ones(kit.n, int); back[ids] = np.arange(len(ids))
        piv = np.asarray(kit.pivot.get(pn, np.zeros(3)), float)
        m2 = bpy.data.meshes.new(pn or name)
        m2.from_pydata((B[ids] - out(piv)).tolist(), [], back[tri[sel]][:, ::-1].tolist())
        l = m2.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', uv[sel][:, ::-1].astype(np.float32).ravel())
        m2.use_auto_smooth = True; m2.auto_smooth_angle = math.pi
        for p in m2.polygons:
            p.use_smooth = True
        m2.normals_split_custom_set_from_vertices(out(N[ids]).tolist())
        m2.materials.append(mat)
        o = bpy.data.objects.new(pn or name, m2); o.location = out(piv).tolist()
        bpy.context.scene.collection.objects.link(o); obs.append(o)
    bpy.data.objects.remove(ob, do_unlink=True)
    mn, mx = V.min(0), V.max(0)
    print('DỰNG %s: %d tam giác (bỏ %d khuất), %.2f × %.2f × %.2f m, đáy %.2f, ảnh %d px phủ %.0f%%, phần %s' % (name, nt, full - nt, *(mx - mn), mn[1], tex, cover * 100, ' '.join(p or '(thân)' for p in names)))
    return obs
