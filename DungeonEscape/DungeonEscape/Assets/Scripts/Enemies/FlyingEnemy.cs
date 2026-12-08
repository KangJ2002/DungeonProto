using UnityEngine;

// 비행 몬스터 (도깨비불)
// Idle  : 제자리에서 둥둥. 15m 안에 오면 → Chase
// Chase : 플레이어에게서 8m 떨어진 곳으로 날아감 → 도착하면 Attack
// Attack: 플레이어 주위를 돌며 3초마다 마법구 (안 보이면 안 쏨)
// Dead  : 떨어지며 빛이 꺼짐 → 1초 뒤 사라짐 (보스가 부른 것은 풀로 돌아감)
public class FlyingEnemy : EnemyBase
{
    [Header("데이터")]
    public FlyingEnemyData data;
    public EnemyOrbData orbData;

    [Header("연결")]
    public Renderer bodyRenderer;
    public Light glowLight;
    public ParticleSystem trail;
    public LayerMask environmentMask;

    [Header("날 수 있는 범위 (방 1 기준)")]
    public Vector3 roomCenter = Vector3.zero;
    public Vector2 roomHalfSize = new Vector2(9f, 14f);
    public float maxY = 4.55f;

    [HideInInspector] public bool summoned;   // 보스가 부른 것인지

    Vector3 home;
    float bobTime;
    float orbitAngle;
    int orbitDir;
    float attackTimer;

    Color baseColor;
    Color emissionColor;
    float lightIntensity;
    float deadTimer;
    float fallSpeed;

    protected override bool ScalesWithDifficulty => false;   // 도깨비불은 난이도와 상관없이 같은 체력

    protected override void Awake()
    {
        base.Awake();
        SetupHealth(data.maxHealth);

        home = transform.position;
        bobTime = Random.Range(0f, 10f);
        orbitDir = Random.value < 0.5f ? 1 : -1;

        baseColor = bodyRenderer.material.color;
        emissionColor = bodyRenderer.material.GetColor("_EmissionColor");
        lightIntensity = glowLight.intensity;
    }

    // 보스가 풀에서 꺼낸 직후 부름 — 새것처럼 되돌리고, 보스방 범위로 바꾸고, 바로 추격
    public void ResetForSummon(Vector3 center, Vector2 halfSize, float ceilingY)
    {
        summoned = true;
        roomCenter = center;
        roomHalfSize = halfSize;
        maxY = ceilingY;

        SetupHealth(data.maxHealth);          // 체력 가득
        state = EnemyState.Chase;             // 처음부터 플레이어를 발견한 상태
        attackTimer = 0f;
        orbitDir = Random.value < 0.5f ? 1 : -1;

        // 죽을 때 바꿔 놓은 것들 되돌리기
        GetComponent<Collider>().enabled = true;
        glowLight.intensity = lightIntensity;
        bodyRenderer.material.color = baseColor;
        bodyRenderer.material.SetColor("_EmissionColor", emissionColor);
        trail.Play();

        // 죽을 때 스스로 꺼진 머리 위 체력바 다시 켜기
        EnemyHealthBar bar = GetComponentInChildren<EnemyHealthBar>(true);
        if (bar != null) bar.gameObject.SetActive(true);
    }

    protected override SoundId DeathSound => SoundId.WispDeath;   // 뼈 소리 대신 빛이 꺼지는 소리

    protected override void UpdateIdle()
    {
        Bob();
        FlyToward(home, data.flySpeed);
        if (CanDetect(data.detectRange))
            state = EnemyState.Chase;
    }

    protected override void UpdateChase()
    {
        Bob();
        Vector3 away = -DirectionToPlayer();
        Vector3 target = player.position + away * data.orbitRadius;
        FlyToward(target, data.flySpeed);

        if (Mathf.Abs(DistanceToPlayer() - data.orbitRadius) < 1.5f)
        {
            state = EnemyState.Attack;
            orbitAngle = Mathf.Atan2(away.z, away.x);
        }
    }

