# 10 sa bàn của hunt_maps.py (nạp bằng exec, dùng chung mọi hàm ở đó). u, v = chỗ trên tranh 0..1, v tính ở chân vật.
# Chỗ trống giữa các khúc đường: dải dưới v .18-.29, dải giữa v .43-.54, dải trên v .67-.78 (u .05-.6), hai góc trên. Không đặt vật cao ngay dưới đường.
GLOWK, GEMK = 1.2, .55
MON = 'Battle/Monsters/Mon_'
PROP = 'Garden/Props/'


def trees(n, fn, h=1.6, r=.5, near=1.35, seed=2, clear=.6, size=(.85, 1.15), where=None):
    for x, y in scatter(n, clear, near, where, seed, 1.0, h, r): fn(x, y, rnd.uniform(*size))


def map1():
    """Đồi Cỏ Gió: đồng cỏ sáng, cối xay gió, ao sen, chất nhờn."""
    LIGHT.update(sun='#FFE6B0', power=3.7)
    g = meadow('#6FAE3C', '#93C94C', '#B9DB62')
    pond = lambda x, y, p=None: ell(x, y, .63, .475, 1.35, .95, p)

    def paint(x, y, d, p):
        C = g(p); q = pond(x, y, p); C = mix(C, rgb('#E2CB8D'), sm(.3, .08, q)); C = mix(C, rgb('#5DB6C9'), sm(.06, -.04, q)); C = mix(C, rgb('#2F86A8'), sm(-.15, -.8, q))
        C = mix(C, rgb('#C9F0EE'), sm(.035, 0, np.abs(q + .1)) * .7)
        return trail(C, d, p, '#E9CF97', '#B08B4E')
    ground(paint, lambda x, y, d, p: .1 * sm(.5, 1.5, d) * (1 + noise(p, .8, 2)) - .16 * sm(.1, -.3, pond(x, y)))
    keep(.63, .475, 1.7); keep(.28, .72, 1.25); keep(.31, .87, 1.0); keep(.36, .235, 1.0); keep(.66, .235, 1.1)
    model(PROP + 'Decor_Windmill', .27, .685, 2.5, 200); model('Garden/Models/Critter_Duck', .60, .47, .32, 60, z=-.02); model('Garden/Models/Critter_Duckling', .66, .462, .18, 60, z=-.02); model('Garden/Models/Critter_Duckling', .69, .468, .18, 60, z=-.02)
    model(MON + 'KingSlime', .30, .885, 1.15, 20, val=1.5); model(MON + 'Slime', .33, .22, .62, 15, val=1.6); model(MON + 'Slime', .42, .205, .46, -20, val=1.6); model(MON + 'Slime', .92, .80, .5, -25, val=1.6)
    for u, v in ((.54, .49), (.72, .488), (.58, .445), (.70, .45)): disc(SOFT, u * W, v * D, .16, '#5FA83E', .0, 22, .25)
    model(PROP + 'Walk_Fence', .60, .225, .5, 0); model(PROP + 'Walk_Fence', .73, .225, .5, 0)
    trees(16, tree); [bush(x, y, rnd.uniform(.35, .5)) for x, y in scatter(12, .6, 1.0, seed=3, h=.5, r=.2)]
    for x, y in scatter(12, .5, .8, seed=4): rock(x, y, rnd.uniform(.12, .22), '#B5AF9F', rgb('#8DBE52'))
    ok = lambda x, y: pond(x, y) > .25
    tufts(2600, '#4F8F2C', '#B7DE63', .17, where=ok); flowers(110, ['#FFFFFF', '#FFFFFF', '#FF9DB8', '#FFD84D', '#B79CF2'], where=ok)


def map2():
    """Rừng Nấm: rêu sẫm, nấm khổng lồ, thông, khúc gỗ."""
    LIGHT.update(sun='#FFEBB8', power=2.9, sky='#A9D2C4', amb=.7, az=-30, el=46)
    g = meadow('#39632F', '#56833A', '#7FA03F', .7)
    ground(lambda x, y, d, p: trail(mix(g(p), rgb('#6A5A34'), sm(.35, .8, noise(p, 1.3, 9)) * .55), d, p, '#C9A877', '#5E4526'), lambda x, y, d, p: .12 * sm(.5, 1.5, d) * (1 + noise(p, .9, 2)))
    for u, v, s in ((.30, .685, 1.75), (.43, .70, 1.2), (.17, .70, 1.1), (.62, .455, 1.45), (.74, .45, 1.05), (.52, .46, .85), (.93, .80, 1.35), (.33, .20, 1.05), (.43, .195, .75), (.24, .21, .65)):
        mushroom(u * W, v * D, s); keep(u, v, .6 + .45 * s)
    model(MON + 'MushroomKing', .28, .875, 1.45, 15, val=1.35); keep(.28, .9, 1.1); model(MON + 'Mushroom', .36, .455, .75, 20, val=1.3); keep(.36, .46, .7); model(MON + 'Mushroom', .66, .205, .62, -20, val=1.3); keep(.66, .21, .6)
    model(PROP + 'Walk_HollowTree', .80, .205, 1.25, 200); keep(.80, .22, 1.1); model(PROP + 'Walk_MossStump', .23, .455, .6, 30); keep(.23, .46, .7)
    trees(15, lambda x, y, s: pine(x, y, s, '#1D4A2E', '#5C9147'), 1.9, .45, 1.1); trees(9, lambda x, y, s: tree(x, y, s, '#1F5426', '#6FA33C'), seed=5)
    for x, y in scatter(34, .5, .5, seed=6, h=.4, r=.1): mushroom(x, y, rnd.uniform(.2, .42), *(('#D8402F', '#F27A4E') if rnd.rand() < .6 else ('#C98A3A', '#EBC27A')))
    for x, y in scatter(16, .5, .7, seed=4): rock(x, y, rnd.uniform(.13, .28), '#8E9384', rgb('#6E9A40'))
    tufts(2600, '#2C5A2A', '#86B04A', .19); flowers(40, ['#FFFFFF', '#C7B2FF', '#FFD98A'])


