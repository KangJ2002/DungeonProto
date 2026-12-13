using System.Collections.Generic;
using UnityEngine;

// 날아가는 마법구 (풀에서 꺼내 쓰고, 다 쓰면 풀로 돌려줌)
// 파이어볼, 적 마법구·보스 탄막이 이 스크립트를 같이 씀.
// 플레이어 파이어볼은 SetUpgrades로 강화(관통·화상·터짐·연쇄 번개·유도)를 켤 수 있다
public class Projectile : MonoBehaviour
{
    [Header("맞는 판정")]
    public float hitRadius = 0.3f;
    public LayerMask hitMask;
    public SoundId hitSound = SoundId.None;   // 맞았을 때 소리 (파이어볼 / 적 마법구)
    public bool isPlayerFireball = true;

    Vector3 direction;
    float speed;
    int damage;
    float range;
    float traveled;
    bool firstFrame;              // 막 발사된 첫 프레임인지 (겹침 검사용)
    SimplePool hitEffectPool;     // 맞았을 때 꺼낼 효과 풀 (쏘는 쪽이 알려 줌)

    // 강화 (Launch 때마다 모두 꺼짐 → 플레이어 파이어볼만 SetUpgrades로 켬)
    int pierceLeft;               // 앞으로 더 뚫을 수 있는 몬스터 수
    bool burn, explode, chain, homing;
    Collider homingTarget;        // 유도: 따라가는 몬스터
    float homingScan;             // 유도: 다음에 몬스터를 다시 찾을 때까지 남은 시간
    readonly HashSet<IDamageable> pierced = new HashSet<IDamageable>();   // 이미 뚫고 지나간 몬스터

    PooledObject pooled;          // 돌아갈 풀 꼬리표
    TrailRenderer trail;          // 꼬리 (없어도 됨)

    void Awake()
    {
        pooled = GetComponent<PooledObject>();
        trail = GetComponent<TrailRenderer>();
    }

    // 풀에서 다시 꺼내질 때마다 불림 (Start는 처음 한 번만 불려서 여기서 초기화)
    void OnEnable()
    {
        traveled = 0f;
        if (trail != null) trail.Clear();   // 안 지우면 이전 자리에서 꼬리가 길게 그어짐
    }

    // 쏘는 쪽이 꺼내자마자 불러 줌
    public void Launch(Vector3 dir, float speed, int damage, float range, SimplePool hitEffectPool)
    {
        direction = dir;
        this.speed = speed;
        this.damage = damage;
        this.range = range;
        this.hitEffectPool = hitEffectPool;
        traveled = 0f;
        firstFrame = true;
        pierceLeft = 0;
        burn = explode = chain = homing = false;
        homingTarget = null;
        pierced.Clear();
    }

    // 플레이어가 가진 강화를 켬 (PlayerAttack이 Launch 바로 뒤에 부름)
    public void SetUpgrades(int pierce, bool burn, bool explode, bool chain, bool homing)
    {
        pierceLeft = pierce;
        this.burn = burn;
        this.explode = explode;
        this.chain = chain;
        this.homing = homing;
        homingScan = 0f;
    }

    // 유도: 0.1초마다 앞쪽 HomingAngle 안에서 가장 정면에 가까운 몬스터를 찾고, 그쪽으로 조금씩 꺾음
    void Steer()
    {
        homingScan -= Time.deltaTime;
        if (homingScan <= 0f)
        {
            homingScan = 0.1f;
            homingTarget = FindHomingTarget();
        }
        if (homingTarget == null || !homingTarget.enabled) return;

        Vector3 to = homingTarget.bounds.center - transform.position;
        if (to.sqrMagnitude < 0.01f) return;
        direction = Vector3.RotateTowards(direction, to.normalized, Upgrades.HomingTurn * Mathf.Deg2Rad * Time.deltaTime, 0f);
        transform.rotation = Quaternion.LookRotation(direction);
    }

