using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using L = LevelBuilder;

// 동굴 꾸미기·조명 (DungeonCaveSetup이 부름)
// - 빛나는 수정(벽가, 작은 조명 하나씩)과 빛나는 버섯(조명 없이 스스로 빛남)을 구역마다 다른 색으로 놓는다
// - 횃불 빛을 구역 색으로 바꾸고 불티 파티클을 붙인다
// - 동굴 분위기 오브젝트(CaveAmbience: 구역별 주변광·안개 + 떠다니는 먼지·불티)를 만든다
// 색표는 Scripts/World/CaveAmbience.cs의 Themes 한곳에 있다. 모델은 tools/gencavedeco.py가 만든 것
public static class DungeonCaveGlow
{
    const string GenDir = "Assets/Models/Generated/";
    const string MatDir = "Assets/Materials/";
    const string ParticleMatPath = "Assets/Materials/M_Trail.mat";   // Particles Unlit Additive (투사체 꼬리와 같은 것)

    public const float TorchIntensity = 6f;     // 예전 5 → 주변을 어둡게 한 만큼 조금 밝게 (빛 대비)

    static Material[] crystalMats, capMats;
    static Material stemMat;

    public static Material ParticleMaterial => AssetDatabase.LoadAssetAtPath<Material>(ParticleMatPath);

    // ───────────── 수정·버섯 ─────────────

