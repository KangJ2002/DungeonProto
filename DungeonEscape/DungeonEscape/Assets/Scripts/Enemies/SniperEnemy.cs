using UnityEngine;

// 저격 해골 (원거리 해골을 물려받음)
// - 멀리(13~22m) 떨어져서, 4초마다 빨간 예고선을 1.2초 보여 준 뒤 빠르고 아픈 마법구 한 발
// - 예고선은 처음엔 나를 따라오다가 마지막 0.3초는 방향이 멈춤 → 그때 옆으로 피하면 됨
// - 조준하는 동안은 게걸음을 멈춤
// - 몸은 푸른빛 (원거리 해골과 구별)
public class SniperEnemy : GroundEnemy
{
    [Header("저격")]
    public float aimTime = 1.2f;        // 예고선을 보여 주는 시간
    public float lockTime = 0.3f;       // 마지막 이만큼은 방향 고정 (피할 틈)
    public float shotSpeed = 32f;       // 마법구 빠르기 (보통 10)
    public int shotDamage = 25;         // 마법구 피해 (보통 13)
    public float shotInterval = 4f;     // 쏘는 간격

    bool aiming;
    float aimTimer;
    Vector3 aimDir;
    LineRenderer line;

    protected override Color Tint => new Color(0.6f, 0.75f, 1f);
    protected override float DetectRange => 26f;
    protected override float KeepMin => 13f;
    protected override float KeepMax => 22f;
    protected override float AttackInterval => shotInterval;
    protected override bool HoldStill => aiming;
    protected override bool Busy => aiming || base.Busy;   // 조준 중에는 거리가 바뀌어도 끝까지 쏨

    protected override void Awake()
    {
        base.Awake();
        AddGlow(new Color(0.5f, 0.7f, 1f), 1.5f, 4f, 1.6f);
    }

    // 공격 동작 대신 조준 시작
    protected override void StartCast()
    {
        aiming = true;
        aimTimer = 0f;
        if (line == null) line = MakeLine();
        line.enabled = true;
        AudioManager.Play(SoundId.SniperAim, firePoint.position);
    }

    protected override void Update()
    {
        base.Update();
        if (aiming) UpdateAim();
    }

    void UpdateAim()
    {
        if (state != EnemyState.Attack) { StopAim(); return; }   // (죽음 등으로 공격 상태가 끝나면 취소)

        aimTimer += Time.deltaTime;
        Vector3 from = firePoint.position;
        if (aimTimer < aimTime - lockTime)
            aimDir = (player.position + Vector3.up * 0.9f - from).normalized;   // 아직 따라옴

        // 선은 벽에 닿는 곳까지
        float length = orbData.range;
        if (Physics.Raycast(from, aimDir, out RaycastHit hit, length, environmentMask, QueryTriggerInteraction.Ignore))
            length = hit.distance;
        line.SetPosition(0, from);
        line.SetPosition(1, from + aimDir * length);

        // 점점 굵고 진해짐. 방향이 멈추면 더 밝은 빨강
        float k = aimTimer / aimTime;
        bool locked = aimTimer >= aimTime - lockTime;
        line.widthMultiplier = Mathf.Lerp(0.04f, 0.14f, k);
        Color c = locked ? new Color(1f, 0.25f, 0.2f, 1f) : new Color(1f, 0.2f, 0.2f, Mathf.Lerp(0.3f, 0.8f, k));
        line.startColor = line.endColor = c;

        if (aimTimer >= aimTime)
        {
            StopAim();
            animator.SetTrigger("Attack");
            FireAlong(aimDir);
        }
    }

    void FireAlong(Vector3 dir)
    {
        AudioManager.Play(SoundId.SniperShot, firePoint.position);
        GameObject orb = PoolManager.Instance.enemyOrb.Get(firePoint.position, Quaternion.LookRotation(dir));
        orb.GetComponent<Projectile>().Launch(dir, shotSpeed, shotDamage, orbData.range, PoolManager.Instance.enemyOrbHit);
    }

    void StopAim()
    {
        aiming = false;
        if (line != null) line.enabled = false;
    }

    LineRenderer MakeLine()
    {
        var go = new GameObject("AimLine");
        go.transform.SetParent(transform, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = LineMaterial();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return lr;
    }

    protected override void OnDeath(DamageInfo info)
    {
        StopAim();
        base.OnDeath(info);
    }
}