def map3():
    """Hồ Sương: mặt hồ xanh, đảo nhỏ, đường là cầu ván nối các đảo, sương."""
    LIGHT.update(sun='#FFF1D6', power=2.9, sky='#CFE6F2', amb=.85, az=-42, el=48)
    s = SPOTS * [W, D]; isles = [(a, b, 1.15 if i < 9 else 1.45) for i, (a, b) in enumerate(s)] + [(3.1, .235 * D, 1.0), (6.4, .47 * D, 1.5), (3.0, .73 * D, 1.6), (9.3, .84 * D, 1.0), (.6, .92 * D, 1.5), (.5, .22 * D, .8), (9.6, .48 * D, .9)]

    def land(x, y, p):
        q = np.full(len(x), 9.0)
        for a, b, r in isles: q = np.minimum(q, np.hypot(x - a, (y - b) * 1.05) - r)
        return q + .16 * noise(p, 1.5, 8)
    g = meadow('#74A65A', '#97BF66', '#BFD488')

    def paint(x, y, d, p):
        q = land(x, y, p); C = mix(rgb('#5FB3C6'), rgb('#2E7FA3'), sm(.1, 1.3, q + .3 * noise(p, .7, 3))); C = C * (1 + .07 * noise(p * [1, 2.6, 1], 3.4, 2)[:, None])
        C = mix(C, rgb('#D6F2F2'), sm(.05, 0, np.abs(q - .13 - .04 * noise(p, 4, 1))) * .8); C = mix(C, rgb('#E6D3A0'), sm(.06, -.02, q)); return mix(C, g(p), sm(-.16, -.3, q))
    ground(paint, lambda x, y, d, p: .16 * sm(.05, -.4, land(x, y, p)) - .05)
    # cầu ván dọc theo đường mòn, chỉ ở đoạn trên nước
    P = PATH[::2]; run = 0
    for i in range(len(P) - 1):
        a, b = P[i], P[i + 1]; L = np.hypot(*(b - a)); yaw = math.atan2(b[1] - a[1], b[0] - a[0]); n = max(1, int(L / .17))
        for k in range(n):
            q = a + (b - a) * (k + .5) / n; pq = np.array([[q[0], q[1], 0]])
            if land(pq[:, 0], pq[:, 1], pq)[0] < -.35: continue
            run += 1; box(FLAT, (q[0], q[1], .2 + rnd.uniform(-.012, .012)), (.145, .82 + rnd.uniform(-.06, .06), .06), mix(rgb('#A97A48'), rgb('#C99A62'), rnd.rand()), yaw + rnd.uniform(-.05, .05))
            if run % 7 == 0:
                for e in (-.4, .4): lathe(FLAT, (q[0] - math.sin(yaw) * e, q[1] + math.cos(yaw) * e, -.1), [(.055, 0), (.055, .52), (.03, .56)], rgb('#7A5230'), 8)
    on = lambda x, y: land(np.array([x]), np.array([y]), np.array([[x, y, 0]]))[0] < -.45
    wet = lambda x, y: land(np.array([x]), np.array([y]), np.array([[x, y, 0]]))[0] > .35
    model(MON + 'StoneGolem', .30, .70, 1.7, 15, val=1.3); keep(.30, .72, 1.3); model(MON + 'Golem', .64, .45, .95, -15, val=1.3); keep(.64, .46, .9); model(PROP + 'Walk_CatShrine', .31, .215, 1.0, 180); keep(.31, .23, .9)
    model('Garden/Models/Critter_Duck', .42, .475, .34, 70, z=-.03); model('Garden/Models/Critter_Duckling', .36, .468, .2, 70, z=-.03); keep(.4, .47, .5)
    trees(12, lambda x, y, s: tree(x, y, s, '#4B7F4A', '#A9CB74'), 1.45, .45, .9, clear=.5, where=on, size=(.6, .9)); trees(10, lambda x, y, s: pine(x, y, s, '#2E5F4A', '#7DAA72'), 1.5, .35, .7, 7, .5, (.55, .85), on)
    for x, y in scatter(26, .75, .6, wet, 8, .9): disc(SOFT, x, y, rnd.uniform(.12, .22), '#6FB05A', -.02, 20, .25)
    for x, y in scatter(7, .8, 1.2, wet, 9, .9): model(PROP + 'Walk_Lotus', x / W, y / D, .22, rnd.uniform(0, 360), z=-.02)
    for x, y in scatter(16, .6, .7, wet, 10): rock(x, y, rnd.uniform(.15, .32), '#8D9AA0', rgb('#8FB07A'))
    for x, y in scatter(16, .6, .6, lambda x, y: .0 < land(np.array([x]), np.array([y]), np.array([[x, y, 0]]))[0] < .2, 11):
        for k in range(8): a = rnd.uniform(0, 6.28); lathe(FLAT, (x + math.cos(a) * .12, y + math.sin(a) * .1, -.05), [(.018, 0), (.012, .5 + .2 * rnd.rand()), (.004, .8)], mix(rgb('#5E8C46'), rgb('#A9BF62'), rnd.rand()), 5, lean=(rnd.uniform(-.2, .2), rnd.uniform(-.1, .1)))
    lw = lambda x, y: land(x, y, np.stack([x, y, x * 0], 1)) < -.35
    tufts(2200, '#4F8848', '#B4D276', .16, .45, lw); flowers(60, ['#FFFFFF', '#BFD7FF', '#FFD0E0'], where=lw)


def lavastream(x, y, pts, w, p):
    q = np.full(len(x), 9.0); P = np.array(pts) * [W, D]
    for a, b in zip(P[:-1], P[1:]):
        ab = b - a; r = np.stack([x, y], 1) - a; t = np.clip(r @ ab / (ab @ ab), 0, 1); q = np.minimum(q, np.hypot(*(r - t[:, None] * ab).T))
    return q - w + .13 * noise(p, 1.7, 8)


