using UnityEngine;

// 화상: 불붙은 몬스터(또는 보스)에 코드로 붙는 컴포넌트 (UpgradeEffects.Burn)
// 3초 동안 0.5초마다 작은 피해 + 몸에서 작은 불꽃이 튀고 주황 빛이 일렁임. 다시 맞으면 시간만 처음부터
public class Burning : MonoBehaviour
{
    IDamageable target;
    Collider body;          // 몸 가운데 위치를 알기 위해
    Light glow;             // 일렁이는 주황 빛
    float timeLeft, tickTimer;

    public void Restart(IDamageable t)
    {
        target = t;
        timeLeft = Upgrades.BurnTime;
        if (body == null) body = GetComponentInChildren<Collider>();
        if (glow == null)
        {
            var go = new GameObject("BurnGlow");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 1.2f;
            glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.45f, 0.1f);
            glow.range = 4f;
            glow.shadows = LightShadows.None;
        }
        glow.enabled = true;
        enabled = true;
    }

    void Update()
    {
        if (target is EnemyBase e && !e.IsAlive) { Stop(); return; }   // 죽으면 꺼짐

        timeLeft -= Time.deltaTime;
        tickTimer += Time.deltaTime;
        glow.intensity = 1.5f + Mathf.PerlinNoise(Time.time * 8f, 0f) * 1.5f;   // 불빛 일렁임

        if (tickTimer >= Upgrades.BurnTick)
        {
            tickTimer -= Upgrades.BurnTick;
            Vector3 p = body != null ? body.bounds.center : transform.position + Vector3.up;
            target.TakeDamage(new DamageInfo { amount = Upgrades.BurnDamage, point = p, direction = Vector3.up, quiet = true });
            PoolManager.Instance.fireballHit.Get(p, Quaternion.identity);   // 작은 불꽃
        }

        if (timeLeft <= 0f) Stop();
    }

    void Stop()
    {
        if (glow != null) glow.enabled = false;
        tickTimer = 0f;
        enabled = false;
    }
}
