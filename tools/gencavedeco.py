# 동굴 꾸미기 모델 만들기: 빛나는 수정 덩어리 + 빛나는 버섯 무리 (OBJ + MTL)
# python tools/gencavedeco.py  →  Assets/Models/Generated/Crystal.obj, Mushroom.obj (+ .mtl)
# 1 unit = 1m, Y 위. 색은 모델에 넣지 않고 Unity에서 구역마다 다른 빛나는 머티리얼을 입힌다
#   Crystal: 머티리얼 1개 (CrystalMat)
#   Mushroom: 머티리얼 2개 (StemMat 줄기, CapMat 갓 — 갓만 빛남)
import math
import os
import random

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "DungeonEscape", "DungeonEscape",
                   "Assets", "Models", "Generated")


def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def mul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])
def dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def norm(a):
    l = math.sqrt(dot(a, a)) or 1
    return (a[0] / l, a[1] / l, a[2] / l)


class Mesh:
    def __init__(self):
        self.groups = {}          # 머티리얼 이름 → 삼각형 목록

    def tri(self, mat, a, b, c, ref):
        """면이 ref(덩어리 가운데) 반대쪽, 즉 바깥을 보게 순서를 맞춘다 (genmodels.py와 같은 규칙)"""
        n = cross(sub(b, a), sub(c, a))
        cen = mul(add(add(a, b), c), 1 / 3)
        if dot(n, sub(cen, ref)) < 0:
            b, c = c, b
        self.groups.setdefault(mat, []).append((a, b, c))

    def write(self, name):
        os.makedirs(OUT, exist_ok=True)
        lines = [f"# {name} - Claude Code 생성, 1 unit = 1m, Y 위", f"mtllib {name}.mtl", f"o {name}", f"g {name}"]
        vs, vns = [], []
        body = []
        for mat, tris in self.groups.items():
            body.append(f"usemtl {mat}")
            for a, b, c in tris:
                n = norm(cross(sub(b, a), sub(c, a)))
                i = len(vs) + 1
                for p in (a, b, c):
                    vs.append(p); vns.append(n)
                body.append(f"f {i}//{i} {i + 1}//{i + 1} {i + 2}//{i + 2}")
        lines += [f"v {p[0]:.4f} {p[1]:.4f} {p[2]:.4f}" for p in vs]
        lines += [f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}" for n in vns]
        lines += body
        open(os.path.join(OUT, name + ".obj"), "w", encoding="utf8").write("\n".join(lines) + "\n")
        mtl = "".join(f"newmtl {m}\nKa 1 1 1\nKd 1 1 1\nKs 0 0 0\nd 1\nillum 1\n\n" for m in self.groups)
        open(os.path.join(OUT, name + ".mtl"), "w", encoding="utf8").write(mtl)
        print(name, sum(len(t) for t in self.groups.values()), "triangles")


def rot_axis(v, tilt_x, tilt_z):
    """(0,1,0) 기준 모양을 X축·Z축으로 기울이기"""
    x, y, z = v
    c, s = math.cos(tilt_x), math.sin(tilt_x)
    y, z = y * c - z * s, y * s + z * c
    c, s = math.cos(tilt_z), math.sin(tilt_z)
    x, y = x * c - y * s, x * s + y * c
    return (x, y, z)


def crystal(mesh, base, radius, height, tilt_x, tilt_z, spin):
    """육각 기둥 + 뾰족한 끝. base = 밑동 위치"""
    sides = 6
    tip_h = radius * 1.6
    ring_lo, ring_hi = [], []
    for i in range(sides):
        a = spin + 2 * math.pi * i / sides
        x, z = math.cos(a) * radius, math.sin(a) * radius
        ring_lo.append(add(base, rot_axis((x * 0.85, -0.15, z * 0.85), tilt_x, tilt_z)))   # 밑은 땅속으로 조금
        ring_hi.append(add(base, rot_axis((x, height, z), tilt_x, tilt_z)))
    tip = add(base, rot_axis((0, height + tip_h, 0), tilt_x, tilt_z))
    ref = add(base, rot_axis((0, height * 0.5, 0), tilt_x, tilt_z))
    for i in range(sides):
        j = (i + 1) % sides
        mesh.tri("CrystalMat", ring_lo[i], ring_lo[j], ring_hi[j], ref)
        mesh.tri("CrystalMat", ring_lo[i], ring_hi[j], ring_hi[i], ref)
        mesh.tri("CrystalMat", ring_hi[i], ring_hi[j], tip, ref)