def map4():
    """Núi Lửa: đất than nứt đỏ, sông dung nham, ngọn núi phun ở góc trên."""
    global GLOWK
    GLOWK = 1.3; LIGHT.update(sun='#FFDDB8', power=3.1, sky='#B9A3B4', amb=.8, az=35, el=46)
    A = [(.27, .80), (.36, .735), (.52, .725), (.60, .755)]; B = [(1.08, .50), (.78, .475), (.60, .50), (.40, .46), (.28, .485)]; Cc = [(.12, .205), (.32, .235), (.52, .215), (.68, .24)]

    def lava(x, y, p): return np.minimum(np.minimum(lavastream(x, y, A, .27, p), lavastream(x, y, B, .36, p)), lavastream(x, y, Cc, .28, p))

    def paint(x, y, d, p):
        n = noise(p, .8, 1); C = mix(rgb('#6A5860'), rgb('#8C747A'), .5 + .6 * n); C = mix(C, rgb('#B58E80'), sm(.3, .9, noise(p, 1.6, 6)) * .6); C = C * (1 + .1 * noise(p, 6, 2)[:, None])
        k = np.abs(noise(p, 1.5, 4, 2)); C = mix(C, rgb('#4A3338'), sm(.04, .012, k) * .7); return trail(mix(mix(C, rgb('#B5563A'), sm(.55, .2, lava(x, y, p)) * .55), rgb('#5C2A22'), sm(.2, .06, lava(x, y, p))), d, p, '#E8CDA6', '#7A5548')
    ground(paint, lambda x, y, d, p: .12 * sm(.5, 1.5, d) * (1 + noise(p, 1.1, 2)) * sm(.15, .7, lava(x, y, p)) + .05 * sm(.35, .12, lava(x, y, p)) - .2 * sm(.12, -.02, lava(x, y, p)))
    # mặt dung nham sáng
    nx, ny = 300, 430; X, Y = np.meshgrid(np.linspace(-.1 * W, 1.1 * W, nx), np.linspace(-.1 * D, 1.1 * D, ny)); X, Y = X.ravel(), Y.ravel(); p = np.stack([X, Y, X * 0], 1); q = lava(X, Y, p)
    C = mix(mix(rgb('#FF5A12'), rgb('#FFB02E'), .5 + .8 * noise(p, 2.2, 3)), rgb('#C93A12'), sm(.25, .7, noise(p, 3.4, 5)) * .7); C = mix(C, rgb('#FFD76A'), sm(-.12, .05, q) * .7); on = q < .14; idx = -np.ones(len(X), int); idx[on] = np.arange(on.sum())
    F = [(j * nx + i, j * nx + i + 1, (j + 1) * nx + i + 1, (j + 1) * nx + i) for j in range(ny - 1) for i in range(nx - 1)]; F = [tuple(idx[list(f)]) for f in F if on[list(f)].all()]; GLOW.add(np.stack([X, Y, X * 0 - .06], 1)[on], F, C[on])
    # núi lửa
    x0, y0 = .25 * W, .80 * D; seg = 72; a = np.arange(seg) / seg * math.tau; prof = [(2.0, 0), (1.62, .35), (1.25, .85), (.95, 1.45), (.74, 2.05), (.6, 2.45), (.5, 2.5), (.42, 2.3)]; V = []; Co = []; crack = np.array([4.3, 4.95, 5.6])
    for i, (r, z) in enumerate(prof):
        rr = r * (1 + .1 * noise(np.stack([np.cos(a) * 2.2, np.sin(a) * 2.2, np.full(seg, z)], 1), 1.6, 3)); V.append(np.stack([np.cos(a) * rr, np.sin(a) * rr, np.full(seg, z)], 1))
        c = np.tile(mix(rgb('#6E5258'), rgb('#A88078'), z / 2.6 + .1), (seg, 1)) * (1 + .15 * np.sin(a * 9 + z * 2))[:, None]; Co.append(c)
    F = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(len(prof) - 1) for j in range(seg)]; V = np.concatenate(V); FLAT.add(V + (x0, y0, 0), F, np.concatenate(Co)); disc(GLOW, x0, y0, .5, '#FF9A2E', 2.38, 30)
    for t, zz in zip(crack, (.05, .5, .0)):
        for z in np.arange(zz, 2.46, .04):
            r = np.interp(z, [q[1] for q in prof[:7]], [q[0] for q in prof[:7]]) * 1.02; b = t + .16 * math.sin(z * 3 + t); w = .1 + .05 * math.sin(z * 5 + t); blob(GLOW, (x0 + math.cos(b) * r, y0 + math.sin(b) * r, z), (w, w * .6, .07), mix(rgb('#FF5410'), rgb('#FFC445'), rnd.rand()), k=1, amp=.1)
    for i in range(6): cloud(x0 + .1 + i * .22, y0 + .25, 2.75 + i * .4, .45 + i * .13, '#6B5552', '#B79C93', 5)
    keep(.25, .80, 2.3); keep(.30, .90, 1.6)
    ok = lambda x, y: lava(np.array([x]), np.array([y]), np.array([[x, y, 0]]))[0] > .4

    def burnt(x, y, s):
        c = rgb('#3A2A28'); lathe(FLAT, (x, y, 0), [(.13 * s, 0), (.08 * s, .4 * s), (.05 * s, 1.0 * s), (.01, 1.5 * s)], c, 8, .2, (rnd.uniform(-.15, .15), 0))
        for k in range(5): z = s * (.5 + k * .17); a = k * 2.4; L = s * (.5 - k * .06); lathe(FLAT, (x + math.cos(a) * L * .5, y + math.sin(a) * L * .3, z + L * .32), [(.035 * s, -L * .3), (.01, L * .35)], c * 1.2, 6, 0, (math.cos(a) * 1.1, math.sin(a) * .7))
    trees(15, burnt, 1.3, .3, 1.0, where=ok, size=(.8, 1.15))
    for x, y in scatter(34, .55, .6, ok, 4, .9, .5, .1): rock(x, y, rnd.uniform(.2, .48), '#6E5A60', rgb('#A98A84'), 1.0)
    for x, y in scatter(9, .6, 1.0, ok, 9, .9, .6, .1): crystal(x, y, rnd.uniform(.3, .45), '#E0481C', '#FFC46B', 4, GLOW)
    rnd2 = rnd.uniform([0, 0], [W, D], (90, 2))
    for x, y in rnd2[dpath(rnd2[:, 0], rnd2[:, 1]) > .4]: blob(GLOW, (x, y, rnd.uniform(.1, .9)), .028, rgb('#FFB347'), k=1, amp=0)
    tufts(700, '#6B4A3A', '#D98A4A', .17)


