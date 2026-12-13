using UnityEngine;

// 자폭 해골 (빠른 해골을 물려받음)
// - 빠른 해골보다 더 빨리 달려옴, 체력은 절반
// - 2.5m 안에 오면 멈춰서 0.9초 동안 빨갛게 깜빡이며 바닥에 폭발 범위(빨간 원) → 펑!
// - 잡아도 터짐: 쓰러진 자리에 빨간 원이 생기고 1초 깜빡인 뒤 펑 → 피할 시간이 있음. 주변 몬스터도 피해
// - 몸은 붉은빛 + 붉은 조명
public class BomberEnemy : MeleeEnemy
{
    [Header("자폭")]
    public float speedMult = 1.35f;      // 빠르기 = 빠른 해골 × 1.35
    public float healthRatio = 0.5f;     // 체력 = 빠른 해골 × 0.5
    public float fuseRange = 2.5f;       // 이 거리 안에 오면 불붙음
    public float fuseTime = 0.9f;        // 불붙고 터질 때까지
    public float blastRadius = 3.5f;     // 폭발 반지름
    public int playerDamage = 30;        // 나에게 주는 피해
    public int enemyDamage = 40;         // 주변 몬스터에게 주는 피해
    public float deathFuseTime = 1f;     // 잡혔을 때 터질 때까지

    bool fusing, exploded;
    bool selfDestruct;                   // 스스로 터지는 중 (불붙은 시간이 다 됨) → 바로 폭발
    bool deathFusing;                    // 잡혀서 터지기를 기다리는 중
    float fuseTimer;
    Light glow;
    LineRenderer ring;
    PlayerHealth playerHealth;

    protected override Color Tint => new Color(1f, 0.5f, 0.4f);

    protected override void Awake()
    {
        base.Awake();
        SetupHealth(Mathf.RoundToInt(data.maxHealth * healthRatio));
        agent.speed = data.moveSpeed * speedMult;
        glow = AddGlow(new Color(1f, 0.3f, 0.15f), 1.5f, 4f, 1.2f);
        playerHealth = player.GetComponent<PlayerHealth>();
    }

    // 달려가다가 가까워지면 불붙음 (칼로 베지 않음)
    protected override void UpdateChase()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);
        if (DistanceToPlayer() <= fuseRange) StartFuse();
    }

    void StartFuse()
    {
        state = EnemyState.Attack;
        fusing = true;
        fuseTimer = 0f;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        animator.SetTrigger("Attack");                     // 칼을 드는 동작 (베는 판정은 없음, OnStrikeEvent 참고)
        AudioManager.Play(SoundId.SpikeWarn, transform.position, 0.8f);
        if (ring == null) ring = UpgradeEffects.MakeRing(transform, blastRadius, new Color(1f, 0.15f, 0.1f));
    }

    protected override void UpdateAttack()
    {
        if (!fusing) { state = EnemyState.Chase; return; }
        fuseTimer += Time.deltaTime;

        // 점점 빨리 깜빡임
        float blink = Mathf.Sin(fuseTimer * Mathf.Lerp(12f, 40f, fuseTimer / fuseTime));
        glow.intensity = blink > 0f ? 6f : 1f;

        if (fuseTimer >= fuseTime)
        {
            selfDestruct = true;
            TakeDamage(new DamageInfo { amount = 99999, point = transform.position + Vector3.up, direction = Vector3.up });   // 스스로 쓰러짐 → OnDeath에서 바로 터짐
        }
    }

    // 빠른 해골의 공격 애니 이벤트(칼 내려치기)는 무시
    public override void OnStrikeEvent() { }

    protected override void OnDeath(DamageInfo info)
    {
        fusing = false;
        if (selfDestruct) Explode();
        else
        {
            // 잡힘: 그 자리에 빨간 원 + 1초 깜빡임 → UpdateDead에서 터짐
            deathFusing = true;
            fuseTimer = 0f;
            if (ring == null) ring = UpgradeEffects.MakeRing(transform, blastRadius, new Color(1f, 0.15f, 0.1f));
            AudioManager.Play(SoundId.SpikeWarn, transform.position, 0.8f);
        }
        base.OnDeath(info);
    }

    protected override void UpdateDead()
    {
        if (deathFusing)
        {
            fuseTimer += Time.deltaTime;
            float blink = Mathf.Sin(fuseTimer * Mathf.Lerp(12f, 40f, fuseTimer / deathFuseTime));
            glow.intensity = blink > 0f ? 6f : 1f;
            if (fuseTimer >= deathFuseTime)
            {
                deathFusing = false;
                Explode();
            }
        }
        base.UpdateDead();
    }

    void Explode()
    {
        if (exploded) return;
        exploded = true;
        fusing = false;
        if (ring != null) Destroy(ring.gameObject);
        glow.enabled = false;

        Vector3 center = transform.position;
        PoolManager.Instance.floorBlastBoom.Get(center, Quaternion.identity);
        AudioManager.Play(SoundId.BossBlastBoom, center, 0.8f);

        // 주변 몬스터 (다른 자폭 해골이 맞아 쓰러지면 또 터짐 → 연쇄 폭발)
        UpgradeEffects.DamageAround(center, blastRadius, 2f, enemyDamage, this, false);

        // 나
        Vector3 to = player.position - center;
        float height = Mathf.Abs(to.y);
        to.y = 0f;
        if (!playerHealth.IsDead && to.magnitude <= blastRadius && height < 2.5f)
        {
            playerHealth.TakeDamage(new DamageInfo
            {
                amount = playerDamage,
                point = player.position + Vector3.up,
                direction = to.sqrMagnitude > 0.001f ? to.normalized : transform.forward
            });
        }
    }
}
