using System.Collections.Generic;
using UnityEngine;

// 강화 효과를 실제로 일으키는 곳 (Projectile·PlayerAttack이 부름)
// - 터지는 파이어볼: Explode   - 화상: Burn (Burning 컴포넌트)
// - 연쇄 번개: Chain           - 불바다: FireField (별도 컴포넌트)
public static class UpgradeEffects
{
    // 번개·불바다 테두리 선에 쓸 재질 (PlayerAttack이 범위 폭발 원의 재질을 넣어 줌)
    public static Material LineMaterial;

    public static int EnemyMask => LayerMask.GetMask("Enemy");

    // 범위 안 몬스터들에게 피해. height > 0이면 위로 그만큼 기둥 모양 (나는 도깨비불도 맞게)
    // exclude = 빼 줄 대상 (이미 파이어볼에 맞은 몬스터), quiet = 화상·불바다처럼 작은 피해 (밀림·소리·멈칫 없음)
    public static void DamageAround(Vector3 center, float radius, float height, int amount, IDamageable exclude, bool quiet)
    {
        var done = new HashSet<IDamageable>();
        if (exclude != null) done.Add(exclude);

        Collider[] hits = Physics.OverlapCapsule(center, center + Vector3.up * height, radius, EnemyMask, QueryTriggerInteraction.Ignore);
        foreach (Collider c in hits)
        {
            IDamageable t = c.GetComponentInParent<IDamageable>();
            if (t == null || !IsAlive(t) || !done.Add(t)) continue;

            Vector3 dir = c.bounds.center - center;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            t.TakeDamage(new DamageInfo { amount = amount, point = c.bounds.center, direction = dir, quiet = quiet });
        }
    }

    // 번개·터짐·불바다가 맞힐 수 있는 대상인지: 죽은 몬스터, 보호막, 보호막을 켠 보스는 뺌
    static bool IsAlive(IDamageable t)
    {
        if (t is EnemyBase e) return e.IsAlive;
        if (t is BossShield) return false;
        if (t is BossController b) return !b.ShieldActive;
        return true;
    }

    // ── 터지는 파이어볼: 맞은 곳에 작은 폭발 ──
    public static void Explode(Vector3 point, int amount, IDamageable exclude)
    {
        DamageAround(point, Upgrades.ExplodeRadius, 0f, amount, exclude, true);
        GameObject fx = PoolManager.Instance.aoeBlast.Get(point, Quaternion.identity);
        fx.transform.localScale = Vector3.one * (Upgrades.ExplodeRadius / 3f);   // 범위 폭발(반지름 3)보다 작게
        AudioManager.Play(SoundId.AoeBlast, point, 0.5f);
    }

    // ── 화상: 맞은 몬스터(또는 보스)에 불 붙이기. 이미 타고 있으면 시간만 처음부터 ──
    public static void Burn(IDamageable target)
    {
        if (!(target is EnemyBase) && !(target is BossController)) return;   // 보호막 같은 것은 안 탐
        var mb = (MonoBehaviour)target;
        Burning b = mb.GetComponent<Burning>();
        if (b == null) b = mb.gameObject.AddComponent<Burning>();
        b.Restart(target);
    }

    // ── 연쇄 번개: 맞은 곳에서 가까운 다른 몬스터들에게 번개 ──
    public static void Chain(Vector3 from, IDamageable primary, int amount)
    {
        // 후보: 범위 안의 살아 있는 다른 몬스터 (가까운 순)
        var found = new List<(IDamageable t, Vector3 pos, float dist)>();
        var seen = new HashSet<IDamageable> { primary };
        foreach (Collider c in Physics.OverlapSphere(from, Upgrades.ChainRange, EnemyMask, QueryTriggerInteraction.Ignore))
        {
            IDamageable t = c.GetComponentInParent<IDamageable>();
            if (t == null || !IsAlive(t) || !seen.Add(t)) continue;
            Vector3 p = c.bounds.center;
            found.Add((t, p, Vector3.Distance(from, p)));
        }
        found.Sort((a, b) => a.dist.CompareTo(b.dist));

        // 지직 소리: 여러 발이 한꺼번에 튀어도 0.08초에 한 번만
        if (found.Count > 0 && Time.time - lastZapAt >= 0.08f)
        {
            lastZapAt = Time.time;
            AudioManager.Play(SoundId.ChainZap, from);
        }

        for (int i = 0; i < found.Count && i < Upgrades.ChainTargets; i++)
        {
            DrawBolt(from, found[i].pos);
            Vector3 dir = (found[i].pos - from).normalized;
            found[i].t.TakeDamage(new DamageInfo { amount = amount, point = found[i].pos, direction = dir, quiet = true });
        }
    }

    // 지그재그 번개 선 (0.15초 뒤 사라짐). 한 프레임에 6줄까지만 그림 (피해는 그대로)
    const int MaxBoltsPerFrame = 6;
    static float lastZapAt = -1f;
    static int boltFrame = -1, boltsThisFrame;

    static void DrawBolt(Vector3 a, Vector3 b)
    {
        if (boltFrame != Time.frameCount) { boltFrame = Time.frameCount; boltsThisFrame = 0; }
        if (++boltsThisFrame > MaxBoltsPerFrame) return;
        var go = new GameObject("ChainBolt");
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = LineMaterial;
        const int points = 8;
        lr.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)(points - 1));
            if (i > 0 && i < points - 1) p += Random.insideUnitSphere * 0.35f;   // 가운데 점만 흔들어 지그재그
            lr.SetPosition(i, p);
        }
        lr.widthMultiplier = 0.12f;
        lr.startColor = Color.white;
        lr.endColor = new Color(1f, 0.95f, 0.55f);
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Object.Destroy(go, 0.15f);
    }

    // 동그란 테두리 선 (불바다에서 씀)
    public static LineRenderer MakeRing(Transform parent, float radius, Color color)
    {
        var go = new GameObject("Ring");
        go.transform.SetParent(parent, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = LineMaterial;
        lr.useWorldSpace = false;
        lr.loop = true;
        const int seg = 48;
        lr.positionCount = seg;
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0.05f, Mathf.Sin(a) * radius));
        }
        lr.widthMultiplier = 0.15f;
        lr.startColor = lr.endColor = color;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return lr;
    }
}
