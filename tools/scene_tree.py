# Unity 씬(.unity) 파일을 읽어 오브젝트 나무를 출력 (이름, 위치, 회전, 크기, 레이어, 컴포넌트)
# 사용: python scene_tree.py <scene.unity> [찾을 이름] [--depth N]
import re, sys, collections
path = sys.argv[1]
only = sys.argv[2] if len(sys.argv) > 2 and not sys.argv[2].startswith("--") else None
maxdepth = 99
if "--depth" in sys.argv: maxdepth = int(sys.argv[sys.argv.index("--depth")+1])
txt = open(path, encoding="utf-8").read()
docs = re.split(r"^--- !u!(\d+) &(\d+)( stripped)?\s*$", txt, flags=re.M)
objs = {}
for i in range(1, len(docs), 4):
    cls, fid, stripped, body = docs[i], docs[i+1], docs[i+2], docs[i+3]
    objs[fid] = (cls, body, bool(stripped))
def field(body, name):
    m = re.search(r"^\s*" + name + r":\s*(.*)$", body, re.M); return m.group(1).strip() if m else None
go_name = {}; go_comps = collections.defaultdict(list); go_layer = {}; go_active = {}
tr_of_go = {}; tr_parent = {}; tr_children = collections.defaultdict(list); tr_data = {}
prefab_inst = {}
SCRIPT_GUIDS = {}
for fid,(cls,body,st) in objs.items():
    if cls == "1":
        go_name[fid] = field(body, "m_Name"); go_layer[fid] = field(body, "m_Layer"); go_active[fid] = field(body, "m_IsActive")
    elif cls in ("4", "224"):
        g = re.search(r"m_GameObject: \{fileID: (\d+)\}", body)
        if g: tr_of_go[g.group(1)] = fid
        p = re.search(r"m_Father: \{fileID: (\d+)\}", body); tr_parent[fid] = p.group(1) if p else "0"
        tr_data[fid] = (field(body,"m_LocalPosition"), field(body,"m_LocalRotation"), field(body,"m_LocalScale"))
    elif cls == "1001":
        prefab_inst[fid] = body
    else:
        g = re.search(r"m_GameObject: \{fileID: (\d+)\}", body)
        if g:
            name = cls
            if cls == "114":
                s = re.search(r"m_Script: \{fileID: \d+, guid: (\w+)", body); name = "MB:" + (s.group(1)[:8] if s else "?")
            go_comps[g.group(1)].append(name)
# 스크립트 이름 찾기 (guid → 파일)
import os, glob
assets = os.path.join(os.path.dirname(os.path.dirname(path)))
guid_name = {}
for meta in glob.glob(os.path.join(assets, "**", "*.cs.meta"), recursive=True):
    g = re.search(r"guid: (\w+)", open(meta, encoding="utf-8").read())
    if g: guid_name[g.group(1)[:8]] = os.path.basename(meta)[:-8]
CLS = {"23":"MeshRenderer","33":"MeshFilter","65":"Box","64":"MeshCol","135":"Sphere","136":"Capsule","108":"Light","20":"Camera","95":"Animator","195":"NavAgent","208":"NavObstacle","54":"Rigidbody","143":"CharCtrl","198":"Particles","199":"PRenderer","96":"Trail","120":"Line","137":"SkinnedMR","223":"Canvas","222":"CanvasRenderer","153":"CharJoint","82":"Audio"}
for fid,(cls,body,st) in objs.items():
    if cls in ("4","224") and not st:
        tr_children[tr_parent[fid]].append(fid)
go_of_tr = {v:k for k,v in tr_of_go.items()}
# 프리팹 인스턴스의 이름·위치
inst_name = {}
for fid, body in prefab_inst.items():
    n = re.search(r"propertyPath: m_Name\s+value: (.*)", body)
    par = re.search(r"m_TransformParent: \{fileID: (\d+)\}", body)
    src = re.search(r"m_SourcePrefab: \{fileID: \d+, guid: (\w+)", body)
    def pv(prop):
        m = re.search(r"propertyPath: " + re.escape(prop) + r"\s+value: ([^\n]*)", body); return m.group(1) if m else "0"
    pos = f"({pv('m_LocalPosition.x')}, {pv('m_LocalPosition.y')}, {pv('m_LocalPosition.z')})"
    inst_name[fid] = (n.group(1) if n else "?", par.group(1) if par else "0", src.group(1) if src else "?", pos)
    tr_children[par.group(1) if par else "0"].append("P" + fid)
def fmt(v):
    if not v: return ""
    return re.sub(r"[{}xyzw: ]", "", v)
def show(tr, depth):
    if depth > maxdepth: return
    if tr.startswith("P"):
        n, par, src, pos = inst_name[tr[1:]]
        print("  "*depth + f"[P] {n} pos{pos}")
        return
    g = go_of_tr.get(tr)
    name = go_name.get(g, "?")
    comps = [CLS.get(c, guid_name.get(c[3:], c) if c.startswith("MB:") else c) for c in go_comps.get(g, [])]
    p, r, s = tr_data[tr]
    act = "" if go_active.get(g) == "1" else " (OFF)"
    print("  "*depth + f"{name}{act} L{go_layer.get(g)} pos({fmt(p)}) rot({fmt(r)}) sc({fmt(s)}) [{', '.join(comps)}]")
    for c in tr_children.get(tr, []): show(c, depth+1)
roots = tr_children["0"]
for r in roots:
    if r.startswith("P"):
        if only is None or only == inst_name[r[1:]][0]: show(r, 0)
        continue
    nm = go_name.get(go_of_tr.get(r))
    if only is None or nm == only: show(r, 0)
