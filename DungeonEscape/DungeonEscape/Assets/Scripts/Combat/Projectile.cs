using UnityEngine;

// 날아가는 마법구 (풀에서 꺼내 쓰고, 다 쓰면 풀로 돌려줌)
// 파이어볼, 나중에 적 마법구·보스 탄막도 이 스크립트를 같이 씀.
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
    }

    void Update()
    {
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

        if (Physics.SphereCast(transform.position, hitRadius, direction, out RaycastHit hit,
                               step, hitMask, QueryTriggerInteraction.Ignore))
        {
            HitTarget(hit.collider, hit.point);
            return;
        }

        transform.position += direction * step;
        traveled += step;
        if (traveled >= range) ReturnToPool();
    }

    // 맞았을 때: 피해 주기 + 맞은 효과 + 풀로 돌아가기
    void HitTarget(Collider col, Vector3 point)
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
        AudioManager.Play(hitSound, point, blocked ? 0.3f : 1f);

        if (hitEffectPool != null)
            hitEffectPool.Get(point, Quaternion.identity);
        ReturnToPool();
    }

    void ReturnToPool()
    {
        if (pooled == null) pooled = GetComponent<PooledObject>();
        if (pooled != null) pooled.Release();
        else Destroy(gameObject);
    }
}