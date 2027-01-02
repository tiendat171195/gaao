"""Mặt nào của lưới nhìn thấy được từ ngoài: bắn tia ra 2 phía, đếm tia thoát (mend_mesh.py, coat_masks.py)."""
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

RAYS, SEEN = 64, 3                                                   # thấy = ít nhất 3 tia thoát
rng = np.random.default_rng(1)
DIRS = rng.normal(size=(RAYS, 3))
DIRS /= np.linalg.norm(DIRS, axis=1, keepdims=True)


def sky(P, F, N):
    """Số tia thoát ra ngoài ở phía pháp tuyến và phía sau của mỗi mặt (3 điểm mỗi mặt, lấy điểm thoáng nhất)."""
    bvh = BVHTree.FromPolygons([Vector(p) for p in P], [tuple(int(i) for i in f) for f in F])
    out = np.zeros((len(F), 2), int)
    dot = DIRS @ N.T
    T = P[F]
    for i in range(len(F)):
        for w in ((1 / 3, 1 / 3, 1 / 3), (0.7, 0.15, 0.15), (0.15, 0.7, 0.15), (0.15, 0.15, 0.7)):
            at, n = [0, 0], np.array(w) @ T[i]
            for d, q in zip(DIRS, dot[:, i]):
                if abs(q) < 0.15:
                    continue
                if bvh.ray_cast(Vector(n + N[i] * (4e-4 if q > 0 else -4e-4)), Vector(d), 4.0)[0] is None:
                    at[0 if q > 0 else 1] += 1
            out[i] = np.maximum(out[i], at)
            if max(at) >= SEEN:
                break
    return out