    Collider FindHomingTarget()
    {
        Collider best = null;
        float bestAngle = Upgrades.HomingAngle;
        foreach (Collider c in Physics.OverlapSphere(transform.position, Upgrades.HomingRange, UpgradeEffects.EnemyMask, QueryTriggerInteraction.Ignore))
        {
            IDamageable t = c.GetComponentInParent<IDamageable>();
            if (t == null || pierced.Contains(t)) continue;
            if (t is EnemyBase e && !e.IsAlive) continue;
            float angle = Vector3.Angle(direction, c.bounds.center - transform.position);
            if (angle < bestAngle) { bestAngle = angle; best = c; }
        }
        return best;
    }

    void Update()
    {
        if (homing) Steer();
        float step = speed * Time.deltaTime;

        // 처음 한 번: 나오자마자 이미 무언가의 몸 안이면(딱 붙어서 쐈을 때) 바로 맞음
        // (SphereCast는 시작할 때 겹쳐 있던 콜라이더는 못 찾기 때문)
        if (firstFrame)
        {
            firstFrame = false;
            Collider[] inside = Physics.OverlapSphere(transform.position, hitRadius, hitMask, QueryTriggerInteraction.Ignore);
            if (inside.Length > 0)
            {
                HitTarget(inside[0], inside[0].ClosestPoint(transform.position));
                return;
            }
        }

        // 이번 프레임에 지나갈 길에 닿는 것들 (가까운 순). 관통 중이면 이미 뚫은 몬스터는 건너뜀
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, hitRadius, direction, step, hitMask, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (pierced.Count > 0 && pierced.Contains(hit.collider.GetComponentInParent<IDamageable>())) continue;
            Vector3 point = hit.distance == 0f ? transform.position : hit.point;   // 처음부터 겹친 것은 맞은 곳이 (0,0,0)으로 나옴
            if (!HitTarget(hit.collider, point)) return;   // 멈췄으면(풀로 돌아감) 끝
        }

        transform.position += direction * step;
        traveled += step;
        if (traveled >= range) ReturnToPool();
    }

    // 맞았을 때: 피해 주기 + 맞은 효과 + 강화 효과 + 풀로 돌아가기
    // 돌려주는 값: true = 뚫고 계속 날아감(관통), false = 멈춤
    bool HitTarget(Collider col, Vector3 point)
    {
        IDamageable target = col.GetComponentInParent<IDamageable>();
        if (target != null)
        {
            target.TakeDamage(new DamageInfo
            {
                amount = damage,
                point = point,
                direction = direction,
                isFireball = isPlayerFireball
            });
        }

        // 맞는 소리 (피해를 준 뒤에: 방패에 막혔으면 방패 소리가 잘 들리게 작게)
        bool blocked = ShieldEnemy.BlockedFrame == Time.frameCount;
        bool onBossShield = target is BossShield;        // 보스 보호막에 맞음 → 강화 효과(화상·번개·터짐) 없음
        AudioManager.Play(hitSound, point, blocked ? 0.3f : 1f);

        if (hitEffectPool != null)
            hitEffectPool.Get(point, Quaternion.identity);

        // 강화 효과 (방패에 막혔으면 화상·번개는 없음, 폭발은 주변에 그대로)
        if (target != null && !blocked && !onBossShield)
        {
            if (burn) UpgradeEffects.Burn(target);
            if (chain) UpgradeEffects.Chain(point, target, Mathf.RoundToInt(damage * Upgrades.ChainDamage));
        }
        if (explode && !onBossShield) UpgradeEffects.Explode(point, Mathf.CeilToInt(damage * Upgrades.ExplodeDamage), target);

        // 관통: 몬스터를 맞혔고 막히지 않았으면 뚫고 계속 (벽은 못 뚫음)
        if (target != null && !blocked && !onBossShield && pierceLeft > 0)
        {
            pierceLeft--;
            pierced.Add(target);
            return true;
        }

        ReturnToPool();
        return false;
    }

    void ReturnToPool()
    {
        if (pooled == null) pooled = GetComponent<PooledObject>();
        if (pooled != null) pooled.Release();
        else Destroy(gameObject);
    }
}