def map5():
    """Hang Pha Lê: nền hang tím, cụm tinh thể phát sáng, măng đá, hồ ngầm."""
    global GEMK
    GEMK = .9; LIGHT.update(sun='#D9C7FF', power=2.4, sky='#A797EA', amb=.8, az=-25, el=52)
    pool = lambda x, y, p=None: ell(x, y, .64, .475, 1.5, .85, p)

    def paint(x, y, d, p):
        n = noise(p, .8, 1); C = mix(rgb('#4A3E74'), rgb('#66589C'), .5 + .6 * n); C = mix(C, rgb('#8573BE'), sm(.35, .9, noise(p, 1.7, 6)) * .6) * (1 + .09 * noise(p, 6, 2)[:, None]); k = np.abs(noise(p, 1.3, 4, 2)); C = mix(C, rgb('#2C2450'), sm(.045, .01, k) * .7)
        q = pool(x, y, p); C = mix(C, rgb('#3A2F66'), sm(.22, .04, q)); return trail(C, d, p, '#B9A6DE', '#43366E')
    ground(paint, lambda x, y, d, p: .14 * sm(.5, 1.5, d) * (1 + noise(p, 1.1, 2)) - .3 * sm(.1, -.15, pool(x, y, p)))
    a = np.linspace(0, math.tau, 61)[:-1]; R = [0, .35, .62, .82, 1.0]; V = [[(.64 * W + math.cos(t) * 1.7 * q, .475 * D + math.sin(t) * 1.02 * q, -.05) for t in a] for q in R]; CC = [rgb(c) for c in ('#176F9E', '#1F8DB8', '#35B6CF', '#7FE6E4', '#D4FFFA')]; WET.add(np.array(V).reshape(-1, 3), [(i * 60 + j, i * 60 + (j + 1) % 60, (i + 1) * 60 + (j + 1) % 60, (i + 1) * 60 + j) for i in range(4) for j in range(60)], np.repeat(CC, 60, 0))
    for u, v, s, a, b in ((.28, .69, 1.5, '#7A4BF2', '#E2CFFF'), (.42, .70, .95, '#F05FC0', '#FFD3EE'), (.16, .70, .9, '#3FA7F0', '#CDEEFF'), (.93, .80, 1.3, '#F05FC0', '#FFD3EE'), (.33, .205, 1.05, '#3FA7F0', '#CDEEFF'), (.24, .21, .7, '#7A4BF2', '#E2CFFF'), (.33, .455, 1.0, '#7A4BF2', '#E2CFFF'), (.68, .205, .8, '#F05FC0', '#FFD3EE')):
        crystal(u * W, v * D, s, a, b, 8); keep(u, v, .55 + .5 * s)
    model(MON + 'StoneGolem', .27, .875, 1.45, 15, '#C9B2FF', val=1.6); keep(.27, .9, 1.2); model(MON + 'Bat', .52, .70, .55, 10, '#D9A8FF', z=.5, val=1.6); model(MON + 'Bat', .78, .235, .5, -20, '#D9A8FF', z=.45, val=1.6); keep(.52, .73, .6); keep(.78, .25, .6); keep(.64, .475, 1.9)

    def spike(x, y, s): lathe(FLAT, (x, y, 0), [(.36 * s, 0), (.24 * s, .3 * s), (.16 * s, .75 * s), (.08 * s, 1.15 * s), (.01, 1.45 * s)], [rgb('#4A3E74'), rgb('#5C4E8E'), rgb('#7565AE'), rgb('#9283CC'), rgb('#B7A9E8')], 11, .25, seed=rnd.randint(50))
    trees(26, spike, 1.35, .3, .8, size=(.6, 1.15))
    for x, y in scatter(20, .5, .6, seed=6, h=.5, r=.1): crystal(x, y, rnd.uniform(.25, .5), *[('#7A4BF2', '#E2CFFF'), ('#3FA7F0', '#CDEEFF'), ('#F05FC0', '#FFD3EE')][rnd.randint(3)], 5)
    for x, y in scatter(16, .5, .6, seed=7, h=.4, r=.1): mushroom(x, y, rnd.uniform(.25, .45), '#2FB7C9', '#A6F4EC', '#FFFFFF', '#CFC6EA', True)
    for x, y in scatter(30, .5, .5, seed=8): rock(x, y, rnd.uniform(.13, .32), '#5A4D8C', rgb('#8C7CC8'))


