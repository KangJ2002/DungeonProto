using UnityEngine;

// 불바다: 범위 폭발 자리에 3초 동안 남는 불 (PlayerAttack이 Spawn으로 만듦)
// 0.5초마다 안의 몬스터에게 작은 피해 + 군데군데 불꽃이 튀고 주황 테두리·빛이 일렁이다 사라짐
public class FireField : MonoBehaviour
{
    float radius, height;
    float t, tickTimer, flameTimer;
    Light glow;
    LineRenderer ring;

    public static void Spawn(Vector3 center, float radius, float height)
    {
        var go = new GameObject("FireField");
        go.transform.position = center;
        var f = go.AddComponent<FireField>();
        f.radius = radius;
        f.height = height;

        f.ring = UpgradeEffects.MakeRing(go.transform, radius, new Color(1f, 0.42f, 0.15f));

        var lightGo = new GameObject("FieldGlow");
        lightGo.transform.SetParent(go.transform, false);
        lightGo.transform.localPosition = Vector3.up * 1f;
        f.glow = lightGo.AddComponent<Light>();
        f.glow.type = LightType.Point;
        f.glow.color = new Color(1f, 0.45f, 0.1f);
        f.glow.range = radius * 2.5f;
        f.glow.shadows = LightShadows.None;
    }

    void Update()
    {
        t += Time.deltaTime;
        float fade = 1f - Mathf.Clamp01((t - (Upgrades.FieldTime - 0.5f)) / 0.5f);   // 마지막 0.5초 동안 흐려짐
        glow.intensity = (2f + Mathf.PerlinNoise(t * 6f, 0f) * 2f) * fade;
        Color c = ring.startColor; c.a = fade; ring.startColor = ring.endColor = c;

        // 피해 (0.5초마다)
        tickTimer += Time.deltaTime;
        if (tickTimer >= Upgrades.FieldTick)
        {
            tickTimer -= Upgrades.FieldTick;
            UpgradeEffects.DamageAround(transform.position, radius, height, Upgrades.FieldDamage, null, true);
        }

        // 불꽃 (0.25초마다 원 안 아무 곳)
        flameTimer += Time.deltaTime;
        if (flameTimer >= 0.25f)
        {
            flameTimer -= 0.25f;
            Vector2 r = Random.insideUnitCircle * radius * 0.85f;
            PoolManager.Instance.fireballHit.Get(transform.position + new Vector3(r.x, 0.3f, r.y), Quaternion.identity);
        }

        if (t >= Upgrades.FieldTime) Destroy(gameObject);
    }
}
