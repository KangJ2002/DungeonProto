using UnityEngine;
using L = LevelBuilder;

// 동굴 분위기 (구역마다 다른 색 + 떠다니는 먼지·불티)
// - 플레이어가 어느 구역에 있는지 보고, 주변광(ambient)과 안개 색을 그 구역 색으로 천천히 바꾼다
// - 플레이어 주변에 먼지·불티 파티클을 코드로 만들어 따라다니게 한다 (세계 좌표로 남아서 지나가면 뒤에 떠 있음)
// - 구역 색표(Themes)는 Editor/DungeonCaveGlow.cs가 수정·버섯·횃불 색을 정할 때도 같이 쓴다
public class CaveAmbience : MonoBehaviour
{
    public struct Theme
    {
        public Color ambient;    // 주변광 (어두울수록 횃불·수정 빛이 또렷함)
        public Color fog;        // 안개 색
        public Color torch;      // 횃불 빛 색
        public Color crystal;    // 수정 빛 색
        public Color mushroom;   // 버섯 갓 빛 색
        public Color dust;       // 떠다니는 먼지 색
        public Color ember;      // 떠다니는 불티 색
        public Theme(Color a, Color f, Color t, Color c, Color m, Color d, Color e)
        { ambient = a; fog = f; torch = t; crystal = c; mushroom = m; dust = d; ember = e; }
    }

    // 0 구역 1(서재, 따뜻한 주황) / 1 구역 2(창고, 차가운 파랑) / 2 구역 3(무기고, 보라·초록) / 3 보스 동굴(빨강)
    public static readonly Theme[] Themes =
    {
        new Theme(new Color(0.27f, 0.22f, 0.17f), new Color(0.03f, 0.022f, 0.015f), new Color(1f, 0.54f, 0.23f),
                  new Color(0.25f, 0.95f, 0.85f), new Color(0.35f, 0.75f, 1f), new Color(1f, 0.85f, 0.65f), new Color(1f, 0.55f, 0.2f)),
        new Theme(new Color(0.16f, 0.2f, 0.28f), new Color(0.012f, 0.022f, 0.04f), new Color(1f, 0.66f, 0.42f),
                  new Color(0.3f, 0.55f, 1f), new Color(0.3f, 1f, 0.8f), new Color(0.7f, 0.85f, 1f), new Color(0.5f, 0.8f, 1f)),
        new Theme(new Color(0.2f, 0.15f, 0.25f), new Color(0.022f, 0.012f, 0.032f), new Color(1f, 0.5f, 0.3f),
                  new Color(0.75f, 0.3f, 1f), new Color(0.45f, 1f, 0.3f), new Color(0.85f, 0.75f, 1f), new Color(0.6f, 1f, 0.4f)),
        new Theme(new Color(0.24f, 0.12f, 0.1f), new Color(0.04f, 0.008f, 0.006f), new Color(1f, 0.32f, 0.12f),
                  new Color(1f, 0.22f, 0.15f), new Color(1f, 0.45f, 0.2f), new Color(1f, 0.7f, 0.6f), new Color(1f, 0.35f, 0.1f)),
    };

    // z 깊이가 몇 번째 구역 색인지 (구역 사이 통로는 앞 구역 색 → 들어서면 천천히 바뀜)
    public static int ZoneAt(float z)
    {
        if (z > L.Room2.zTop) return 0;
        if (z > L.Room3.zTop) return 1;
        if (z > L.Boss.zTop) return 2;
        return 3;
    }

    public static Theme ThemeAt(float z) => Themes[ZoneAt(z)];

    [Tooltip("먼지·불티 파티클 머티리얼 (Particles Unlit Additive)")]
    public Material particleMaterial;
    [Tooltip("색이 바뀌는 빠르기 (클수록 빨리)")]
    public float blendSpeed = 1.2f;
    [Tooltip("초당 생기는 먼지·불티 수")]
    public float particleRate = 28f;

    Transform player;
    ParticleSystem motes;

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        Theme t = ThemeAt(player != null ? player.position.z : L.StartZ);
        RenderSettings.ambientLight = t.ambient;       // 처음엔 바로 그 색으로
        RenderSettings.fogColor = t.fog;
        motes = MakeMotes(t);
    }

    void LateUpdate()
    {
        if (player == null) return;
        Theme t = ThemeAt(player.position.z);
        float k = 1f - Mathf.Exp(-blendSpeed * Time.unscaledDeltaTime);
        RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, t.ambient, k);
        RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, t.fog, k);

        if (motes != null)
        {
            motes.transform.position = player.position + Vector3.up * 2.5f;
            var main = motes.main;
            main.startColor = new ParticleSystem.MinMaxGradient(Fade(t.dust, 0.35f), Fade(t.ember, 0.9f));
        }
    }

    static Color Fade(Color c, float a) { c.a = a; return c; }

    // 플레이어 둘레 26 × 7 × 26m 상자 안에서 천천히 떠다니는 작은 빛 알갱이
    ParticleSystem MakeMotes(Theme t)
    {
        var go = new GameObject("CaveMotes");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startColor = new ParticleSystem.MinMaxGradient(Fade(t.dust, 0.35f), Fade(t.ember, 0.9f));
        main.gravityModifier = -0.004f;                       // 아주 조금씩 위로
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 400;

        var em = ps.emission;
        em.rateOverTime = particleRate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(26f, 7f, 26f);

        // 나타났다 사라짐 (투명도 0 → 1 → 0)
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        // 흔들리며 떠다님
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.3f;
        noise.frequency = 0.25f;
        noise.scrollSpeed = 0.2f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        if (particleMaterial != null) r.sharedMaterial = particleMaterial;

        ps.Play();
        return ps;
    }
}
