using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using L = LevelBuilder;

// 메뉴 Dungeon → 동굴 던전 만들기
// LevelBuilder의 동굴 모양(가운데 x, 반폭, 천장 높이)대로 던전 전체를 새로 만든다.
//  1) Level 아래: 바닥 조각·벽 조각(Kenney 동굴, 푸른 회색)·천장(직접 만든 메시)·충돌 상자
//  2) 바위 기둥·벽가 바위(KayKit 숲), 세운 횃불, 방 3 바위 단상, 구역 사이 통로의 "몬스터 금지 구역"
//  3) 씬 오브젝트: 열쇠·문 정리(열쇠 없이 이어진 동굴), 구역 관리·체크포인트, 몬스터, 가시, 물약, 보스 동굴 바위 문
//  4) 구역별 장식, 시작 화면, NavMesh 굽기 → 씬 저장
// 늘 같은 결과가 나오도록 무작위는 모두 고정된 seed를 쓴다. 여러 번 눌러도 된다.
public static class DungeonCaveSetup
{
    const string ScenePath = "Assets/Scenes/Dungeon.unity";
    const string NavDir = "Assets/Scenes/Dungeon";
    const string CaveDir = "Assets/Models/Cave/";
    const string RockDir = "Assets/Models/Rocks/";
    const string KayKitDir = "Assets/Models/fbx/";

    // 불러온 조각들
    static GameObject wallA, wallB, stalagmite, floorPlain, floorDetail, floorDetailA, raised, gateRock, stairs, torchStand;
    static GameObject[] pillarRocks, bigRocks, smallRocks;
    static Material caveMat, rockMat, ceilingMat;
    static readonly Dictionary<GameObject, Bounds> sizeCache = new Dictionary<GameObject, Bounds>();

    static Transform level, gFloor, gWalls, gRocks, gTorches, gPlatforms, gCollision, gDeco;
    static int envLayer;
    static readonly List<Vector3> torchSpots = new List<Vector3>();   // 바위·장식이 횃불을 가리지 않게
    // 이미 놓인 바위·종유석·기둥·수정·장식의 바닥 넓이 → 뒤에 놓는 장식(통·상자 등)이 겹치지 않게
    public static readonly List<Bounds> Obstacles = new List<Bounds>();

    // 놓인 모델의 자리를 기록
    public static void AddObstacle(GameObject g) => Obstacles.Add(WorldBounds(g));

    // 이 모델이 이미 놓인 것과 바닥에서(X·Z) 겹치는지. gap = 사이에 남길 틈
    public static bool Overlaps(GameObject g, float gap)
    {
        Bounds b = WorldBounds(g);
        foreach (Bounds o in Obstacles)
            if (b.min.x < o.max.x + gap && b.max.x > o.min.x - gap && b.min.z < o.max.z + gap && b.max.z > o.min.z - gap)
                return true;
        return false;
    }

    [MenuItem("Dungeon/동굴 던전 만들기")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("동굴 던전", "Dungeon 씬을 연 상태에서 실행해 주세요.", "확인");
            return;
        }
        if (!LoadAssets()) return;
        envLayer = LayerMask.NameToLayer("Environment");
        sizeCache.Clear();
        torchSpots.Clear();
        Obstacles.Clear();

        // 시작 화면을 먼저 다시 만든다 (규칙 글이 바뀌었고, 이 메뉴가 씬을 저장하므로 순서상 먼저)
        DungeonTitleSetup.Run();

        // ── 1) 레벨
        GameObject levelGo = Root("Level");
        if (levelGo == null) { levelGo = new GameObject("Level"); levelGo.AddComponent<L>(); }
        level = levelGo.transform;
        level.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        level.localScale = Vector3.one;
        for (int i = level.childCount - 1; i >= 0; i--) Object.DestroyImmediate(level.GetChild(i).gameObject);
        gFloor = Group("Floor"); gWalls = Group("Walls"); gRocks = Group("Rocks"); gTorches = Group("Torches");
        gPlatforms = Group("Platforms"); gCollision = Group("Collision"); gDeco = Group("Decorations");

        BuildFloor();
        BuildWalls();
        BuildCeiling();
        BuildPlatforms();
        BuildTorches();
        DungeonCaveGlow.Run(level, torchSpots);     // 빛나는 수정·버섯 (바위·장식이 이 자리를 피함)
        BuildPillars();
        BuildWallRocks();
        BuildNoMonsterZones();

        // ── 2) 씬 오브젝트
        RemoveKeysAndDoors();
        SetupRooms();
        DungeonCaveLayout.PlaceAll();
        PlaceSpikes();
        SetupBossArea();
        PlacePlayerAndTitleCam();
        DungeonCaveGlow.SetupAmbience();           // 구역별 주변광·안개 + 떠다니는 먼지·불티

