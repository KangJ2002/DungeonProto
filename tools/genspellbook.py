# 마법서 모델 만들기: OBJ + MTL, KayKit 색상표(8열 x 4행) UV — genmodels.py와 같은 방식
# python tools/genspellbook.py  →  Assets/Resources/Spellbook/Spellbook.obj (+ .mtl)
# 1 unit = 1m, Y 위. 닫힌 두꺼운 책: 진홍 표지 + 크림색 종이 + 금 모서리·띠·걸쇠 + 앞표지 가운데 주황 보석
import os

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "DungeonEscape", "DungeonEscape",
                   "Assets", "Resources", "Spellbook")
TEX = "kaykit_palette.png"

# 색상표 칸 (열, 행)
CRIMSON = (2, 1)   # a41a5a 진홍 (표지)
PAGES = (5, 3)     # daae7d 크림 (종이)
GOLD = (2, 3)      # d09745 금
GEM = (0, 3)       # f9aa4e 주황 (보석)
DARK = (0, 1)      # 484471 어두운 보라 (책등)


def cell_uv(cell, t):
    c, r = cell
    t = 0.1 + 0.8 * min(1, max(0, t))
    return ((c + 0.5) / 8.0, 1.0 - (r + t) / 4.0)


tris = []   # (p0, p1, p2, uv)


def box(center, size, cell):
    cx, cy, cz = center
    sx, sy, sz = [s / 2 for s in size]
    P = lambda x, y, z: (cx + x * sx, cy + y * sy, cz + z * sz)
    # 면마다 바깥을 보는 순서 (반시계)
    faces = [((1, -1, -1), (1, 1, -1), (1, 1, 1), (1, -1, 1)),
             ((-1, -1, 1), (-1, 1, 1), (-1, 1, -1), (-1, -1, -1)),
             ((-1, 1, -1), (-1, 1, 1), (1, 1, 1), (1, 1, -1)),
             ((-1, -1, 1), (-1, -1, -1), (1, -1, -1), (1, -1, 1)),
             ((-1, -1, 1), (1, -1, 1), (1, 1, 1), (-1, 1, 1)),
             ((1, -1, -1), (-1, -1, -1), (-1, 1, -1), (1, 1, -1))]
    for f in faces:
        q = [P(*v) for v in f]
        uv = [cell_uv(cell, 0.2 if v[1] > 0 else 0.8) for v in f]
        add_tri(q[0], q[1], q[2], uv[0], uv[1], uv[2], center)
        add_tri(q[0], q[2], q[3], uv[0], uv[2], uv[3], center)


def add_tri(a, b, c, ua, ub, uc, ref):
    """면이 상자 바깥(ref 반대쪽)을 보도록 순서를 맞춰 넣기"""
    e1 = [b[i] - a[i] for i in range(3)]
    e2 = [c[i] - a[i] for i in range(3)]
    n = (e1[1] * e2[2] - e1[2] * e2[1], e1[2] * e2[0] - e1[0] * e2[2], e1[0] * e2[1] - e1[1] * e2[0])
    cen = [(a[i] + b[i] + c[i]) / 3 - ref[i] for i in range(3)]
    if sum(n[i] * cen[i] for i in range(3)) < 0:
        b, c, ub, uc = c, b, uc, ub
    tris.append((a, b, c, ua, ub, uc))


W, D, T = 0.52, 0.42, 0.15        # 책 폭(X), 깊이(Z), 두께(Y)
cover = 0.025

# 표지 위·아래 + 책등
box((0, T / 2 - cover / 2, 0), (W, cover, D), CRIMSON)
box((0, -T / 2 + cover / 2, 0), (W, cover, D), CRIMSON)
box((-W / 2 + 0.015, 0, 0), (0.03, T, D), DARK)
# 종이 (표지보다 살짝 안쪽)
box((0.01, 0, 0), (W - 0.04, T - 2 * cover, D - 0.03), PAGES)
# 금 모서리 (앞·뒤 표지의 바깥 네 귀퉁이)
for y in (T / 2, -T / 2):
    for z in (D / 2 - 0.035, -D / 2 + 0.035):
        box((W / 2 - 0.035, y, z), (0.07, cover + 0.01, 0.07), GOLD)
# 책등의 금 띠 두 줄
for z in (0.12, -0.12):
    box((-W / 2 + 0.012, 0, z), (0.036, T + 0.01, 0.03), GOLD)
# 오른쪽 걸쇠
box((W / 2 + 0.005, 0, 0), (0.02, T + 0.01, 0.09), GOLD)
box((W / 2 - 0.04, T / 2 + 0.006, 0), (0.08, 0.012, 0.09), GOLD)
# 앞표지 가운데: 금 받침 + 주황 보석
box((0.03, T / 2 + 0.006, 0), (0.17, 0.012, 0.17), GOLD)
box((0.03, T / 2 + 0.02, 0), (0.08, 0.022, 0.08), GEM)

os.makedirs(OUT, exist_ok=True)
lines = ["# Spellbook - Claude Code 생성, 1 unit = 1m, Y 위", "mtllib Spellbook.mtl", "o Spellbook", "g Spellbook",
         "usemtl SpellbookMat"]
vs, vts, vns, fs = [], [], [], []
for (a, b, c, ua, ub, uc) in tris:
    e1 = [b[i] - a[i] for i in range(3)]
    e2 = [c[i] - a[i] for i in range(3)]
    n = (e1[1] * e2[2] - e1[2] * e2[1], e1[2] * e2[0] - e1[0] * e2[2], e1[0] * e2[1] - e1[1] * e2[0])
    l = sum(x * x for x in n) ** 0.5 or 1
    n = tuple(x / l for x in n)
    i = len(vs) + 1
    for p, u in ((a, ua), (b, ub), (c, uc)):
        vs.append(p); vts.append(u); vns.append(n)
    fs.append((i, i + 1, i + 2))
lines += [f"v {p[0]:.4f} {p[1]:.4f} {p[2]:.4f}" for p in vs]
lines += [f"vt {u[0]:.4f} {u[1]:.4f}" for u in vts]
lines += [f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}" for n in vns]
lines += [f"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}" for a, b, c in fs]
open(os.path.join(OUT, "Spellbook.obj"), "w", encoding="utf8").write("\n".join(lines) + "\n")
open(os.path.join(OUT, "Spellbook.mtl"), "w", encoding="utf8").write(
    f"newmtl SpellbookMat\nKa 1 1 1\nKd 1 1 1\nKs 0 0 0\nd 1\nillum 1\nmap_Kd {TEX}\n")
print("Spellbook", len(tris), "triangles")
