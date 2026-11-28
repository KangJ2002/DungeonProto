# 커스텀 모델 생성: OBJ + MTL, KayKit 색상표(8열 x 4행) UV
import math, random, os, sys
OUT = sys.argv[1]
TEX = "kaykit_palette.png"
random.seed(7)

def cell_uv(c, r, t):
    """색상표 칸 (열 c, 행 r 위에서부터), t=0 위쪽 ~ 1 아래쪽"""
    u = (c + 0.5) / 8.0
    t = 0.1 + 0.8 * min(1, max(0, t))
    v = 1.0 - (r + t) / 4.0
    return (u, v)

class Mesh:
    def __init__(s, name): s.name=name; s.tris=[]   # (p0,p1,p2, uv0,uv1,uv2)
    def tri(s, a,b,c, ua,ub,uc, ref=None):
        if ref is not None:
            n=cross(sub(b,a),sub(c,a)); cen=mul(add(add(a,b),c),1/3)
            if sum(x*y for x,y in zip(n,sub(cen,ref)))<0: b,c,ub,uc=c,b,uc,ub
        s.tris.append((a,b,c,ua,ub,uc))
    def write(s, folder, mtlname):
        lines=[f"# {s.name} - Claude Code 생성, 1 unit = 1m, Y 위, 앞 +Z", f"mtllib {s.name}.mtl", f"o {s.name}", f"g {s.name}", f"usemtl {mtlname}"]
        vi=1
        vs=[];vts=[];vns=[];fs=[]
        for (a,b,c,ua,ub,uc) in s.tris:
            n=norm(cross(sub(b,a),sub(c,a)))
            for p,u in ((a,ua),(b,ub),(c,uc)):
                vs.append(p); vts.append(u); vns.append(n)
            fs.append((vi,vi+1,vi+2)); vi+=3
        lines += [f"v {p[0]:.4f} {p[1]:.4f} {p[2]:.4f}" for p in vs]
        lines += [f"vt {u[0]:.4f} {u[1]:.4f}" for u in vts]
        lines += [f"vn {n[0]:.4f} {n[1]:.4f} {n[2]:.4f}" for n in vns]
        lines += [f"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}" for a,b,c in fs]
        open(os.path.join(folder, s.name+".obj"),"w",encoding="utf8").write("\n".join(lines)+"\n")
        open(os.path.join(folder, s.name+".mtl"),"w",encoding="utf8").write(
            f"newmtl {mtlname}\nKa 1 1 1\nKd 1 1 1\nKs 0 0 0\nd 1\nillum 1\nmap_Kd {TEX}\n")
        return len(s.tris)

def sub(a,b): return (a[0]-b[0],a[1]-b[1],a[2]-b[2])
def add(a,b): return (a[0]+b[0],a[1]+b[1],a[2]+b[2])
def mul(a,k): return (a[0]*k,a[1]*k,a[2]*k)
def cross(a,b): return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def norm(a):
    l=math.sqrt(a[0]**2+a[1]**2+a[2]**2) or 1
    return (a[0]/l,a[1]/l,a[2]/l)

def icosphere(sub_n):
    t=(1+5**0.5)/2
    v=[norm(p) for p in [(-1,t,0),(1,t,0),(-1,-t,0),(1,-t,0),(0,-1,t),(0,1,t),(0,-1,-t),(0,1,-t),(t,0,-1),(t,0,1),(-t,0,-1),(-t,0,1)]]
    f=[(0,11,5),(0,5,1),(0,1,7),(0,7,10),(0,10,11),(1,5,9),(5,11,4),(11,10,2),(10,7,6),(7,1,8),(3,9,4),(3,4,2),(3,2,6),(3,6,8),(3,8,9),(4,9,5),(2,4,11),(6,2,10),(8,6,7),(9,8,1)]
    for _ in range(sub_n):
        cache={}; nf=[]
        def mid(i,j):
            k=(min(i,j),max(i,j))
            if k not in cache:
                v.append(norm(mul(add(v[i],v[j]),0.5))); cache[k]=len(v)-1
            return cache[k]
        for a,b,c in f:
            ab,bc,ca=mid(a,b),mid(b,c),mid(c,a)
            nf+= [(a,ab,ca),(b,bc,ab),(c,ca,bc),(ab,bc,ca)]
        f=nf
    return v,f

