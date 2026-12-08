using UnityEngine;
using UnityEngine.AI;

// 근접 해골 (빠른 해골. 방패병은 이것을 물려받음)
// Idle  : 발견 거리 안에 오면 → Chase
// Chase : NavMesh로 플레이어에게 달려감. 공격 거리 안 + 쉬는 시간 끝 → Attack
// Attack: 멈춰서 예고(칼 들어 올림) → 내려치는 순간(Animation Event) 앞쪽 부채꼴 안이면 피해 → 잠깐 쉼
//         예고 앞 절반 동안만 플레이어 쪽으로 돌고, 그 뒤엔 방향 고정 → 옆으로 피하거나 물러날 수 있음
// Dead  : 래그돌 → 뼛가루와 함께 사라짐
[RequireComponent(typeof(NavMeshAgent))]
public class MeleeEnemy : EnemyBase
{
    [Header("데이터")]
    public MeleeEnemyData data;

    [Header("연결")]
    public Animator animator;
    public RagdollController ragdoll;

    protected NavMeshAgent agent;
    PlayerHealth playerHealth;

    float attackTimer;     // 공격을 시작한 뒤 지난 시간
    float restTimer;       // 남은 쉬는 시간
    bool struck;           // 이번 공격에서 내려쳤는지 (한 번만)
    float deadTimer;

    protected override void Awake()
    {
        base.Awake();
        SetupHealth(data.maxHealth);
        playerHealth = player.GetComponent<PlayerHealth>();

        agent = GetComponent<NavMeshAgent>();
        agent.speed = data.moveSpeed;
        agent.stoppingDistance = data.attackRange * 0.8f;
        agent.updateRotation = false;                  // 도는 속도는 코드가 정함 (방패병은 느리게)
    }

    void Start()
    {
        // 공격 애니 속도: 클립의 내려치는 순간이 예고 시간 끝에 오도록
        animator.SetFloat("AttackSpeed", data.clipImpactTime / data.windup);
    }

    protected override void Update()
    {
        base.Update();
        if (state == EnemyState.Dead) return;

        // 몸 방향: 추격 중, 또는 예고 앞 절반 동안만 플레이어 쪽으로
        if (state == EnemyState.Chase || (state == EnemyState.Attack && attackTimer < data.windup * 0.5f))
            TurnTowards(DirectionToPlayer());

        animator.SetFloat("Speed", agent.velocity.magnitude / data.moveSpeed, 0.1f, Time.deltaTime);
        restTimer = Mathf.Max(0f, restTimer - Time.deltaTime);
    }

    void TurnTowards(Vector3 dir)
    {
        if (dir.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation,
            Quaternion.LookRotation(dir), data.turnSpeed * Time.deltaTime);
    }

    protected override void UpdateIdle()
    {
        if (CanDetect(data.detectRange))
            state = EnemyState.Chase;
    }

    protected override void UpdateChase()
    {
        agent.isStopped = false;
        agent.SetDestination(player.position);

        if (DistanceToPlayer() <= data.attackRange && restTimer <= 0f)
            StartAttack();
    }

    void StartAttack()
    {
        state = EnemyState.Attack;
        attackTimer = 0f;
        struck = false;
        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        animator.SetTrigger("Attack");
        AudioManager.Play(SoundId.MeleeWindup, transform.position);
        OnAttackStarted();
    }

    // 물려받는 스크립트용: 공격 시작·끝 (방패병은 공격하는 동안 방패 자세를 내림)
    protected virtual void OnAttackStarted() { }
    protected virtual void OnAttackEnded() { }

    protected override void UpdateAttack()
    {
        attackTimer += Time.deltaTime;

        // 안전장치: 이벤트가 안 오면 예고 시간 + 0.15초에 내려침
        if (!struck && attackTimer >= data.windup + 0.15f) Strike();

        // 동작이 끝나면 쉬는 시간을 두고 다시 추격
        if (attackTimer >= data.windup + data.afterStrike)
        {
            restTimer = data.restTime;
            state = EnemyState.Chase;
            OnAttackEnded();
        }
    }

    // MeleeAnimEventRelay가 부름 (공격 클립에서 칼을 내려치는 순간)
    public virtual void OnStrikeEvent()
    {
        if (state == EnemyState.Attack && !struck) Strike();
    }

    // 내려치기: 앞쪽 부채꼴(거리 + 각도) 안에 플레이어가 있으면 피해
    void Strike()
    {
        struck = true;
        AudioManager.Play(SoundId.MeleeSwing, transform.position + transform.forward);
        Vector3 to = player.position - transform.position;
        float height = Mathf.Abs(to.y);
        to.y = 0f;

        bool inRange = to.magnitude <= data.attackRange + 0.4f;               // 칼 길이만큼 여유
        bool inFront = Vector3.Angle(transform.forward, to) <= data.attackArc / 2f;
        if (inRange && inFront && height < 2f && !playerHealth.IsDead)
        {
            playerHealth.TakeDamage(new DamageInfo
            {
                amount = data.damage,
                point = player.position + Vector3.up,
                direction = to.normalized
            });
        }
    }

    protected override void Knockback(Vector3 direction)
    {
        if (agent.enabled && agent.isOnNavMesh) agent.Move(KnockbackStep(direction));
    }

    protected override void OnDeath(DamageInfo info)
    {
        deadTimer = 0f;
        ragdoll.Activate(info.point, info.direction, data.ragdollForce);
    }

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
