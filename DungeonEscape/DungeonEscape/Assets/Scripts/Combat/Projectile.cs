using UnityEngine;

// 날아가는 마법구 (7단계: 풀 사용 버전)
// 파이어볼, 나중에 적 마법구·보스 탄막도 이 스크립트를 같이 씀.
public class Projectile : MonoBehaviour
{
    [Header("맞는 판정")]
    public float hitRadius = 0.3f;
    public LayerMask hitMask;
    public bool isPlayerFireball = true;

    Vector3 direction;
    float speed;
    int damage;
    float range;
    float traveled;
    SimplePool hitEffectPool;     // ★ 맞았을 때 꺼낼 효과 풀 (쏘는 쪽이 알려 줌)

    PooledObject pooled;          // ★ 돌아갈 풀 꼬리표
    TrailRenderer trail;          // ★ 꼬리 (없어도 됨)

    void Awake()                                           // ★
    {
        pooled = GetComponent<PooledObject>();
        trail = GetComponent<TrailRenderer>();
    }

    // ★ 풀에서 다시 꺼내질 때마다 불림 (Start는 처음 한 번만 불려서 여기서 초기화)
    void OnEnable()
    {
        traveled = 0f;
        if (trail != null) trail.Clear();   // 안 지우면 이전 자리에서 꼬리가 길게 그어짐
    }

    // 쏘는 쪽이 꺼내자마자 불러 줌                       ★ 마지막에 효과 풀 추가
    public void Launch(Vector3 dir, float speed, int damage, float range, SimplePool hitEffectPool)
    {
        direction = dir;
        this.speed = speed;
        this.damage = damage;
        this.range = range;
        this.hitEffectPool = hitEffectPool;
        traveled = 0f;
    }

    void Update()
    {
        float step = speed * Time.deltaTime;

        if (Physics.SphereCast(transform.position, hitRadius, direction, out RaycastHit hit,
                               step, hitMask, QueryTriggerInteraction.Ignore))
        {
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                target.TakeDamage(new DamageInfo
                {
                    amount = damage,
                    point = hit.point,
                    direction = direction,
                    isFireball = isPlayerFireball
                });
            }

            if (hitEffectPool != null)                                     // ★
                hitEffectPool.Get(hit.point, Quaternion.identity);
            ReturnToPool();                                                // ★
            return;
        }

        transform.position += direction * step;
        traveled += step;
        if (traveled >= range) ReturnToPool();                             // ★
    }

    void ReturnToPool()                                                    // ★
    {
        if (pooled == null) pooled = GetComponent<PooledObject>();
        if (pooled != null) pooled.Release();
        else Destroy(gameObject);
    }
}