def revolve(name, profile, seg, col, row, twist=0.0):
    """profile: [(반지름, 높이)] 아래→위. 세로 그라데이션 UV"""
    m=Mesh(name)
    ys=[p[1] for p in profile]; y0,y1=min(ys),max(ys)
    def P(i,j):
        r,y=profile[i]; a=2*math.pi*j/seg + twist*(y-y0)
        return (r*math.cos(a), y, r*math.sin(a))
    def U(i): return cell_uv(col,row,(y1-profile[i][1])/(y1-y0))
    for i in range(len(profile)-1):
        for j in range(seg):
            a,b,c,d=P(i,j),P(i,j+1),P(i+1,j+1),P(i+1,j)
            ref=(0,(profile[i][1]+profile[i+1][1])/2,0)
            if profile[i][0]>1e-6: m.tri(a,c,b,U(i),U(i+1),U(i),ref)
            if profile[i+1][0]>1e-6: m.tri(a,d,c,U(i),U(i+1),U(i+1),ref)
    return m

def box(m, center, size, col, row, tTop=0.2, tBot=0.8):
    cx,cy,cz=center; sx,sy,sz=[x/2 for x in size]
    P=lambda x,y,z:(cx+x*sx,cy+y*sy,cz+z*sz)
    faces=[((1,-1,-1),(1,1,-1),(1,1,1),(1,-1,1)),((-1,-1,1),(-1,1,1),(-1,1,-1),(-1,-1,-1)),
           ((-1,1,-1),(-1,1,1),(1,1,1),(1,1,-1)),((-1,-1,1),(-1,-1,-1),(1,-1,-1),(1,-1,1)),
           ((-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)),((1,-1,-1),(-1,-1,-1),(-1,1,-1),(1,1,-1))]
    for f in faces:
        q=[P(*v) for v in f]; u=[cell_uv(col,row,tTop if v[1]>0 else tBot) for v in f]
        m.tri(q[0],q[1],q[2],u[0],u[1],u[2],center); m.tri(q[0],q[2],q[3],u[0],u[2],u[3],center)

os.makedirs(OUT, exist_ok=True)
report=[]

# 1) 도깨비불: 아래는 둥글고 위로 뾰족, 살짝 비틀린 불꽃 (지름 1, 가운데 = 원점)
prof=[(0.0,-0.45),(0.28,-0.40),(0.44,-0.22),(0.50,0.0),(0.44,0.18),(0.32,0.34),(0.20,0.50),(0.10,0.66),(0.0,0.85)]
report.append(("Wisp", revolve("Wisp",prof,12,2,2,twist=1.2).write(OUT,"WispMat")))

# 2) 파이어볼: 울퉁불퉁한 구 + 뒤(-Z)로 늘어진 불꽃 꼬리 (지름 약 1)
v,f=icosphere(1); m=Mesh("Fireball")
vv=[]
for p in v:
    k=0.5*(0.88+0.24*random.random())
    q=mul(p,k)
    if q[2]<0: q=(q[0]*0.85,q[1]*0.85,q[2]*(1.0+1.6*(-q[2]/0.5)))   # 뒤쪽은 길게
    vv.append(q)
zs=[p[2] for p in vv]; z0,z1=min(zs),max(zs)
for a,b,c in f:
    U=lambda i: cell_uv(0,3,(z1-vv[i][2])/(z1-z0))   # 앞 = 노랑, 꼬리 = 주황
    m.tri(vv[a],vv[b],vv[c],U(a),U(b),U(c),ref=(0,0,0))