    protected override void UpdateAttack()
    {
        Bob();

        if (DistanceToPlayer() > data.orbitRadius + 4f)
        {
            state = EnemyState.Chase;
            return;
        }

        orbitAngle += data.flySpeed / data.orbitRadius * orbitDir * Time.deltaTime;
        Vector3 onCircle = new Vector3(Mathf.Cos(orbitAngle), 0f, Mathf.Sin(orbitAngle)) * data.orbitRadius;
        FlyToward(player.position + onCircle, data.flySpeed * 1.5f);

        attackTimer += Time.deltaTime;
        if (!CanSeePlayer())
            attackTimer = Mathf.Min(attackTimer, data.attackInterval - data.losReactionTime);
        else if (attackTimer >= data.attackInterval)
        {
            attackTimer = 0f;
            Shoot();
        }
    }

    void Bob()
    {
        bobTime += Time.deltaTime;
        float mid = (data.minHeight + data.maxHeight) / 2f;
        float amp = (data.maxHeight - data.minHeight) / 2f;
        float y = mid + amp * Mathf.Sin(bobTime * data.bobSpeed);
        y = Mathf.Min(y, maxY);

        Vector3 p = transform.position;
        p.y = y;
        transform.position = p;
    }

    void FlyToward(Vector3 target, float speed)
    {
        target.x = Mathf.Clamp(target.x, roomCenter.x - roomHalfSize.x, roomCenter.x + roomHalfSize.x);
        target.z = Mathf.Clamp(target.z, roomCenter.z - roomHalfSize.y, roomCenter.z + roomHalfSize.y);
        target.y = transform.position.y;

        Vector3 move = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime) - transform.position;
        if (move.sqrMagnitude < 0.000001f) return;

        if (IsBlocked(move))
        {
            Vector3 onlyX = new Vector3(move.x, 0f, 0f);
            Vector3 onlyZ = new Vector3(0f, 0f, move.z);
            if (!IsBlocked(onlyX)) move = onlyX;
            else if (!IsBlocked(onlyZ)) move = onlyZ;
            else return;
        }

        transform.position += move;
    }

    bool IsBlocked(Vector3 move)
    {
        if (move.sqrMagnitude < 0.000001f) return true;
        return Physics.SphereCast(transform.position, data.radius, move.normalized, out _,
                                  move.magnitude + 0.05f, environmentMask, QueryTriggerInteraction.Ignore);
    }

    bool CanSeePlayer()
    {
        Vector3 head = player.position + Vector3.up * 1.6f;
        Vector3 chest = player.position + Vector3.up * 0.9f;
        bool headBlocked = Physics.Linecast(transform.position, head, environmentMask, QueryTriggerInteraction.Ignore);
        bool chestBlocked = Physics.Linecast(transform.position, chest, environmentMask, QueryTriggerInteraction.Ignore);
        return !headBlocked || !chestBlocked;
    }

    void Shoot()
    {
        AudioManager.Play(SoundId.EnemyCast, transform.position);
        Vector3 target = player.position + Vector3.up * 0.9f;
        Vector3 dir = (target - transform.position).normalized;
        GameObject orb = PoolManager.Instance.enemyOrb.Get(transform.position, Quaternion.LookRotation(dir));
        orb.GetComponent<Projectile>().Launch(dir, orbData.speed, orbData.damage, orbData.range,
                                              PoolManager.Instance.enemyOrbHit);
    }

    protected override void Knockback(Vector3 direction)
    {
        Vector3 step = KnockbackStep(direction);
        if (!IsBlocked(step)) transform.position += step;   // 벽 쪽이면 밀지 않음 (벽 속으로 들어가지 않게)
    }

    protected override void OnDeath(DamageInfo info)
    {
        GetComponent<Collider>().enabled = false;
        trail.Stop();
        deadTimer = 0f;
        fallSpeed = 0f;
    }

    protected override void UpdateDead()
    {
        deadTimer += Time.deltaTime;

        fallSpeed += 15f * Time.deltaTime;
        Vector3 p = transform.position;
        p.y = Mathf.Max(data.radius, p.y - fallSpeed * Time.deltaTime);
        transform.position = p;

        float k = Mathf.Min(1f, deadTimer / 1f);
        glowLight.intensity = lightIntensity * (1f - k);
        bodyRenderer.material.SetColor("_EmissionColor", emissionColor * (1f - k));
        bodyRenderer.material.color = Color.Lerp(baseColor, new Color(0.1f, 0.1f, 0.1f), k);

        if (deadTimer >= 1f)
        {
            if (summoned) GetComponent<PooledObject>().Release();   // 보스가 부른 것은 풀로
            else Destroy(gameObject);                                // 방 1 몬스터는 지움
        }
    }
}