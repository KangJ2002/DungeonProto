using UnityEngine;

// 강령술사 해골 (원거리 해골을 물려받음)
// - 다른 해골보다 뒤에 머묾 (원거리 해골보다 3~4m 더 멀리)
// - 5초마다 주변 12m 안의 다친 몬스터들의 체력을 최대 체력의 25%씩 채워 줌 (보라 → 초록 빛줄기)
// - 마법구도 원거리 해골처럼 쏨
// - 몸은 보랏빛 + 보라 조명 → 먼저 노려야 할 목표
public class NecromancerEnemy : GroundEnemy
{
    [Header("회복")]
    public float healInterval = 5f;           // 회복 간격
    public float healRadius = 12f;            // 회복 범위
    [Range(0f, 1f)] public float healRatio = 0.25f;   // 최대 체력의 몇 %를 채우나
    public float healthRatio = 1.2f;          // 체력 = 원거리 해골 × 1.2

    float healTimer;

    protected override Color Tint => new Color(0.75f, 0.5f, 1f);
    protected override float KeepMin => data.keepMin + 3f;
    protected override float KeepMax => data.keepMax + 4f;

    protected override void Awake()
    {
        base.Awake();
        SetupHealth(Mathf.RoundToInt(data.maxHealth * healthRatio));
        AddGlow(new Color(0.7f, 0.35f, 1f), 2f, 5f, 1.6f);
        healTimer = Random.Range(0f, healInterval * 0.5f);
    }

    protected override void Update()
    {
        base.Update();
        if (state != EnemyState.Chase && state != EnemyState.Attack) return;

        healTimer += Time.deltaTime;
        if (healTimer < healInterval) return;
        // 다친 몬스터가 없으면 0.5초 뒤 다시 살펴봄
        healTimer = HealAround() ? 0f : healInterval - 0.5f;
    }

    // 주변 다친 몬스터 회복. 한 마리라도 고쳤으면 true
    bool HealAround()
    {
        var done = new System.Collections.Generic.HashSet<EnemyBase>();
        Vector3 from = firePoint.position;
        foreach (Collider c in Physics.OverlapSphere(transform.position, healRadius, UpgradeEffects.EnemyMask, QueryTriggerInteraction.Ignore))
        {
            EnemyBase e = c.GetComponentInParent<EnemyBase>();
            if (e == null || e == this || !e.IsAlive || e.Health >= e.MaxHealth || !done.Add(e)) continue;
            e.Heal(Mathf.CeilToInt(e.MaxHealth * healRatio));
            DrawBeam(from, c.bounds.center);
        }
        if (done.Count == 0) return false;

        animator.SetTrigger("Attack");                          // 지팡이를 내미는 동작 (마법구는 안 나감)
        AudioManager.Play(SoundId.BossSummon, transform.position + Vector3.up, 0.5f);
        return true;
    }

    // 보라 → 초록 빛줄기 (0.5초 뒤 사라짐)
    void DrawBeam(Vector3 a, Vector3 b)
    {
        var go = new GameObject("HealBeam");
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = LineMaterial();
        lr.positionCount = 2;
        lr.SetPosition(0, a);
        lr.SetPosition(1, b);
        lr.widthMultiplier = 0.15f;
        lr.startColor = new Color(0.75f, 0.4f, 1f);
        lr.endColor = new Color(0.4f, 1f, 0.5f);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Destroy(go, 0.5f);
    }
}