report.append(("Fireball", m.write(OUT,"FireballMat")))

# 3) 적 투사체: 가시 공 (기본 12꼭짓점을 가시로, 지름 약 1)
v,f=icosphere(1); m=Mesh("EnemyOrb")
vv=[mul(p,0.5 if i<12 else 0.30) for i,p in enumerate(v)]
for a,b,c in f:
    U=lambda i: cell_uv(0,1,(0.5-vv[i][1]))
    m.tri(vv[a],vv[b],vv[c],U(a),U(b),U(c),ref=(0,0,0))
report.append(("EnemyOrb", m.write(OUT,"EnemyOrbMat")))

# 4) 보스 보호막: 면이 보이는 낮은 다각형 구 (지름 1), 면마다 밝기를 조금씩 다르게
v,f=icosphere(2); m=Mesh("BossShieldMesh")
for a,b,c in f:
    t=random.random()*0.6
    u=cell_uv(0,2,t)
    pa,pb,pc=mul(v[a],0.5),mul(v[b],0.5),mul(v[c],0.5)
    m.tri(pa,pb,pc,u,u,u,ref=(0,0,0))
report.append(("BossShieldMesh", m.write(OUT,"ShieldMat")))

# 5) 열쇠: 고리(위) + 막대 + 이빨 2개, 세로로 섬 (높이 약 0.7, 가운데 = 원점)
m=Mesh("Key"); seg=14; R=0.17; r=0.045; cy=0.2
for i in range(seg):
    for j in range(6):
        def T(ii,jj):
            a=2*math.pi*ii/seg; b=2*math.pi*jj/6
            x=(R+r*math.cos(b))*math.cos(a); y=(R+r*math.cos(b))*math.sin(a)+cy; z=r*math.sin(b)
            return (x,y,z)
        def UU(ii,jj): return cell_uv(2,3,(1-math.sin(2*math.pi*ii/seg))/2)
        p0,p1,p2,p3=T(i,j),T(i+1,j),T(i+1,j+1),T(i,j+1)
        am=2*math.pi*(i+0.5)/seg; ref=(R*math.cos(am),R*math.sin(am)+cy,0)   # 관 가운데
        m.tri(p0,p2,p1,UU(i,j),UU(i+1,j+1),UU(i+1,j),ref); m.tri(p0,p3,p2,UU(i,j),UU(i,j+1),UU(i+1,j+1),ref)
box(m,(0,-0.12,0),(0.07,0.5,0.07),2,3)          # 막대
box(m,(0.07,-0.30,0),(0.08,0.06,0.06),2,3)      # 이빨 1
box(m,(0.06,-0.20,0),(0.06,0.05,0.06),2,3)      # 이빨 2
box(m,(0,0.02,0),(0.12,0.04,0.09),2,3)          # 고리와 막대 사이 마디
report.append(("Key", m.write(OUT,"KeyMat")))


# 6) 바닥 가시: 4×4 = 16개의 뾰족한 사각뿔 (바닥 5m 칸에 맞춤, 밑면 y=0, 끝 y=0.9)
m=Mesh("Spikes"); n=4; gap=1.2; base=0.22; hgt=0.9
for i in range(n):
    for j in range(n):
        cx=(i-(n-1)/2)*gap; cz=(j-(n-1)/2)*gap
        h=hgt*(0.85+0.3*random.random())
        tip=(cx,h,cz)
        corners=[(cx-base,0,cz-base),(cx+base,0,cz-base),(cx+base,0,cz+base),(cx-base,0,cz+base)]
        for k in range(4):
            a,b=corners[k],corners[(k+1)%4]
            m.tri(a,b,tip,cell_uv(3,0,0.9),cell_uv(3,0,0.9),cell_uv(3,0,0.1),ref=(cx,h*0.25,cz))
report.append(("Spikes", m.write(OUT,"SpikesMat")))

for n,c in report: print(n, c, "triangles")