        // ── 3) 장식 → NavMesh
        DungeonCaveDecor.Run(gDeco, torchSpots);
        BakeAll(levelGo);
        SnapAgentsToNavMesh();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Transform glow = level.Find("Glow");
        Debug.Log($"동굴 던전 완료: 벽 {gWalls.childCount}, 바닥 {gFloor.childCount}, 바위 {gRocks.childCount}, 횃불 {gTorches.childCount}, 장식 {gDeco.childCount}, 수정·버섯 {(glow != null ? glow.childCount : 0)}개. NavMesh를 굽고 씬을 저장했습니다.");
    }

    // ───────────────────────── 에셋 ─────────────────────────

    static bool LoadAssets()
    {
        wallA = Load(CaveDir + "template-wall.fbx");
        wallB = Load(CaveDir + "template-wall-detail-a.fbx");
        stalagmite = Load(CaveDir + "template-detail.fbx");
        floorPlain = Load(CaveDir + "template-floor.fbx");
        floorDetail = Load(CaveDir + "template-floor-detail.fbx");
        floorDetailA = Load(CaveDir + "template-floor-detail-a.fbx");
        raised = Load(CaveDir + "template-floor-layer-raised.fbx");
        gateRock = Load(CaveDir + "gate-rock.fbx");
        stairs = Load(KayKitDir + "stairs_wide.fbx");
        pillarRocks = new[] { "Rock_1_N", "Rock_1_O", "Rock_1_P", "Rock_1_Q" }.Select(n => Load(RockDir + n + ".fbx")).ToArray();
        bigRocks = new[] { "Rock_1_J", "Rock_1_K", "Rock_1_L", "Rock_1_M", "Rock_2_E", "Rock_2_F", "Rock_2_G", "Rock_2_H" }.Select(n => Load(RockDir + n + ".fbx")).ToArray();
        smallRocks = new[] { "Rock_1_D", "Rock_1_E", "Rock_1_G", "Rock_1_H", "Rock_1_I", "Rock_2_B", "Rock_2_C", "Rock_2_D" }.Select(n => Load(RockDir + n + ".fbx")).ToArray();

        caveMat = MakeMaterial("Assets/Materials/M_Cave.mat", CaveDir + "cave_colormap.png", Color.white, false);
        rockMat = MakeMaterial("Assets/Materials/M_Rock.mat", RockDir + "forest_texture.png", new Color(0.82f, 0.86f, 0.95f), false);
        ceilingMat = MakeMaterial("Assets/Materials/M_CaveCeiling.mat", null, new Color(0.13f, 0.14f, 0.18f), true);
        torchStand = MakeTorchStand();

        bool ok = wallA && wallB && stalagmite && floorPlain && floorDetail && floorDetailA && raised && gateRock && stairs && torchStand
                  && pillarRocks.All(x => x) && bigRocks.All(x => x) && smallRocks.All(x => x);
        if (!ok) Debug.LogError("동굴 던전: 빠진 모델이 있습니다. Assets/Models/Cave·Rocks 폴더를 확인하세요.");
        return ok;
    }

    static GameObject Load(string path)
    {
        var g = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (g == null) Debug.LogError("동굴 던전: 모델을 찾을 수 없습니다: " + path);
        return g;
    }

    // URP Lit 머티리얼 (있으면 값만 다시 넣음). twoSided = 앞뒤 모두 그림 (천장)
    static Material MakeMaterial(string path, string texPath, Color color, bool twoSided)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        if (texPath != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", 0f);
        m.SetFloat("_Cull", twoSided ? 0f : 2f);
        m.doubleSidedGI = twoSided;
        EditorUtility.SetDirty(m);
        return m;
    }

    // 바닥에 세우는 횃불 프리팹: 기존 벽 횃불(빛·흔들림·소리)을 그대로 쓰고 모양만 KayKit 세운 횃불로
    static GameObject MakeTorchStand()
    {
        const string path = "Assets/Prefabs/TorchStand.prefab";
        var wallTorch = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Torch.prefab");
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitDir + "torch.fbx");
        if (wallTorch == null || model == null) return null;

        var root = (GameObject)PrefabUtility.InstantiatePrefab(wallTorch);
        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        root.name = "TorchStand";
        root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        // 벽 횃불 모양(메시) 지우기 — 빛·불꽃 효과는 남김
        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mf = mr.GetComponent<MeshFilter>();
            Object.DestroyImmediate(mr);
            if (mf != null) Object.DestroyImmediate(mf);
        }
        Light light = root.GetComponentInChildren<Light>(true);

        // 세운 횃불 모델: 높이 2.2m가 되게
        var m = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        m.name = "Model";
        Bounds b = WorldBounds(m);
        float s = 2.2f / Mathf.Max(0.01f, b.size.y);
        m.transform.localScale = Vector3.one * s;
        b = WorldBounds(m);
        m.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        b = WorldBounds(m);

        // 빛·불꽃을 횃불 꼭대기로 (빛 자식에 달린 것들이 함께 움직이도록 빛 기준으로 옮김)
        if (light != null)
        {
            Vector3 top = new Vector3(0f, b.max.y + 0.25f, 0f);
            Transform lt = light.transform;
            Vector3 delta = top - lt.position;
            foreach (Transform c in root.transform)
                if (c != m.transform) c.position += delta;
            DungeonCaveGlow.AddEmbers(root, light.transform.position);   // 불꽃에서 튀어 오르는 불티
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ───────────────────────── 바닥 ─────────────────────────

    // 5m 칸 바닥 조각을 동굴 안(벽 밑까지)에만 깐다 + 10m마다 보이지 않는 바닥 충돌 상자
    static void BuildFloor()
    {
        var rnd = new System.Random(7);
        float s = ScaleToWidth(floorPlain, 5f);
        for (float z = L.StartZ - 2.5f; z > L.EndZ - 2.5f; z -= 5f)
            for (float x = -45f + 2.5f; x < 45f; x += 5f)
            {
                if (!NearCave(x, z, 2.5f)) continue;
                int pick = rnd.Next(10);
                GameObject p = pick < 6 ? floorPlain : pick < 8 ? floorDetail : floorDetailA;
                Place(p, gFloor, new Vector3(x, 0f, z), Quaternion.Euler(0f, 90f * rnd.Next(4), 0f), Vector3.one * s, caveMat);
            }

        for (float z0 = L.StartZ + 1f; z0 > L.EndZ - 1f; z0 -= 10f)
        {
            float z1 = Mathf.Max(z0 - 10f, L.EndZ - 1f);
            float minX = float.MaxValue, maxX = float.MinValue;
            for (float z = z0; z >= z1; z -= 0.5f)
            {
                float zc = Mathf.Clamp(z, L.EndZ, L.StartZ);
                minX = Mathf.Min(minX, L.CenterX(zc) - L.HalfWidth(zc));
                maxX = Mathf.Max(maxX, L.CenterX(zc) + L.HalfWidth(zc));
            }
            Box("Col_Floor", new Vector3((minX + maxX) / 2f, -0.1f, (z0 + z1) / 2f),
                new Vector3(maxX - minX + 6f, 0.2f, z0 - z1 + 0.5f), Quaternion.identity);
        }
    }

    // 칸(가운데 x,z, 반 크기 half)의 어느 한 점이라도 벽에서 2.5m 안쪽 바깥까지면 true (벽 밑까지 바닥이 깔리게)
    static bool NearCave(float x, float z, float half)
    {
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                float px = x + i * half, pz = Mathf.Clamp(z + j * half, L.EndZ - 1f, L.StartZ + 1f);
                float zz = Mathf.Clamp(pz, L.EndZ, L.StartZ);
                if (Mathf.Abs(px - L.CenterX(zz)) < L.HalfWidth(zz) + 2.5f) return true;
            }
        return false;
    }

    // ───────────────────────── 벽 ─────────────────────────

    // 동굴 테두리(왼쪽 벽 → 끝 막힘 → 오른쪽 벽 → 앞 막힘)를 한 바퀴 도는 선을 만들고,
    // 3.6m마다 Kenney 벽 조각(폭 5m)을 안쪽을 보게 세운다 (서로 조금씩 겹쳐서 틈이 안 보임)
    // 충돌은 이웃한 두 점 사이마다 벽 뒤쪽에 상자 하나
    static void BuildWalls()
    {
        List<Vector3> loop = Outline();
        List<Vector3> pts = Resample(loop, 3.6f);
        var rnd = new System.Random(11);

        float s = ScaleToWidth(wallA, 5f);
        Bounds wb = Measure(wallA);
        bool faceIsMinusZ = wb.center.z < 0f;                 // 벽 몸통이 -Z 쪽 = 울퉁불퉁한 앞면이 -Z
        Debug.Log($"동굴 벽 조각 크기(배율 1): {wb.size}, 가운데 {wb.center}, 배율 {s:0.00}, 앞면 {(faceIsMinusZ ? "-Z" : "+Z")}");

        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 p = pts[i];
            Vector3 n = InwardNormal(pts, i);
            // 앞면이 안쪽(n)을 보게: 앞면이 -Z면 모델의 +Z가 바깥(-n)을 봐야 함
            Quaternion rot = Quaternion.LookRotation(faceIsMinusZ ? -n : n) * Quaternion.Euler(0f, (float)(rnd.NextDouble() * 10 - 5), 0f);
            GameObject piece = rnd.Next(10) < 6 ? wallA : wallB;
            float sy = s * (1.05f + (float)rnd.NextDouble() * 0.2f);
            // 뒷면을 테두리에서 2.1m 바깥에 → 앞면 밑동이 테두리 0.6m 안쪽까지 나옴
            Place(piece, gWalls, p - n * 2.1f, rot, new Vector3(s, sy, s), caveMat);
        }

        // 충돌 상자: 안쪽 면이 정확히 테두리에 오도록 두께 2의 상자를 1m 바깥에
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 a = pts[i], b = pts[(i + 1) % pts.Count];
            Vector3 mid = (a + b) / 2f;
            Vector3 along = b - a;
            if (along.sqrMagnitude < 0.0001f) continue;
            Vector3 n = Vector3.Cross(Vector3.up, along.normalized);
            if (!L.Inside(mid.x + n.x * 0.6f, mid.z + n.z * 0.6f)) n = -n;
            Box("Col_Wall", new Vector3(mid.x, 5f, mid.z) - n * 1f, new Vector3(along.magnitude + 0.8f, 12f, 2f), Quaternion.LookRotation(n));
        }
    }

    // 동굴 테두리 한 바퀴 (0.25m 간격)
    static List<Vector3> Outline()
    {
        var left = new List<Vector3>();
        var right = new List<Vector3>();
        for (float z = L.StartZ; z >= L.EndZ - 0.001f; z -= 0.25f)
        {
            float c = L.CenterX(z), h = L.HalfWidth(z);
            left.Add(new Vector3(c - h, 0f, z));
            right.Add(new Vector3(c + h, 0f, z));
        }
        var loop = new List<Vector3>(left);
        AddLine(loop, left[left.Count - 1], right[right.Count - 1]);   // 끝 막힘
        right.Reverse();
        loop.AddRange(right);
        AddLine(loop, right[right.Count - 1], left[0]);                // 앞 막힘
        return loop;
    }

    static void AddLine(List<Vector3> list, Vector3 a, Vector3 b)
    {
        int n = Mathf.CeilToInt(Vector3.Distance(a, b) / 0.25f);
        for (int i = 1; i < n; i++) list.Add(Vector3.Lerp(a, b, i / (float)n));
    }

    // 닫힌 선을 같은 간격(step)으로 다시 찍기
    static List<Vector3> Resample(List<Vector3> loop, float step)
    {
        var result = new List<Vector3> { loop[0] };
        float carry = 0f;
        for (int i = 0; i < loop.Count; i++)
        {
            Vector3 a = loop[i], b = loop[(i + 1) % loop.Count];
            float len = Vector3.Distance(a, b);
            float t = step - carry;
            while (t <= len)
            {
                result.Add(Vector3.Lerp(a, b, t / len));
                t += step;
            }
            carry = len - (t - step);
        }
        return result;
    }

    // i번째 점에서 동굴 안쪽을 향하는 방향
    static Vector3 InwardNormal(List<Vector3> pts, int i)
    {
        Vector3 a = pts[(i - 1 + pts.Count) % pts.Count], b = pts[(i + 1) % pts.Count];
        Vector3 t = (b - a); t.y = 0f;
        Vector3 n = Vector3.Cross(Vector3.up, t.normalized);
        Vector3 p = pts[i];
        if (!L.Inside(p.x + n.x * 0.6f, p.z + n.z * 0.6f)) n = -n;
        return n;
    }

    // ───────────────────────── 천장 ─────────────────────────

    // 둥근 바위 천장: 가운데는 CeilingAt(z), 벽 쪽으로 갈수록 내려와 벽 꼭대기보다 낮게 (틈이 안 보임)
    // 1m 간격 격자 + 펄린 노이즈로 울퉁불퉁하게. 아래에서 보이도록 면 방향을 아래로, 충돌도 붙임
    public static float DomeY(float x, float z)
    {
        float c = L.CenterX(z), h = L.HalfWidth(z);
        float t = Mathf.Clamp01((x - (c - h)) / (2f * h));
        float top = L.CeilingAt(z);
        float edge = L.EdgeY - 0.4f;
        float bump = (Mathf.PerlinNoise(x * 0.25f + 50f, z * 0.25f + 50f) - 0.5f) * 0.9f;
        float shape = Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t)));   // sin(π)가 -0.00000009처럼 나와도 NaN이 안 되게
        return edge + (top - edge) * shape + bump * shape;
    }

    static void BuildCeiling()
    {
        const int Cols = 14;
        var verts = new List<Vector3>();
        var uvs = new List<Vector2>();
        var tris = new List<int>();
        int rows = 0;
        for (float z = L.StartZ + 1f; z >= L.EndZ - 1f - 0.001f; z -= 1f)
        {
            float zc = Mathf.Clamp(z, L.EndZ, L.StartZ);
            float c = L.CenterX(zc), h = L.HalfWidth(zc) + 2.2f;
            for (int j = 0; j <= Cols; j++)
            {
                float x = c - h + 2f * h * j / Cols;
                verts.Add(new Vector3(x, DomeY(x, zc), z));
                uvs.Add(new Vector2(x * 0.1f, z * 0.1f));
            }
            rows++;
        }
        for (int i = 0; i < rows - 1; i++)
            for (int j = 0; j < Cols; j++)
            {
                int a = i * (Cols + 1) + j, b = a + 1, c = a + Cols + 1, d = c + 1;
                // 아래에서 볼 때 앞면이 되게 (a, c, b) 순서
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }

        var mesh = new Mesh { name = "CaveCeiling" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        const string dir = "Assets/Models/Generated";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Models", "Generated");
        string path = dir + "/CaveCeiling.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);

        var go = new GameObject("Ceiling");
        go.transform.SetParent(level, false);
        go.layer = envLayer;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = ceilingMat;
        go.AddComponent<MeshCollider>().sharedMesh = mesh;
        go.AddComponent<NavMeshModifier>().ignoreFromBuild = true;   // 길찾기 바닥 굽기에서 뺌 (충돌은 그대로)
    }

    // ───────────────────────── 방 3 바위 단상 ─────────────────────────

    // 칸 1·3의 양쪽 벽 쪽에 높이 2.5 단상 (길이 10) + 양 끝 경사로 (길이 4)
    // 길 방향에 맞춰 돌린 "단상 기준 좌표"로 만든다: +Z = 입구 쪽, +X = 오른쪽
    public static Quaternion PlatformRotation(int zone)
    {
        Vector3 back = -L.Forward(L.ZoneZ(L.Room3, zone));
        return Quaternion.LookRotation(back);
    }

    public static Vector3 PlatformCenter(int zone, int side)
    {
        float z = L.ZoneZ(L.Room3, zone);
        Quaternion q = PlatformRotation(zone);
        return new Vector3(L.CenterX(z), 0f, z) + q * new Vector3(side * L.PlatformSide, 0f, 0f);
    }

    static void BuildPlatforms()
    {
        float P = L.PlatformH, len = L.PlatformLen, S = L.StairLen, W = L.PlatformW;
        float slope = Mathf.Atan2(P, S) * Mathf.Rad2Deg;
        float rampLen = Mathf.Sqrt(P * P + S * S);
        const float Thick = 3f;
        Vector3 nN = new Vector3(0f, S, P).normalized;
        Vector3 nS = new Vector3(0f, nN.y, -nN.z);
        Bounds rb = Measure(raised);
        Vector3 raisedScale = new Vector3(W / rb.size.x, P / rb.size.y, (len / 2f) / rb.size.z);
        Vector3 stairScale = new Vector3(W / 5.75f, P / 5.875f, S / 7.5f);     // KayKit stairs_wide 원래 크기 기준

        foreach (int zone in new[] { 1, 3 })
            foreach (int side in new[] { -1, 1 })
            {
                Quaternion q = PlatformRotation(zone);
                Vector3 c = PlatformCenter(zone, side);
                Vector3 W2(Vector3 local) => c + q * local;

                // 보이는 단상: 솟은 바위 바닥 2개
                foreach (float lz in new[] { -len / 4f, len / 4f })
                    Place(raised, gPlatforms, W2(new Vector3(0f, 0f, lz)) - q * new Vector3(rb.center.x * raisedScale.x, 0f, rb.center.z * raisedScale.z),
                          q, raisedScale, caveMat);
                // 보이는 계단 (높은 쪽이 모델의 -Z: 입구 쪽 계단은 그대로, 안쪽 계단은 180°)
                Place(stairs, gPlatforms, W2(new Vector3(0f, 0f, len / 2f + S / 2f)), q, stairScale, null);
                Place(stairs, gPlatforms, W2(new Vector3(0f, 0f, -len / 2f - S / 2f)), q * Quaternion.Euler(0f, 180f, 0f), stairScale, null);

                // 충돌: 단상 상자 + 경사로 2개
                Box("Col_Platform", W2(new Vector3(0f, P / 2f, 0f)), new Vector3(W, P, len), q);
                Box("Col_Ramp", W2(new Vector3(0f, P / 2f, len / 2f + S / 2f) - nN * (Thick / 2f)), new Vector3(W, Thick, rampLen), q * Quaternion.Euler(slope, 0f, 0f));
                Box("Col_Ramp", W2(new Vector3(0f, P / 2f, -len / 2f - S / 2f) - nS * (Thick / 2f)), new Vector3(W, Thick, rampLen), q * Quaternion.Euler(-slope, 0f, 0f));

                // 단상 위 횃불 (벽 쪽 끝)
                Torch(W2(new Vector3(side * (W / 2f - 0.8f), P, 0f)));
            }
    }

    // ───────────────────────── 횃불 ─────────────────────────

    static void BuildTorches()
    {
        foreach (var r in new[] { L.Room1, L.Room2, L.Room3 })
            for (int zone = 0; zone < L.ZoneCount(r); zone++)
            {
                if (r == L.Room3 && zone % 2 == 1) continue;          // 단상 칸은 단상 위에 따로
                Torch(L.ZonePoint(r, zone, -99f, 0f, 5f, 1.6f));       // 왼쪽 벽가 (앞쪽)
                Torch(L.ZonePoint(r, zone, 99f, 0f, -5f, 1.6f));       // 오른쪽 벽가 (뒤쪽)
            }
        // 구역 사이 통로 (가운데에서 한쪽)
        foreach (float z in new[] { (L.Room1.ZBottom + L.Room2.zTop) / 2f, (L.Room2.ZBottom + L.Room3.zTop) / 2f, L.Room3.ZBottom - 4f })
            Torch(new Vector3(-L.NeckHalf + 1.3f, 0f, z));
        // 보스 동굴: 둘레 6개 (문 쪽은 피함)
        for (int i = 0; i < 6; i++)
        {
            float a = (30f + 60f * i) * Mathf.Deg2Rad;
            Torch(new Vector3(Mathf.Sin(a) * (L.Boss.halfW - 1.8f), 0f, L.Boss.CenterZ + Mathf.Cos(a) * (L.Boss.halfW - 1.8f)));
        }

        // 출구 통로 끝: 바깥 빛이 새어 드는 느낌의 하얀 빛
        var exitLight = new GameObject("ExitDaylight");
        exitLight.transform.SetParent(gTorches, false);
        exitLight.transform.position = new Vector3(0f, 3f, L.EndZ + 1.5f);
        var lt = exitLight.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.color = new Color(0.85f, 0.93f, 1f);
        lt.intensity = 8f;
        lt.range = 14f;
    }

    static void Torch(Vector3 pos)
    {
        var t = (GameObject)PrefabUtility.InstantiatePrefab(torchStand, gTorches);
        t.transform.position = pos;
        DungeonCaveGlow.TintTorch(t);              // 구역 색 횃불
        torchSpots.Add(pos);
    }

    // ───────────────────────── 바위 ─────────────────────────

    // 넓은 칸 안의 바위 기둥 (예전 벽돌 기둥 자리). 천장에 닿을 만큼 키워 동굴 기둥처럼
    static void BuildPillars()
    {
        var rnd = new System.Random(23);
        foreach (var r in new[] { L.Room1, L.Room2, L.Room3 })
            for (int zone = 0; zone < L.ZoneCount(r); zone++)
            {
                Vector2[] spots;
                if (r == L.Room1) spots = new[] { new Vector2(-6f, -8f), new Vector2(6f, 8f) };
                else if (r == L.Room3 && zone % 2 == 1) spots = new[] { new Vector2(0f, -9f), new Vector2(0f, 9f) };
                else spots = new[] { new Vector2(-9.6f, -8.3f), new Vector2(9.6f, 8.3f), new Vector2(9.6f, -8.3f) };
                foreach (Vector2 s in spots)
                    PillarRock(L.ZonePoint(r, zone, s.x, 0f, s.y, 3f), rnd);
            }
        // 보스 동굴: 대각선 12m에 4개
        foreach (Vector2 s in new[] { new Vector2(-8.5f, -8.5f), new Vector2(8.5f, -8.5f), new Vector2(-8.5f, 8.5f), new Vector2(8.5f, 8.5f) })
            PillarRock(new Vector3(s.x, 0f, L.Boss.CenterZ + s.y), rnd);
    }

    static void PillarRock(Vector3 pos, System.Random rnd)
    {
        GameObject prefab = pillarRocks[rnd.Next(pillarRocks.Length)];
        Bounds b = Measure(prefab);
        float height = DomeY(pos.x, pos.z) + 0.4f;                 // 천장 속까지 살짝 파고들게
        float s = height / b.size.y;
        var g = Place(prefab, gRocks, pos, Quaternion.Euler(0f, rnd.Next(360), 0f), Vector3.one * s, rockMat);
        GroundIt(g, 0f);
        AddObstacle(g);
        AddBoxCollider(g, 0.6f);     // 울퉁불퉁한 모양이라 충돌은 조금 작게 (옆 몬스터가 끼지 않게)
    }

    // 벽가 큰 바위·작은 돌 (울퉁불퉁한 동굴 느낌). 구역 안에서만, 횃불 바로 옆은 피함
    static void BuildWallRocks()
    {
        var rnd = new System.Random(31);
        List<Vector3> pts = Resample(Outline(), 7.5f);
        for (int i = 0; i < pts.Count; i++)
        {
            Vector3 p = pts[i];
            bool inRoom = L.Room1.Contains(p.z) || L.Room2.Contains(p.z) || L.Room3.Contains(p.z)
                          || Mathf.Abs(p.z - L.Boss.CenterZ) < L.Boss.halfW - 4f;
            if (!inRoom || L.HalfWidth(p.z) < 7f) continue;                 // 좁은 목에는 놓지 않음 (길 막힘)
            bool platformZone = L.Room3.Contains(p.z) && Mathf.FloorToInt((L.Room3.zTop - p.z) / L.ZoneLen) % 2 == 1;
            if (platformZone) continue;                                      // 방 3 단상 칸은 벽 쪽이 단상
            if (torchSpots.Any(t => (t - p).sqrMagnitude < 3.5f * 3.5f)) continue;
            Vector3 n = InwardNormal(pts, i);
            int kind = rnd.Next(10);

            if (kind < 5)
            {
                // 큰 바위: 절반쯤 벽에 묻히게
                GameObject prefab = bigRocks[rnd.Next(bigRocks.Length)];
                float s = 0.6f + (float)rnd.NextDouble() * 0.35f;
                var g = Place(prefab, gRocks, p + n * 0.9f, Quaternion.Euler(0f, rnd.Next(360), 0f), Vector3.one * s, rockMat);
                GroundIt(g, -0.2f);
                AddBoxCollider(g, 0.7f);
                AddObstacle(g);
            }
            else if (kind < 7)
            {
                // 종유석 덩어리 (Kenney)
                float s = ScaleToWidth(wallA, 5f) * 0.8f;
                var g = Place(stalagmite, gRocks, p + n * 1.2f, Quaternion.Euler(0f, rnd.Next(360), 0f), Vector3.one * s, caveMat);
                GroundIt(g, 0f);
                AddBoxCollider(g, 0.6f);
                AddObstacle(g);
            }
            // 작은 돌 1~2개 (충돌 없음, 발에 걸리지 않을 만큼 작게)
            int pebbles = 1 + rnd.Next(2);
            for (int k = 0; k < pebbles; k++)
            {
                GameObject prefab = smallRocks[rnd.Next(smallRocks.Length)];
                Vector3 along = Vector3.Cross(n, Vector3.up);
                Vector3 pos = p + n * (1.6f + (float)rnd.NextDouble() * 1.2f) + along * ((float)rnd.NextDouble() * 4f - 2f);
                var g = Place(prefab, gRocks, pos, Quaternion.Euler(0f, rnd.Next(360), 0f), Vector3.one * (0.35f + (float)rnd.NextDouble() * 0.25f), rockMat);
                GroundIt(g, -0.05f);
            }
        }
    }

    // ───────────────────────── 몬스터 금지 구역 ─────────────────────────

    // 보스 동굴로 들어가는 통로와 출구 통로는 길찾기 바닥을 만들지 않음 → 해골은 보스 동굴에 못 들어옴
    // (구역 1·2·3 사이는 막지 않음: 대신 몬스터가 제자리에서 leashRange보다 멀어지면 돌아감 = EnemyBase)
    static void BuildNoMonsterZones()
    {
        NoMonsterZone(L.Room3.ZBottom, L.Boss.zTop);
        NoMonsterZone(L.Boss.ZBottom, L.EndZ);
    }

    static void NoMonsterZone(float zFrom, float zTo)
    {
        var go = new GameObject("NoMonsterZone");
        go.transform.SetParent(level, false);
        go.layer = envLayer;                                   // 굽기는 Environment 레이어만 봄
        var v = go.AddComponent<NavMeshModifierVolume>();
        v.center = new Vector3(0f, 2f, (zFrom + zTo) / 2f);
        v.size = new Vector3(20f, 6f, Mathf.Abs(zFrom - zTo));
        v.area = 1;                                            // Not Walkable
    }

    // ───────────────────────── 씬 오브젝트 ─────────────────────────

    // 열쇠 없이 이어진 동굴: 열쇠와 구역 사이 문(입구·출구)을 없앤다 (보스 동굴 바위 문은 남김)
    static void RemoveKeysAndDoors()
    {
        foreach (string n in new[] { "Key", "Key_Room2", "Key_Room3", "Door", "Room2_EntranceDoor", "Room2_ExitDoor", "Room3_EntranceDoor", "Room3_ExitDoor" })
        {
            GameObject g = Root(n);
            if (g != null) Object.DestroyImmediate(g);
        }
    }

    // 구역 1·2·3 관리자 (몬스터 묶음, 물약, 시작 위치, 입장 트리거)
    static void SetupRooms()
    {
        var potionPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/HealthPotion.prefab");
        RoomInfoSetup(1, L.Room1, potionPrefab);
        RoomInfoSetup(2, L.Room2, potionPrefab);
        RoomInfoSetup(3, L.Room3, potionPrefab);
        Recreate("Potion_CorridorC", potionPrefab, new Vector3(0f, 0.6f, L.Boss.zTop + 6f));
    }

    static void RoomInfoSetup(int n, L.RoomInfo r, GameObject potionPrefab)
    {
        string p = "Room" + n;
        GameObject enemies = Root("Enemies_" + p);
        if (enemies == null && n == 1) enemies = Root("Enemies");
        if (enemies == null) enemies = new GameObject("Enemies_" + p);
        enemies.name = "Enemies_" + p;

        // 물약: 구역 끝 (다 잡으면 나타남)
        GameObject potion = Recreate("Potion_" + p, potionPrefab, new Vector3(2f, 0.6f, r.ZBottom + 3f));

        // 다시 시작할 때 서는 곳: 구역 입구 4m 앞 통로 (구역 1은 처음 자리라 없음)
        Transform spawn = null;
        if (n > 1)
        {
            DestroyRoot(p + "_Spawn");
            var sp = new GameObject(p + "_Spawn");
            sp.transform.SetPositionAndRotation(new Vector3(0f, 0f, r.zTop + 4f), Quaternion.Euler(0f, 180f, 0f));
            spawn = sp.transform;
        }

        // 관리자 (예전 이름 Room1Manager도 받아 줌)
        GameObject rmGo = Root("RoomManager_" + n);
        if (rmGo == null && n == 1) rmGo = Root("Room1Manager");
        if (rmGo == null) rmGo = new GameObject("RoomManager_" + n);
        rmGo.name = "RoomManager_" + n;
        rmGo.transform.position = Vector3.zero;
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(rmGo);
        var rm = rmGo.GetComponent<RoomManager>();
        if (rm == null) rm = rmGo.AddComponent<RoomManager>();
        rm.roomNumber = n;
        rm.enemiesParent = enemies.transform;
        rm.key = null;
        rm.potion = potion;
        rm.entranceDoor = null;
        rm.spawnPoint = spawn;
        EditorUtility.SetDirty(rm);

        // 입장 트리거: 구역 입구 3m 안쪽부터 구역 끝까지 (휘어진 폭을 모두 덮는 상자)
        DestroyRoot(p + "_Trigger");
        if (n > 1)
        {
            float minX, maxX;
            RoomXRange(r, out minX, out maxX);
            var trig = new GameObject(p + "_Trigger");
            float len = r.length - 3f;
            trig.transform.position = new Vector3((minX + maxX) / 2f, 4f, r.zTop - 3f - len / 2f);
            var box = trig.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(maxX - minX, 8f, len);
            trig.AddComponent<RoomEntryTrigger>().room = rm;
        }
    }

    // 구역 전체가 차지하는 x 범위
    public static void RoomXRange(L.RoomInfo r, out float minX, out float maxX)
    {
        minX = float.MaxValue; maxX = float.MinValue;
        for (float z = r.zTop; z >= r.ZBottom; z -= 0.5f)
        {
            minX = Mathf.Min(minX, L.CenterX(z) - L.HalfWidth(z));
            maxX = Mathf.Max(maxX, L.CenterX(z) + L.HalfWidth(z));
        }
    }

    // 방 2 칸 1·2 가운데에 가시 2×2 (대각선끼리 같은 무리, 두 무리가 번갈아)
    static void PlaceSpikes()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SpikeTrap.prefab");
        DestroyRoot("Traps_Room2");
        var parent = new GameObject("Traps_Room2");
        int i = 0;
        foreach (int zone in new[] { 1, 2 })
        {
            float z = L.ZoneZ(L.Room2, zone);
            Vector3 c = new Vector3(L.CenterX(z), 0f, z);
            Quaternion q = Quaternion.LookRotation(-L.Forward(z));
            var spots = new (Vector3 local, float phase)[]
            {
                // 몬스터 무리(칸 가운데)보다 입구 쪽 7~12m: 무리에 다가가려면 가시밭을 지나야 함
                (new Vector3(-2.5f, 0f, 12f), 0f), (new Vector3(2.5f, 0f, 7f), 0f),
                (new Vector3(2.5f, 0f, 12f), 0.5f), (new Vector3(-2.5f, 0f, 7f), 0.5f),
            };
            foreach (var s in spots)
            {
                var t = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
                t.name = "SpikeTrap_" + (++i);
                t.transform.SetPositionAndRotation(c + q * s.local, q);
                t.GetComponent<SpikeTrap>().phase = s.phase;
            }
        }
    }

    // 보스 동굴: 보스·트리거·바위 문 2개·시작 위치·탈출 지점
    static void SetupBossArea()
    {
        var b = L.Boss;
        GameObject boss = Move("Boss", new Vector3(0f, 0f, b.CenterZ));
        if (boss != null)
        {
            var bc = boss.GetComponent<BossController>();
            bc.roomCenter = new Vector3(0f, 0f, b.CenterZ);
            bc.roomHalfSize = b.halfW;                           // 둥근 방의 반지름
            bc.meleeSummonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MeleeEnemy.prefab");
            EditorUtility.SetDirty(bc);
        }
        GameObject trig = Move("BossRoomTrigger", new Vector3(0f, 4f, (b.zTop - 3f + b.ZBottom) / 2f));
        if (trig != null) trig.GetComponent<BoxCollider>().size = new Vector3(b.halfW * 2f, 8f, b.length - 3f);
        Move("Room4Spawn", new Vector3(0f, 0f, b.zTop + 4f));
        Move("EscapeTrigger", new Vector3(0f, 2f, (L.ExitDoorZ + L.EndZ) / 2f));
        RockGate("EntranceDoor", L.EntranceDoorZ);
        RockGate("ExitDoor", L.ExitDoorZ);
    }

    // 바위 문: 예전 철문 모양을 지우고 Kenney 바위 문(폭 6m)으로. 열리면 천장 속으로 올라감
    static void RockGate(string name, float z)
    {
        GameObject door = Move(name, new Vector3(0f, 0f, z));
        if (door == null) return;
        for (int i = door.transform.childCount - 1; i >= 0; i--) Object.DestroyImmediate(door.transform.GetChild(i).gameObject);

        float s = ScaleToWidth(gateRock, 6.2f);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(gateRock, door.transform);
        g.name = "RockGateVisual";
        g.transform.localRotation = Quaternion.identity;
        g.transform.localScale = Vector3.one * s;
        SetMaterial(g, caveMat);
        Bounds bb = WorldBounds(g);
        g.transform.position += new Vector3(door.transform.position.x - bb.center.x, door.transform.position.y - bb.min.y, z - bb.center.z);
        float h = WorldBounds(g).size.y;

        var col = door.GetComponent<BoxCollider>();
        if (col != null) { col.center = new Vector3(0f, h / 2f, 0f); col.size = new Vector3(6f, h, 1.4f); }
        var obs = door.GetComponent<NavMeshObstacle>();
        if (obs != null) { obs.center = new Vector3(0f, h / 2f, 0f); obs.size = new Vector3(6f, h, 1.4f); }
        var gate = door.GetComponent<GateDoor>();
        if (gate != null) { gate.openHeight = h + 0.5f; gate.moveSpeed = 4f; EditorUtility.SetDirty(gate); }
    }

    static void PlacePlayerAndTitleCam()
    {
        float z = 7f;
        Move("Player", new Vector3(L.CenterX(z), 0f, z));
        GameObject cam = Root("TitleCam");
        if (cam != null)
        {
            // 동굴 맨 앞 벽 바로 안쪽, 길 가운데에서 오른쪽으로 2m, 높이 2.4 (천장보다 한참 아래)
            // → 첫 넓은 동굴 방(z -8 쯤, 길이 왼쪽으로 휨)을 바라봄
            var orbit = cam.GetComponent<TitleCameraOrbit>();
            float camZ = L.StartZ - 2f, lookZ = -8f;
            orbit.viewPoint = new Vector3(L.CenterX(camZ) + 2f, 2.4f, camZ);
            orbit.lookAt = new Vector3(L.CenterX(lookZ), 1.8f, lookZ);
            cam.transform.position = orbit.viewPoint;
            cam.transform.LookAt(orbit.lookAt);
            EditorUtility.SetDirty(orbit);
        }
    }

    // ───────────────────────── NavMesh ─────────────────────────

    // NavMesh 두 개(일반 = 해골, Boss = 보스) 굽기
    public static void BakeAll(GameObject levelGo)
    {
        BakeSurface(levelGo, 0, "Humanoid");
        int bossAgent = FindAgentType("Boss");
        if (bossAgent != int.MinValue) BakeSurface(levelGo, bossAgent, "Boss");
        else Debug.LogWarning("Navigation에 'Boss' 에이전트가 없어 보스용 NavMesh를 굽지 못했습니다.");
    }

    static int FindAgentType(string name)
    {
        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            int id = NavMesh.GetSettingsByIndex(i).agentTypeID;
            if (NavMesh.GetSettingsNameFromID(id) == name) return id;
        }
        return int.MinValue;
    }

    // 길찾기를 쓰는 모든 몬스터·보스를 가장 가까운 길찾기 바닥 위로 옮김 (장식·바위·벽에 걸려 바닥 밖에 놓인 경우)
    // 많이 옮겨진 것·바닥을 못 찾은 것은 로그에 남김
    static void SnapAgentsToNavMesh()
    {
        int moved = 0, failed = 0;
        foreach (NavMeshAgent a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (a.GetComponentInParent<SimplePool>() != null) continue;     // 풀 안의 것(소환용)은 제외
            var filter = new NavMeshQueryFilter { agentTypeID = a.agentTypeID, areaMask = NavMesh.AllAreas };
            Vector3 p = a.transform.position;
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 6f, filter))
            {
                float d = Vector3.Distance(p, hit.position);
                if (d > 0.05f)
                {
                    a.transform.position = hit.position;
                    moved++;
                    if (d > 0.5f) Debug.Log($"[길찾기] {a.name} {p} → {hit.position} ({d:0.0}m 옮김)");
                }
            }
            else
            {
                failed++;
                Debug.LogWarning($"[길찾기] {a.name} {p}: 6m 안에 길찾기 바닥이 없습니다");
            }
        }
        Debug.Log($"[길찾기] 몬스터 바닥 맞춤: 옮김 {moved}, 못 찾음 {failed}");
    }

    static void BakeSurface(GameObject levelGo, int agentTypeID, string label)
    {
        NavMeshSurface s = levelGo.GetComponents<NavMeshSurface>().FirstOrDefault(x => x.agentTypeID == agentTypeID);
        if (s == null) s = levelGo.AddComponent<NavMeshSurface>();
        s.agentTypeID = agentTypeID;
        s.collectObjects = CollectObjects.Children;
        s.layerMask = 1 << LayerMask.NameToLayer("Environment");
        s.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        s.BuildNavMesh();

        string path = NavDir + "/NavMesh-Level-" + label + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(s.navMeshData, path);
        s.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        EditorUtility.SetDirty(s);
    }

    // ───────────────────────── 도우미 ─────────────────────────

    static Transform Group(string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(level, false);
        return t;
    }

    // 모델 하나 놓기. mat이 있으면 모든 면을 그 머티리얼로
    public static GameObject Place(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
    {
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        g.transform.SetPositionAndRotation(pos, rot);
        g.transform.localScale = scale;
        if (mat != null) SetMaterial(g, mat);
        return g;
    }

    static void SetMaterial(GameObject g, Material mat)
    {
        foreach (var r in g.GetComponentsInChildren<Renderer>())
            r.sharedMaterials = Enumerable.Repeat(mat, r.sharedMaterials.Length).ToArray();
    }

    // 배율 1·회전 0으로 놓았을 때의 크기 (한 번 재서 기억)
    static Bounds Measure(GameObject prefab)
    {
        if (sizeCache.TryGetValue(prefab, out Bounds b)) return b;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        g.transform.localScale = Vector3.one;
        b = WorldBounds(g);
        Object.DestroyImmediate(g);
        sizeCache[prefab] = b;
        return b;
    }

    static float ScaleToWidth(GameObject prefab, float width) => width / Mathf.Max(0.01f, Measure(prefab).size.x);

    public static Bounds WorldBounds(GameObject g)
    {
        Renderer[] rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(g.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (Renderer x in rs) b.Encapsulate(x.bounds);
        return b;
    }

    // 밑면을 바닥(y = 0 + offset)에 맞춤
    static void GroundIt(GameObject g, float offset)
    {
        Bounds b = WorldBounds(g);
        g.transform.position += new Vector3(0f, offset - b.min.y, 0f);
    }

    // 보이지 않는 충돌 상자 (모델 크기의 shrink배, 높이는 그대로)
    public static void AddBoxCollider(GameObject g, float shrink)
    {
        Bounds b = WorldBounds(g);
        var col = GameObject.CreatePrimitive(PrimitiveType.Cube);
        col.name = "Col";
        col.layer = LayerMask.NameToLayer("Environment");
        col.GetComponent<MeshRenderer>().enabled = false;
        col.transform.SetParent(g.transform.parent, false);
        col.transform.position = b.center;
        col.transform.localScale = new Vector3(b.size.x * shrink, b.size.y, b.size.z * shrink);
    }

    static void Box(string name, Vector3 center, Vector3 size, Quaternion rot)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(gCollision, false);
        go.transform.SetPositionAndRotation(center, rot);
        go.transform.localScale = size;
        go.layer = envLayer;
        go.GetComponent<MeshRenderer>().enabled = false;
    }

    static GameObject Root(string name) => EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);

    static void DestroyRoot(string name)
    {
        GameObject g = Root(name);
        if (g != null) Object.DestroyImmediate(g);
    }

    static GameObject Move(string name, Vector3 pos)
    {
        GameObject go = Root(name);
        if (go == null) { Debug.LogWarning("동굴 던전: " + name + "을(를) 찾지 못했습니다."); return null; }
        go.transform.position = pos;
        return go;
    }

    static GameObject Recreate(string name, GameObject prefab, Vector3 pos)
    {
        DestroyRoot(name);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.name = name;
        g.transform.position = pos;
        return g;
    }
}
