using UnityEngine;
using UnityEngine.AI;

// 지상 몬스터 (해골 마법사)
// Idle  : 15m 안에 오면 → Chase
// Chase : 멀면 다가가고 가까우면 물러남 (NavMesh) → 7~12m면 Attack
// Attack: 플레이어를 보며 게걸음 + 2초마다 공격 동작 → 지팡이를 내미는 순간(Animation Event) 마법구
// Dead  : 래그돌로 쓰러짐 → 3초 뒤 뼛가루와 함께 사라짐
[RequireComponent(typeof(NavMeshAgent))]
public class GroundEnemy : EnemyBase
{
    [Header("데이터")]
    public GroundEnemyData data;
    public EnemyOrbData orbData;

    [Header("연결")]
    public Transform firePoint;           // 마법구가 나오는 곳 (★ 18: 지팡이 끝)
    public LayerMask environmentMask;
    public Animator animator;             // ★ 18: 모델의 Animator
    public RagdollController ragdoll;     // ★ 18

    NavMeshAgent agent;
    int strafeDir;
    float strafeTimer;
    float attackTimer;
    float deadTimer;

    // ★ 18: 공격 동작 중인지 (동작 시작 → 이벤트에서 발사)
    bool casting;
    float castTimer;
    const float CastSafety = 0.6f;        // 이벤트가 이만큼 안 오면 그냥 발사 (안전장치)

    Vector3 lastPos;                      // ★ 18: 애니메이션용 이동 속도 계산

    protected override void Awake()
    {
        base.Awake();
        SetupHealth(data.maxHealth);

        agent = GetComponent<NavMeshAgent>();
        agent.speed = data.moveSpeed;
        agent.updateRotation = false;

        strafeDir = Random.value < 0.5f ? 1 : -1;
        strafeTimer = Random.Range(1.5f, 3f);
        attackTimer = Random.Range(0f, data.attackInterval * 0.5f);
        lastPos = transform.position;
    }

    protected override void Update()
    {
        base.Update();
        if (state == EnemyState.Chase || state == EnemyState.Attack)
            transform.rotation = Quaternion.LookRotation(DirectionToPlayer());

        if (state != EnemyState.Dead)
        {
            UpdateAnimator();   // ★ 18
            UpdateCast();       // ★ 18
        }
    }

    // ★ 18: 이번 프레임에 실제로 움직인 만큼으로 MoveX·MoveY
    // (게걸음은 agent.Move라서 agent.velocity에 안 잡힘 → 위치 변화로 계산)
    void UpdateAnimator()
    {
        Vector3 velocity = (transform.position - lastPos) / Mathf.Max(Time.deltaTime, 0.0001f);
        lastPos = transform.position;

        Vector3 local = transform.InverseTransformDirection(velocity) / data.moveSpeed;
        animator.SetFloat("MoveX", local.x, 0.1f, Time.deltaTime);
        animator.SetFloat("MoveY", local.z, 0.1f, Time.deltaTime);
    }

    protected override void UpdateIdle()
    {
        if (DistanceToPlayer() <= data.detectRange)
            state = EnemyState.Chase;
    }

    protected override void UpdateChase()
    {
        float dist = DistanceToPlayer();

        if (dist >= data.keepMin && dist <= data.keepMax)
        {
            state = EnemyState.Attack;
            agent.ResetPath();
            return;
        }

        if (dist > data.keepMax)
            agent.SetDestination(player.position);
        else
            agent.SetDestination(transform.position - DirectionToPlayer() * 3f);
    }

    protected override void UpdateAttack()
    {
        float dist = DistanceToPlayer();

        if (dist < data.keepMin - 0.5f || dist > data.keepMax + 0.5f)
        {
            state = EnemyState.Chase;
            return;
        }

        // 공격 타이밍 (안 보이면 안 쏨)
        attackTimer += Time.deltaTime;
        if (!CanSeePlayer())
        {
            attackTimer = Mathf.Min(attackTimer, data.attackInterval - data.losReactionTime);
        }
        else if (attackTimer >= data.attackInterval && !casting)
        {
            attackTimer = 0f;
            StartCast();        // ★ 18: 바로 쏘지 않고 공격 동작부터
        }

        strafeTimer -= Time.deltaTime;
        if (strafeTimer <= 0f) FlipStrafe();

        Vector3 side = Vector3.Cross(Vector3.up, DirectionToPlayer()) * strafeDir;

        if (NavMesh.Raycast(transform.position, transform.position + side * 0.8f, out _, NavMesh.AllAreas))
        {
            FlipStrafe();
            return;
        }

        float speed = data.moveSpeed * data.strafeSpeedRatio;
        agent.Move(side * speed * Time.deltaTime);
    }

    void FlipStrafe()
    {
        strafeDir = -strafeDir;
        strafeTimer = Random.Range(1.5f, 3f);
    }

    // ★ 18: 공격 동작 시작 (상체 레이어의 Attack)
    void StartCast()
    {
        casting = true;
        castTimer = 0f;
        animator.SetTrigger("Attack");
    }

    // ★ 18: 안전장치 — 이벤트가 안 오면 0.6초 뒤 발사
    void UpdateCast()
    {
        if (!casting) return;
        castTimer += Time.deltaTime;
        if (castTimer >= CastSafety) OnFireEvent();
    }

    // ★ 18: EnemyAnimEventRelay가 부름 (지팡이를 내미는 순간)
    public void OnFireEvent()
    {
        if (!casting || state == EnemyState.Dead) return;
        casting = false;
        Shoot();
    }

    bool CanSeePlayer()
    {
        Vector3 eye = transform.position + Vector3.up * 1.5f;
        Vector3 head = player.position + Vector3.up * 1.6f;
        Vector3 chest = player.position + Vector3.up * 0.9f;

        bool headBlocked = Physics.Linecast(eye, head, environmentMask, QueryTriggerInteraction.Ignore);
        bool chestBlocked = Physics.Linecast(eye, chest, environmentMask, QueryTriggerInteraction.Ignore);
        return !headBlocked || !chestBlocked;
    }

    // 쏘는 순간의 플레이어 가슴으로 직선
    void Shoot()
    {
        Vector3 target = player.position + Vector3.up * 0.9f;
        Vector3 dir = (target - firePoint.position).normalized;

        GameObject orb = PoolManager.Instance.enemyOrb.Get(firePoint.position, Quaternion.LookRotation(dir));
        orb.GetComponent<Projectile>().Launch(dir, orbData.speed, orbData.damage, orbData.range,
                                              PoolManager.Instance.enemyOrbHit);
    }

    // ★ 18: 맞으면 상체 움찔 (공격 동작 중이면 생략)
    protected override void OnHit(DamageInfo info)
    {
        if (!casting) animator.SetTrigger("Hit");
    }

    // ── 죽는 순간: 래그돌 ──
    protected override void OnDeath(DamageInfo info)
    {
        casting = false;
        deadTimer = 0f;
        ragdoll.Activate(info.point, info.direction, data.ragdollForce);   // ★ 18
    }

    // ── 죽음: 3초 뒤 뼛가루 + 사라짐 ──
    protected override void UpdateDead()
    {
        deadTimer += Time.deltaTime;
        if (deadTimer >= data.corpseTime)
        {
            PoolManager.Instance.boneDust.Get(ragdoll.CenterPosition, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}