    // spots: 횃불 등 이미 놓인 자리 (겹치지 않게). 놓은 자리도 여기에 더해서 뒤의 장식이 피하게 한다
    public static int Run(Transform root, List<Vector3> spots)
    {
        var crystal = AssetDatabase.LoadAssetAtPath<GameObject>(GenDir + "Crystal.obj");
        var mushroom = AssetDatabase.LoadAssetAtPath<GameObject>(GenDir + "Mushroom.obj");
        if (crystal == null || mushroom == null)
        {
            Debug.LogError("동굴 꾸미기: Models/Generated/Crystal.obj 또는 Mushroom.obj가 없습니다 (tools/gencavedeco.py).");
            return 0;
        }
        MakeMaterials();

        Transform group = new GameObject("Glow").transform;
        group.SetParent(root, false);
        var rnd = new System.Random(41);
        int count = 0;

        // 구역 1·2·3: 칸마다 양쪽 벽가에 큰 수정 1(조명) + 작은 수정 1, 버섯 무리 3
        foreach (var r in new[] { L.Room1, L.Room2, L.Room3 })
            for (int zone = 0; zone < L.ZoneCount(r); zone++)
            {
                bool platformZone = r == L.Room3 && zone % 2 == 1;     // 단상 칸은 벽 쪽이 단상 → 버섯만
                if (!platformZone)
                    foreach (int side in new[] { -1, 1 })
                    {
                        float dz = side * (9f + (float)rnd.NextDouble() * 3f);       // 왼쪽은 칸 뒤쪽, 오른쪽은 앞쪽
                        Vector3 p = L.ZonePoint(r, zone, side * 99f, 0f, dz, 2.0f);
                        if (Crystal(crystal, group, p, 1.1f + (float)rnd.NextDouble() * 0.5f, true, rnd, spots)) count++;

                        float dz2 = -side * (2f + (float)rnd.NextDouble() * 4f);
                        Vector3 q = L.ZonePoint(r, zone, side * 99f, 0f, dz2, 1.6f);
                        if (Crystal(crystal, group, q, 0.5f + (float)rnd.NextDouble() * 0.25f, false, rnd, spots)) count++;
                    }

                for (int k = 0; k < 3; k++)
                {
                    float side = rnd.Next(2) == 0 ? -99f : 99f;
                    float dz = (float)rnd.NextDouble() * 28f - 14f;
                    Vector3 p = L.ZonePoint(r, zone, side, 0f, dz, platformZone ? 6.5f : 1.4f);
                    if (Mushroom(mushroom, group, p, 0.8f + (float)rnd.NextDouble() * 0.7f, rnd, spots)) count++;
                }
            }

        // 보스 동굴: 횃불(30°+60°×i) 사이 4곳에 큰 수정 (문이 있는 0°·180°는 피함) + 버섯 4
        float R = L.Boss.halfW;
        foreach (float deg in new[] { 60f, 120f, 240f, 300f })
        {
            float a = deg * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(a) * (R - 2.2f), 0f, L.Boss.CenterZ + Mathf.Cos(a) * (R - 2.2f));
            if (Crystal(crystal, group, p, 1.5f, true, rnd, spots)) count++;
            float b = (deg + 15f) * Mathf.Deg2Rad;
            Vector3 m = new Vector3(Mathf.Sin(b) * (R - 1.8f), 0f, L.Boss.CenterZ + Mathf.Cos(b) * (R - 1.8f));
            if (Mushroom(mushroom, group, m, 1.2f, rnd, spots)) count++;
        }
        return count;
    }

    static bool Crystal(GameObject prefab, Transform parent, Vector3 p, float scale, bool withLight, System.Random rnd, List<Vector3> spots)
    {
        if (spots.Any(s => (s - p).sqrMagnitude < 2.5f * 2.5f)) return false;
        int zone = CaveAmbience.ZoneAt(p.z);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        g.name = withLight ? "Crystal" : "CrystalSmall";
        // 동굴 가운데 쪽으로 살짝 기울임 (벽에서 자라난 느낌)
        float tilt = (L.CenterX(p.z) - p.x) > 0 ? -8f : 8f;
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, rnd.Next(360), 0f) * Quaternion.Euler(0f, 0f, tilt));
        g.transform.localScale = Vector3.one * scale;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterials = Enumerable.Repeat(crystalMats[zone], r.sharedMaterials.Length).ToArray();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        if (withLight)
        {
            var lgo = new GameObject("CrystalLight");
            lgo.transform.SetParent(g.transform, false);
            lgo.transform.position = p + Vector3.up * (1.0f * scale);
            var lt = lgo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = CaveAmbience.Themes[zone].crystal;
            lt.intensity = 3f;
            lt.range = 8f;
            lt.shadows = LightShadows.None;
            DungeonCaveSetup.AddBoxCollider(g, 0.6f);        // 큰 수정은 막힘 (작은 것·버섯은 그냥 지나감)
        }
        DungeonCaveSetup.AddObstacle(g);
        spots.Add(p);
        return true;
    }

    static bool Mushroom(GameObject prefab, Transform parent, Vector3 p, float scale, System.Random rnd, List<Vector3> spots)
    {
        if (spots.Any(s => (s - p).sqrMagnitude < 1.5f * 1.5f)) return false;
        int zone = CaveAmbience.ZoneAt(p.z);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        g.name = "Mushrooms";
        g.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, rnd.Next(360), 0f));
        g.transform.localScale = Vector3.one * scale;
        foreach (var r in g.GetComponentsInChildren<MeshRenderer>())
        {
            // OBJ의 머티리얼 순서: StemMat(줄기) → CapMat(갓). 이름으로 확인하고, 못 찾으면 순서대로
            Material[] src = r.sharedMaterials;
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                bool cap = src[i] != null ? src[i].name.Contains("Cap") : i == 1;
                dst[i] = cap ? capMats[zone] : stemMat;
            }
            r.sharedMaterials = dst;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        DungeonCaveSetup.AddObstacle(g);
        spots.Add(p);
        return true;
    }

    // 구역마다 수정·버섯 갓 머티리얼 (URP Lit + Emission). 있으면 값만 다시 넣음
    static void MakeMaterials()
    {
        int n = CaveAmbience.Themes.Length;
        crystalMats = new Material[n];
        capMats = new Material[n];
        for (int i = 0; i < n; i++)
        {
            Color c = CaveAmbience.Themes[i].crystal;
            crystalMats[i] = GlowMat($"M_Crystal_{i + 1}", c * 0.55f, c * 1.8f, 0.85f);
            Color m = CaveAmbience.Themes[i].mushroom;
            capMats[i] = GlowMat($"M_MushroomCap_{i + 1}", m * 0.6f, m * 2.2f, 0.3f);
        }
        stemMat = GlowMat("M_MushroomStem", new Color(0.78f, 0.74f, 0.66f), new Color(0.08f, 0.08f, 0.07f), 0.1f);
    }

    static Material GlowMat(string name, Color baseColor, Color emission, float smooth)
    {
        string path = MatDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, path);
        }
        baseColor.a = 1f;
        m.SetColor("_BaseColor", baseColor);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Cull", 0f);                       // 앞뒤 모두 그림 (만든 모델의 면 방향이 혹시 뒤집혀도 보이게)
        m.SetColor("_EmissionColor", emission);
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;   // "빛남 사용 중" 표시 → Unity가 _EMISSION을 지우지 않게
        EditorUtility.SetDirty(m);
        return m;
    }

    // ───────────── 횃불 ─────────────

    // 놓인 횃불 하나를 그 구역 색으로
    public static void TintTorch(GameObject torch)
    {
        Color c = CaveAmbience.ThemeAt(torch.transform.position.z).torch;
        foreach (var lt in torch.GetComponentsInChildren<Light>(true))
        {
            lt.color = c;
            lt.intensity = TorchIntensity;
        }
        foreach (var ps in torch.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(c, Color.white, 0.35f), c);
        }
    }

    // 횃불 프리팹에 불티 파티클 붙이기 (불꽃 자리 = 빛 위치에서 위로 튀어 오름)
    public static void AddEmbers(GameObject torchRoot, Vector3 flamePos)
    {
        var go = new GameObject("Embers");
        go.transform.SetParent(torchRoot.transform, false);
        go.transform.position = flamePos;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);        // 원뿔이 위를 보게
        var ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.loop = true;
        main.duration = 2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.4f), new Color(1f, 0.4f, 0.1f));
        main.gravityModifier = -0.05f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;

        var em = ps.emission;
        em.rateOverTime = 9f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 18f;
        shape.radius = 0.08f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.5f, 0.3f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.5f;
        noise.frequency = 1.2f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = ParticleMaterial;
    }

    // ───────────── 동굴 분위기 오브젝트 + 씬 기본 조명 ─────────────

    public static void SetupAmbience()
    {
        GameObject go = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(x => x.name == "CaveAmbience");
        if (go == null) go = new GameObject("CaveAmbience");
        var amb = go.GetComponent<CaveAmbience>();
        if (amb == null) amb = go.AddComponent<CaveAmbience>();
        amb.particleMaterial = ParticleMaterial;
        EditorUtility.SetDirty(amb);

        // 씬에 저장되는 기본값 = 구역 1 색 (게임 중에는 CaveAmbience가 구역마다 바꿈)
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = CaveAmbience.Themes[0].ambient;
        RenderSettings.fogColor = CaveAmbience.Themes[0].fog;
    }
}