def make_crystals():
    """수정 덩어리: 큰 것 1 + 중간 2 + 작은 것 4. 전체 폭 약 1.4m, 높이 약 1.9m"""
    rnd = random.Random(7)
    m = Mesh()
    crystal(m, (0, 0, 0), 0.22, 1.35, 0.05, -0.08, 0.3)
    for k in range(2):
        a = rnd.uniform(0, 2 * math.pi) + k * math.pi
        d = 0.32
        crystal(m, (math.cos(a) * d, 0, math.sin(a) * d), 0.15, rnd.uniform(0.7, 0.95),
                math.sin(a) * 0.45, -math.cos(a) * 0.45, rnd.uniform(0, 1))
    for k in range(4):
        a = k * math.pi / 2 + rnd.uniform(-0.4, 0.4)
        d = rnd.uniform(0.45, 0.6)
        crystal(m, (math.cos(a) * d, 0, math.sin(a) * d), rnd.uniform(0.07, 0.1), rnd.uniform(0.3, 0.5),
                math.sin(a) * 0.7, -math.cos(a) * 0.7, rnd.uniform(0, 1))
    m.write("Crystal")


def mushroom(m, base, stem_h, stem_r, cap_r, lean):
    """원기둥 줄기 + 납작한 반구 갓 (8각)"""
    seg = 8
    top = add(base, (lean[0] * stem_h, stem_h, lean[1] * stem_h))
    ref_stem = add(base, mul(sub(top, base), 0.5))
    lo = [add(base, (math.cos(2 * math.pi * i / seg) * stem_r, -0.05, math.sin(2 * math.pi * i / seg) * stem_r)) for i in range(seg)]
    hi = [add(top, (math.cos(2 * math.pi * i / seg) * stem_r * 0.8, 0, math.sin(2 * math.pi * i / seg) * stem_r * 0.8)) for i in range(seg)]
    for i in range(seg):
        j = (i + 1) % seg
        m.tri("StemMat", lo[i], lo[j], hi[j], ref_stem)
        m.tri("StemMat", lo[i], hi[j], hi[i], ref_stem)
    # 갓: 아래 테두리 → 중간 고리 → 꼭대기 (납작한 돔) + 아래면
    cap_h = cap_r * 0.55
    rings = [(1.0, 0.0), (0.82, cap_h * 0.6), (0.45, cap_h * 0.95)]
    pts = [[add(top, (math.cos(2 * math.pi * i / seg) * cap_r * k, h - cap_h * 0.15, math.sin(2 * math.pi * i / seg) * cap_r * k))
            for i in range(seg)] for k, h in rings]
    peak = add(top, (0, cap_h * 0.85 + cap_h * 0.15, 0))
    ref_cap = add(top, (0, cap_h * 0.1, 0))
    for r in range(len(pts) - 1):
        for i in range(seg):
            j = (i + 1) % seg
            m.tri("CapMat", pts[r][i], pts[r][j], pts[r + 1][j], ref_cap)
            m.tri("CapMat", pts[r][i], pts[r + 1][j], pts[r + 1][i], ref_cap)
    for i in range(seg):
        j = (i + 1) % seg
        m.tri("CapMat", pts[-1][i], pts[-1][j], peak, ref_cap)
    under = add(top, (0, -cap_h * 0.15, 0))
    ref_under = add(top, (0, cap_h, 0))      # 아래면은 위쪽 기준 → 아래를 봄
    for i in range(seg):
        j = (i + 1) % seg
        m.tri("CapMat", pts[0][i], pts[0][j], under, ref_under)


def make_mushrooms():
    """버섯 무리: 큰 것 1 + 중간 2 + 작은 것 3. 폭 약 0.9m, 높이 약 0.75m"""
    rnd = random.Random(11)
    m = Mesh()
    mushroom(m, (0, 0, 0), 0.5, 0.06, 0.3, (0.05, 0.02))
    spots = [(0.32, 0.1), (-0.25, 0.22), (0.12, -0.33), (-0.3, -0.18), (0.38, -0.2)]
    for n, (x, z) in enumerate(spots):
        big = n < 2
        h = rnd.uniform(0.28, 0.36) if big else rnd.uniform(0.12, 0.2)
        mushroom(m, (x, 0, z), h, 0.04 if big else 0.025, 0.18 if big else rnd.uniform(0.08, 0.11),
                 (x * 0.4, z * 0.4))
    m.write("Mushroom")


make_crystals()
make_mushrooms()