def map6():
    """Đồng Hoàng Hôn: ruộng lúa vàng, đụn rơm, cây lá đỏ, nắng xiên."""
    LIGHT.update(sun='#FFCB8C', power=3.9, sky='#D9B4D6', amb=.85, az=55, el=36, soft=.08)
    g = meadow('#97974A', '#BCAE55', '#DCC572'); plots = [(.62, .475, 1.9, .95), (.33, .235, 1.7, .62), (.33, .735, 1.55, .85)]
    f = lambda x, y: np.min([ell(x, y, *q) for q in plots], 0)
    ground(lambda x, y, d, p: trail(mix(g(p), rgb('#8A5E28'), sm(.12, -.1, f(x, y)) * .8), d, p, '#F6E0B4', '#A5713F'), lambda x, y, d, p: .1 * sm(.5, 1.5, d) * (1 + noise(p, .8, 2)))
    q = rnd.uniform([0, 0], [W, D], (30000, 2)); q = q[(f(q[:, 0], q[:, 1]) < -.05) & (dpath(q[:, 0], q[:, 1]) > .5)][:7000]; V = []; C = []
    for x, y in q:
        h = rnd.uniform(.32, .48); a = rnd.uniform(-.12, .12); k = rnd.uniform(.85, 1.12); V += [[x - .015, y, 0], [x + .015, y, 0], [x + a, y, h], [x + a - .035, y, h - .02], [x + a + .035, y, h - .02], [x + a * 1.5, y, h + .2]]; C += [rgb('#A8782A') * k] * 3 + [rgb('#F2C23E') * k, rgb('#FAD35A') * k, rgb('#FFEB9A') * k]
    FLAT.add(V, [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(V) // 3)], C)

    def bale(x, y, s, yaw):
        n = 26; a = np.arange(n) / n * math.tau; c, z = math.cos(yaw), math.sin(yaw); V = []; C = []
        for e in (-.32, .32): V.append(np.stack([c * e * s - z * np.cos(a) * .4 * s, z * e * s + c * np.cos(a) * .4 * s, .4 * s + np.sin(a) * .4 * s], 1)); C.append(np.where((np.arange(n) % 2 == 0)[:, None], rgb('#E9BC52'), rgb('#C08F33')))
        V = np.concatenate(V) + (x, y, 0); FLAT.add(V, [(j, (j + 1) % n, n + (j + 1) % n, n + j) for j in range(n)], np.concatenate(C))
        for e in (0, n): m = V[e:e + n].mean(0); FLAT.add(np.concatenate([[m], V[e:e + n], (V[e:e + n] - m) * .6 + m]), [(1 + j, 1 + (j + 1) % n, 1 + n + (j + 1) % n, 1 + n + j) for j in range(n)] + [(0, 1 + n + j, 1 + n + (j + 1) % n) for j in range(n)], np.concatenate([[rgb('#D9A640')], np.tile(rgb('#F4D27A'), (n, 1)), np.tile(rgb('#C9983A'), (n, 1))]))
    for u, v, s, a in ((.80, .22, 1.2, .4), (.70, .205, 1.0, -.3), (.25, .455, 1.15, .2), (.90, .79, 1.1, .5), (.50, .70, 1.0, -.2)): bale(u * W, v * D, s, a); keep(u, v, .85)
    model(MON + 'KingSlime', .27, .885, 1.2, 20, '#FFC640', val=2.2, sat=.4); keep(.27, .9, 1.1); model(MON + 'Slime', .38, .45, .55, -10, '#FFC640', val=2.2, sat=.4); keep(.37, .46, .5); model(PROP + 'Dummy_0', .33, .72, 1.25, 180); keep(.33, .74, 1.5); keep(.33, .235, 1.2); keep(.62, .475, 1.7)
    model(PROP + 'Prop_Pumpkin', .86, .775, .35, 0); model(PROP + 'Prop_Pumpkin', .74, .235, .3, 40); model(PROP + 'Garden_Barrel', .93, .22, .6, 0)
    for k in range(18):
        a, b = [('#A8401C', '#F29A3A'), ('#B5601E', '#FFC24F'), ('#8E2F1E', '#E8693A')][k % 3]; trees(1, lambda x, y, s: (tree(x, y, s, a, b), keep(x / W, y / D, .85)), seed=20 + k, size=(.85, 1.15))
    for x, y in scatter(12, .6, .9, seed=3, h=.5, r=.2): bush(x, y, rnd.uniform(.3, .45), '#9A4A1C', '#F0A03C')
    for x, y in scatter(12, .5, .8, seed=4): rock(x, y, rnd.uniform(.12, .24), '#B39A7C', rgb('#D9B765'))
    tufts(2200, '#8A8A3C', '#E9D37C', .18, where=lambda x, y: f(x, y) > .1); flowers(60, ['#FFFFFF', '#FF8A4C', '#FFE07A'], where=lambda x, y: f(x, y) > .1)


def map7():
    """Rừng Đêm: đêm xanh, nấm phát sáng, đèn lồng dọc đường, ao trăng."""
    global GLOWK
    GLOWK = 1.5; LIGHT.update(sun='#A9C6FF', power=2.7, sky='#86A5E6', amb=.9, az=30, el=50)
    g = meadow('#1F4152', '#2D5A62', '#3F7568'); pool = lambda x, y, p=None: ell(x, y, .63, .475, 1.35, .85, p)

    def paint(x, y, d, p):
        C = g(p); q = pool(x, y, p); C = mix(C, rgb('#3D6A80'), sm(.25, .06, q)); C = mix(C, rgb('#1D3F73'), sm(.05, -.05, q)); C = mix(C, rgb('#8FB8E8'), sm(.03, 0, np.abs(q + .1)) * .7)
        C = mix(C, rgb('#F6F1D0'), sm(.36, .33, np.hypot(x - .66 * W, (y - .485 * D) * .8))); return trail(C, d, p, '#9FA6B8', '#2A3A50')
    ground(paint, lambda x, y, d, p: .12 * sm(.5, 1.5, d) * (1 + noise(p, .9, 2)) - .1 * sm(.1, -.2, pool(x, y)))
    keep(.63, .475, 1.75)
    for u, v, s, a, b in ((.29, .69, 1.6, '#1FA9C9', '#9BF5EA'), (.42, .70, 1.05, '#7B6BF0', '#D6CCFF'), (.17, .70, .95, '#26C08A', '#C4FFD9'), (.93, .80, 1.25, '#7B6BF0', '#D6CCFF'), (.31, .20, 1.0, '#1FA9C9', '#9BF5EA'), (.41, .195, .65, '#26C08A', '#C4FFD9'), (.32, .455, 1.0, '#7B6BF0', '#D6CCFF')): mushroom(u * W, v * D, s, a, b, '#FFFFFF', '#B9C6E8', True); keep(u, v, .6 + .45 * s)
    model(MON + 'MushroomKing', .27, .875, 1.45, 15, '#9FC0FF', val=1.7, glow=.12); keep(.27, .9, 1.15); model(MON + 'Bat', .54, .705, .55, 5, '#B9A6FF', z=.5, val=1.6); keep(.54, .73, .6); model(MON + 'Bat', .70, .23, .5, -20, '#B9A6FF', z=.5, val=1.6); keep(.70, .25, .6)
    for i in range(18, len(PATH) - 10, 34):
        a = PATH[i]; t = PATH[i + 1] - PATH[i - 1]; t = t / np.hypot(*t); n = np.array([-t[1], t[0]]) * (.62 if (i // 34) % 2 else -.62); q = a + n
        if dnode(*q) < .85: continue
        lathe(SOFT, (q[0], q[1], 0), [(.05, 0), (.035, .1), (.035, .5)], rgb('#3A2C38'), 8); blob(GLOW, (q[0], q[1], .58), (.1, .1, .12), rgb('#FFC765'), k=2, amp=0); lathe(SOFT, (q[0], q[1], .68), [(.13, 0), (.01, .1)], rgb('#3A2C38'), 8)
        l = bpy.data.lights.new('p', 'POINT'); l.energy = 11; l.color = rgb('#FFB04A'); l.shadow_soft_size = .15; o = bpy.data.objects.new('p', l); o.location = (q[0], q[1] - .1, .75); sc.collection.objects.link(o)
    trees(22, lambda x, y, s: pine(x, y, s, '#14323E', '#38707A'), 1.9, .45, 1.0); trees(9, lambda x, y, s: tree(x, y, s, '#1A3F52', '#4C8A8E'), seed=5)
    for x, y in scatter(30, .5, .5, seed=6, h=.4, r=.1): mushroom(x, y, rnd.uniform(.18, .38), *[('#1FA9C9', '#9BF5EA'), ('#7B6BF0', '#D6CCFF'), ('#26C08A', '#C4FFD9')][rnd.randint(3)], '#FFFFFF', '#B9C6E8', True)
    for x, y in scatter(14, .5, .7, seed=4): rock(x, y, rnd.uniform(.13, .28), '#4A5F78', rgb('#5F9080'))
    r = rnd.uniform([0, 0], [W, D], (110, 2))
    for x, y in r: blob(GLOW, (x, y, rnd.uniform(.2, 1.0)), .03, rgb('#FFF08A'), k=1, amp=0)
    tufts(2400, '#1B4450', '#5E9C86', .18, where=lambda x, y: pool(x, y) > .2)


def map8():
    """Hồ Băng: tuyết trắng, hồ băng nứt, thông phủ tuyết, cột băng."""
    global GEMK
    GEMK = .25; LIGHT.update(sun='#FFF3DC', power=2.6, sky='#A9CDF5', amb=.8, az=-40, el=42)
    P = [(.60, .475, 2.6, 1.15), (.34, .235, 1.9, .62), (.33, .735, 1.5, .8)]; lake = lambda x, y, p=None: np.min([ell(x, y, *q, p) for q in P], 0)

    def paint(x, y, d, p):
        n = noise(p, .8, 1); C = mix(rgb('#D3E3F2'), rgb('#F7FBFF'), .55 + .6 * n); q = lake(x, y, p); I = mix(rgb('#8CCBE8'), rgb('#4E9CCB'), sm(-.1, -.9, q + .25 * noise(p, 1.1, 3))); k = np.abs(noise(p, .85, 4, 2)); k2 = np.abs(noise(p, 1.5, 7, 2))
        I = mix(I, rgb('#EAF9FF'), np.maximum(sm(.03, .008, k), sm(.02, .004, k2) * .7)); C = mix(C, I, sm(.03, -.03, q)); C = mix(C, rgb('#FFFFFF'), sm(.07, 0, np.abs(q - .05))); return trail(C, d, p, '#B9C3D6', '#8EA3C2', .28)
    ground(paint, lambda x, y, d, p: .2 * sm(-.02, .35, lake(x, y, p)) * (1 + .4 * noise(p, .9, 2)) - .1 * sm(.5, .2, d) - .1, rough=.5)
    snow = rgb('#F6FAFF'); model(MON + 'StoneGolem', .27, .885, 1.5, 15, '#BFE2FF', val=1.9, sat=.5); keep(.27, .9, 1.2)
    for u, v, s in ((.31, .70, 1.35), (.42, .715, .8), (.93, .80, 1.2), (.66, .455, 1.1), (.76, .465, .7), (.30, .215, .95)): crystal(u * W, v * D, s, '#4FA9E6', '#E4F6FF', 8); keep(u, v, .5 + .5 * s)

    def snowman(x, y, s):
        for r, z in ((.34, .28), (.25, .72), (.18, 1.06)): blob(SOFT, (x, y, z * s), r * s, snow * .9, snow, 3, .03)
        for e in (-.06, .06): blob(SOFT, (x + e * s, y - .165 * s, 1.1 * s), .022 * s, rgb('#2A2A33'), k=1, amp=0)
        lathe(SOFT, (x, y - .16 * s, 1.04 * s), [(.035 * s, 0), (.004, .02 * s)], rgb('#F0852E'), 8, 0, (0, -8)); lathe(SOFT, (x, y, .86 * s), [(.2 * s, 0), (.22 * s, .05 * s), (.19 * s, .1 * s)], rgb('#D8453A'), 18); lathe(SOFT, (x, y, 1.2 * s), [(.2 * s, 0), (.2 * s, .03 * s), (.13 * s, .035 * s), (.13 * s, .22 * s), (.01, .225 * s)], rgb('#3B3F55'), 18)
    snowman(.50 * W, .205 * D, .85); keep(.50, .22, .8); model(MON + 'Slime', .40, .46, .55, 15, '#BFE8FF', val=2.4, sat=.3); keep(.40, .47, .6)
    dry = lambda x, y: lake(np.array([x]), np.array([y]))[0] > .3
    trees(24, lambda x, y, s: pine(x, y, s, '#2F5F5A', '#6E9E8E', snow), 1.9, .45, 1.05, where=dry)
    for x, y in scatter(26, .5, .6, seed=4, h=.3): rock(x, y, rnd.uniform(.18, .4), '#8FA3BC', snow)
    for x, y in scatter(16, .5, .8, dry, 6): blob(SOFT, (x, y, .02), (rnd.uniform(.35, .7), rnd.uniform(.25, .4), .2), rgb('#DCE9F6'), snow, 3, .06)
    r = rnd.uniform([0, 0], [W, D], (170, 2))
    for x, y in r: blob(GLOW, (x, y, rnd.uniform(.3, 1.6)), rnd.uniform(.02, .04), rgb('#FFFFFF'), k=1, amp=0)


def map9():
    """Đỉnh Mây: các đảo bay trên biển mây, cầu treo, chong chóng gió."""
    LIGHT.update(sun='#FFE2B8', power=3.4, sky='#B7D6F7', amb=.85, az=-45, el=45)
    s = SPOTS * [W, D]; isles = [(a, b, 1.05 if i < 9 else 1.4) for i, (a, b) in enumerate(s)] + [(2.9, .735 * D, 1.35), (6.3, .47 * D, 1.15), (3.2, .23 * D, .9), (9.3, .84 * D, .85)]
    # biển mây phía dưới
    ground(lambda x, y, d, p: mix(rgb('#8DB9E6'), rgb('#DCEBFA'), .5 + .8 * noise(p, .6, 1)), lambda x, y, d, p: np.full(len(x), -2.6), 120, 160)
    for _ in range(150): x, y = rnd.uniform(-.1, 1.1) * W, rnd.uniform(-.2, 1.25) * D; cloud(x, y, -2.4 + rnd.uniform(-.2, .25), rnd.uniform(.7, 1.3), '#C6DCF3', '#FFFFFF', 6)

    def isle(x, y, r):
        seg = 40; a = np.arange(seg) / seg * math.tau; k = 1 + .1 * noise(np.stack([np.cos(a) * 1.6, np.sin(a) * 1.6, np.full(seg, x)], 1), 1.5, 2); V = []; C = []
        for m, z, c in ((0.0, .06, '#A5CF63'), (.6, .06, '#93C257'), (.93, .03, '#7FB04A'), (1.0, -.06, '#6B9A40'), (.95, -.2, '#A98560'), (.8, -.5, '#8E6C50'), (.52, -.95, '#775A46'), (.2, -1.5, '#5F4839'), (.02, -1.75, '#5F4839')):
            j = 1 + (.12 * noise(np.stack([np.cos(a) * 3, np.sin(a) * 3, np.full(seg, z * 3 + y)], 1), 2, 4) if z < -.1 else 0); V.append(np.stack([x + np.cos(a) * r * m * k * j, y + np.sin(a) * r * m * k * j, np.full(seg, z * (r if z < 0 else 1))], 1)); C.append(np.tile(rgb(c), (seg, 1)) * (1 + .12 * rnd.uniform(-1, 1, (seg, 1)) * (z < -.1)))
        FLAT.add(np.concatenate(V), [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(8) for j in range(seg)], np.concatenate(C))
    for q in isles: isle(*q)
    land = lambda x, y: np.min([np.hypot(x - a, y - b) - r for a, b, r in isles], 0)
    P = PATH[::2]; run = 0
    for i in range(len(P) - 1):
        a, b = P[i], P[i + 1]; L = np.hypot(*(b - a)); yaw = math.atan2(b[1] - a[1], b[0] - a[0]); n = max(1, int(L / .19))
        for k in range(n):
            q = a + (b - a) * (k + .5) / n; run += 1
            if land(q[0], q[1]) < -.12: disc(FLAT, q[0], q[1], .3, '#EBD9AE', .068 + run * .00004, 14); continue
            box(FLAT, (q[0], q[1], .06), (.13, .72, .05), mix(rgb('#B07F4C'), rgb('#D2A56C'), rnd.rand()), yaw + rnd.uniform(-.05, .05))
            for e in (-.36, .36): c = (q[0] - math.sin(yaw) * e, q[1] + math.cos(yaw) * e); box(FLAT, (*c, .36), (.2, .03, .03), rgb('#EAD9B0'), yaw); (run % 4 == 0) and lathe(FLAT, (*c, .04), [(.035, 0), (.035, .36)], rgb('#8A5E38'), 7)
    on = lambda x, y: land(x, y) < -.35
    model(MON + 'Bat', .62, .455, .6, 0, '#BBD0FF', z=.55, val=1.5); keep(.62, .47, .7)
    # chong chóng gió: cột trắng 3 cánh
    x, y = .29 * W, .725 * D; keep(.29, .735, 1.0); lathe(SOFT, (x, y, 0), [(.16, 0), (.11, 1.0), (.07, 2.0)], [rgb('#F1E4CC'), rgb('#FFFFFF'), rgb('#FFFFFF')], 14); blob(SOFT, (x, y - .1, 2.02), .13, rgb('#E8695A'), k=2, amp=0)
    for k in range(3): a = k * math.tau / 3 + .5; m = np.array([x, y - .16, 2.02]); d = np.array([math.cos(a), 0, math.sin(a)]); n = np.array([-d[2], 0, d[0]]); FLAT.add([m + d * .1 - n * .03, m + d * .5 - n * .05, m + d * 1.0 + n * .02, m + d * .5 + n * .2, m + d * .12 + n * .06], [(0, 1, 2, 3, 4)], rgb('#F7F9FF'))
    for u, v, h in ((.12, .87, 1.5), (.33, .90, 1.1)): isle(u * W, v * D, 1.0 if u < .2 else .75); isles.append((u * W, v * D, 1.0 if u < .2 else .75))
    pine(.10 * W, .885 * D, .9, '#2E6B4E', '#7FBF78'); pine(.155 * W, .87 * D, .7, '#2E6B4E', '#7FBF78'); tree(.33 * W, .895 * D, .75, '#C9608A', '#FFC2DA')
    trees(16, lambda x, y, s: pine(x, y, s, '#2E6B4E', '#7FBF78'), 1.2, .25, .55, clear=.45, where=on, size=(.45, .68)); trees(9, lambda x, y, s: tree(x, y, s, '#C9608A', '#FFC2DA'), 1.1, .3, .7, 5, .45, (.5, .7), on)
    for x, y in scatter(20, .42, .4, on, 6): rock(x, y, rnd.uniform(.1, .2), '#C3BDB2', rgb('#A5CF63'))
    for u, v, q in ((.62, .25, .7), (.32, .47, .75), (.95, .23, .6), (.03, .47, .6), (.62, .73, .7), (.97, .70, .6), (.80, .95, .8), (.05, .76, .55)): cloud(u * W, v * D, .1, q, '#D5E5F6', '#FFFFFF', 7)
    tufts(1500, '#6B9E3E', '#C4E27E', .14, .4, on); flowers(80, ['#FFFFFF', '#FFB3CC', '#FFE27A'], .42, .045, on)


def map10():
    """Cổng Sao: phế tích đá dưới trời sao, vòng cổng xoáy sáng ở góc trên, đá bay, chòm sao trên nền."""
    global GLOWK, GEMK
    GLOWK = 1.8; GEMK = .9; LIGHT.update(sun='#C9B8FF', power=2.5, sky='#8878DC', amb=.8, az=-30, el=48)

    def paint(x, y, d, p):
        n = noise(p, .7, 1); C = mix(rgb('#1E2C6B'), rgb('#33499C'), .5 + .65 * n); C = mix(C, rgb('#6A55B4'), sm(.35, .9, noise(p, 1.1, 6)) * .55) * (1 + .07 * noise(p, 7, 2)[:, None])
        gx, gy = np.abs((x / 1.1 + .5) % 1 - .5), np.abs((y / 1.3 + .5) % 1 - .5); t = sm(-.1, .3, noise(p, .6, 9)); C = mix(C, rgb('#1E1A44'), sm(.03, .012, np.minimum(gx, gy)) * t * .7); return trail(C, d, p, '#E6D8B4', '#6B5F8C')
    ground(paint, lambda x, y, d, p: .06 * sm(.5, 1.5, d) * (1 + noise(p, 1.1, 2)))
    st = rgb('#B4ABD8'); x0, y0 = .27 * W, .835 * D; keep(.27, .84, 1.8); keep(.27, .92, 1.5)
    lathe(FLAT, (x0, y0, 0), [(1.75, 0), (1.75, .14), (1.4, .14), (1.4, .28), (.01, .28)], [st * .7, st, st * .85, st * 1.05, st * .95], 40)
    n = 22
    for k in range(n):
        a = k / n * math.tau; c = (x0 + math.cos(a) * 1.05, y0 + .1, 1.5 + math.sin(a) * 1.05); box(FLAT, c, (.31, .34, .27), st * rnd.uniform(.85, 1.2), 0, -a + math.pi / 2)
        if k % 2 == 0: blob(GLOW, (c[0], c[1] - .19, c[2]), (.06, .03, .06), rgb('#8FE9FF'), k=2, amp=0)
    m = 90; R = 14; V = []; C = []
    for i in range(R):
        r = .92 * (i + .02) / (R - 1); a = np.arange(m) / m * math.tau; V.append(np.stack([x0 + np.cos(a) * r, np.full(m, y0 + .08), 1.5 + np.sin(a) * r], 1)); w = .5 + .5 * np.sin(a * 3 + r * 9); C.append(mix(mix(rgb('#5A35D6'), rgb('#4FC9FF'), w), rgb('#FFFFFF'), sm(.45, .0, r) * .9))
    GLOW.add(np.concatenate(V), [(i * m + j, i * m + (j + 1) % m, (i + 1) * m + (j + 1) % m, (i + 1) * m + j) for i in range(R - 1) for j in range(m)], np.concatenate(C))

    def star(x, y, z, r, col='#FFF2B0', acc=None):
        a = np.arange(10) / 10 * math.tau + math.pi / 2; q = np.where(np.arange(10) % 2 == 0, r, r * .45); V = np.stack([x + np.cos(a) * q, y - np.sin(a) * q * -.64, z + np.sin(a) * q * .77], 1); (acc or GLOW).add(np.concatenate([[[x, y - .05, z]], V]), [(0, i + 1, (i + 1) % 10 + 1) for i in range(10)], rgb(col))
    # chòm sao trên nền giữa các khúc đường
    for pts in ([(.40, .20), (.50, .235), (.60, .21), (.70, .245), (.78, .22)], [(.33, .47), (.44, .50), (.52, .455), (.64, .48), (.72, .52), (.80, .47)], [(.48, .70), (.58, .725)], [(.86, .80), (.92, .86), (.97, .81)]):
        P = [np.array([u * W, v * D]) for u, v in pts]
        for a, b in zip(P[:-1], P[1:]):
            L = np.hypot(*(b - a)); c = (a + b) / 2; box(GLOW, (c[0], c[1], .13), (L, .022, .01), rgb('#8E9CF2') * .6, math.atan2(b[1] - a[1], b[0] - a[0]))
        for q in P: star(q[0], q[1], .16, rnd.uniform(.12, .19))

    def pillar(x, y, s):
        h = s * rnd.uniform(.9, 1.5); box(FLAT, (x, y, .08), (.5 * s, .5 * s, .16), st * .85); lathe(FLAT, (x, y, .14), [(.17 * s, 0), (.15 * s, h * .5), (.15 * s, h)], [st * .8, st, st * 1.15], 12, .06); (rnd.rand() < .6) and box(FLAT, (x, y, .16 + h), (.46 * s, .46 * s, .13), st * 1.1, .1)
    for u, v, h in ((.20, .205, 1.1), (.30, .195, .8), (.16, .455, 1.0)): pillar(u * W, v * D, h); keep(u, v, .7)
    trees(15, pillar, 1.3, .3, 1.15, size=(.7, 1.0)); trees(10, lambda x, y, s: tree(x, y, s, '#5B3FA6', '#E08BE0'), 1.5, .45, 1.2, 5, size=(.7, 1.0))
    for x, y in scatter(16, .55, .7, seed=6, h=.6, r=.1): crystal(x, y, rnd.uniform(.3, .5), *[('#4FA9F6', '#D6F2FF'), ('#A64FF0', '#F0D0FF')][rnd.randint(2)], 5)
    for x, y in scatter(12, .6, .9, seed=7, h=1.0, r=.15): rock(x, y, rnd.uniform(.2, .34), '#6D62A6', rgb('#A698DC')); z = rnd.uniform(.7, 1.1); V, F = ico(1); FLAT.add(V * .13 * rnd.uniform(.7, 1.3) + (x + .1, y, z), F, st)
    r = rnd.uniform([0, 0], [W, D], (190, 2))
    for x, y in r[dpath(r[:, 0], r[:, 1]) > .35]: blob(GLOW, (x, y, .12), rnd.uniform(.015, .04), rgb(['#FFFFFF', '#BFD2FF', '#FFE9A8'][rnd.randint(3)]), k=1, amp=0)
    tufts(900, '#2C3E86', '#7F9BE0', .15)


def map0():
    """Lớp mây che map chưa mở (nền trong suốt): mây bông dày ở giữa, hở vài chỗ sát mép."""
    LIGHT.update(sun='#FFF0D8', power=2.0, sky='#B4C8E8', amb=.75, az=-40, el=50); sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'
    q = [(u * W, v * D) for u in np.linspace(.0, 1.0, 7) for v in np.linspace(-.04, 1.02, 16)]
    for x, y in q:
        x += rnd.uniform(-.5, .5); y += rnd.uniform(-.6, .6); e = max(abs(x / W - .5), abs(y / D - .5))
        if e > .46 and rnd.rand() < .3: continue
        cloud(x, y, rnd.uniform(0, .35), rnd.uniform(1.0, 1.4), '#DDE6F3', '#FFFFFF', 7)
