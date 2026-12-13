using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public enum BossState { Sleep, Wake, Chase, Telegraph, Attack, Weak, Summon, Roar, Dead }
public enum BossPattern { None, Blast, Fan, Charge }

// 보스: 감옥의 파수꾼
// 판단(상태머신)은 코드가 하고, Animator는 보여 주기만 한다.
// 상태가 바뀔 때 PlayAnim("상태 이름")으로 애니메이션을 바꾼다.
[RequireComponent(typeof(NavMeshAgent))]
public class BossController : MonoBehaviour, IDamageable
{
    enum BossEvent { None, Summon1, Phase2, Summon2 }

    [Header("데이터")]
    public BossData data;

    [Header("연결")]
    public Transform model;                       // Skeleton_Warrior
    public Animator animator;                     // 모델의 Animator
    public RagdollController ragdoll;
    public BossGlow glow;
    public BossShield shield;
    public CinemachineImpulseSource roarImpulse;
    public GameObject meleeSummonPrefab;          // 함께 소환하는 빠른 해골 (MeleeEnemy 프리팹)

    [Header("약점")]
    public LayerMask weakPointMask;

    [Header("방")]
    public Vector3 roomCenter = new Vector3(0f, 0f, -442f);
    public float roomHalfSize = 21f;      // 둥근 보스 동굴의 반지름 (동굴 던전 만들기가 맞춰 넣음)

    [Header("확인용 (보기만 하세요)")]
    [SerializeField] BossState state = BossState.Sleep;
    [SerializeField] BossPattern pattern;
    [SerializeField] int health;
    [SerializeField] int phase = 1;
    [SerializeField] float attackCooldown;
    [SerializeField] bool summon1Done;
    [SerializeField] bool summon2Done;

    public BossState State => state;
    public int Health => health;
    public int MaxHealth => Mathf.RoundToInt(data.maxHealth * GameSettings.BossHealthMult);   // 난이도 표의 보스 체력 배율
    public int Phase => phase;
    public bool IsAlive => health > 0;
    public bool ShowBar => state != BossState.Sleep && state != BossState.Dead;
    public bool ShieldActive => shield.IsActive;

    NavMeshAgent agent;
    Transform player;
    CharacterController playerCC;
    PlayerHealth playerHealth;
    PlayerController playerMove;
    float timer;

    BossPattern last1, last2;
    float blastWarn;
    bool secondFanFired;

    // 돌진
    Vector3 chargeDir;             // 달릴 방향 (예고할 때 정해지고 안 바뀜)
    float chargeDistance;          // 달릴 거리
    float chargeTraveled;          // 지금까지 달린 거리
    bool chargeHitsWall;           // 끝에 벽이 있는지 → 있으면 부딪혀서 약점 노출
    bool chargeHitPlayer;          // 이번 돌진에서 이미 플레이어를 쳤는지 (한 번만)
    Vector3 lineStart, lineEnd;    // 바닥 예고선의 시작·끝
    LineRenderer lineBack;         // 예고선 바탕 (흐린 빨강, 전체 길이)
    LineRenderer lineFill;         // 예고선 차오르는 부분 (진한 빨강)

    readonly List<FlyingEnemy> summons = new List<FlyingEnemy>();
    readonly List<EnemyBase> meleeSummons = new List<EnemyBase>();   // 함께 소환한 빠른 해골
    float shieldBlastTimer;
    float castTimer = 99f;
    bool shieldBlastAnim;          // 보호막 중 장판 동작을 하는 중인지

    bool corpseGone;
    bool navFixTried;              // 길찾기 바닥 밖일 때 옮기기를 한 번 해 봤는지               // 시체가 사라졌는지

    // 번쩍임 (색 + Emission, 빛나는 눈·핵은 제외)
    Renderer[] renderers;
    Color[] originalColors;
    Color[] originalEmissions;
    float flashTimer;
    const float FlashTime = 0.1f;
    static readonly Color FlashEmission = new Color(0.6f, 0.6f, 0.6f);

    float AttackInterval => phase == 2 ? data.attackInterval2 : data.attackInterval;
    float TelegraphTime  => phase == 2 ? data.telegraphTime2  : data.telegraphTime;
    float ChargeTelegraphTime => phase == 2 ? data.chargeTelegraph2 : data.chargeTelegraph;
    Color GlowColor      => phase == 2 ? data.glowPhase2      : data.glowNormal;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = data.moveSpeed;
        agent.stoppingDistance = data.stopDistance;
        agent.updateRotation = false;

        GameObject p = GameObject.FindWithTag("Player");
        player = p.transform;
        playerCC = p.GetComponent<CharacterController>();
        playerHealth = p.GetComponent<PlayerHealth>();
        playerMove = p.GetComponent<PlayerController>();

        health = MaxHealth;
        lastMaxHealth = MaxHealth;
        GameSettings.DifficultyChanged += OnDifficultyChanged;

        // 번쩍일 부품 = 모델의 그림 중 빛나는 구(눈·핵)를 뺀 것
        List<Renderer> list = new List<Renderer>();
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>())
            if (System.Array.IndexOf(glow.glowRenderers, r) < 0) list.Add(r);
        renderers = list.ToArray();

        originalColors = new Color[renderers.Length];
        originalEmissions = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material m = renderers[i].material;
            originalColors[i] = m.color;
            originalEmissions[i] = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        }
    }

    void Start()
    {
        SetState(BossState.Sleep);
        PlayAnim("Sleep");                    // 바닥에 무너진 자세
        glow.Set(data.glowNormal, 0.15f);

        lineBack = MakeChargeLine("ChargeLineBack", 0.25f);
        lineFill = MakeChargeLine("ChargeLineFill", 0.6f);
    }

    void Update()
    {
        // 길찾기 바닥 밖에 놓였으면 한 번 가까운 바닥으로 옮겨 봄 (못 찾으면 로그)
        if (agent.enabled && !agent.isOnNavMesh && !navFixTried)
        {
            navFixTried = true;
            var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas };
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4f, filter)) agent.Warp(hit.position);
            else Debug.LogWarning($"[길찾기] 보스: 근처에 Boss 길찾기 바닥이 없음 ({transform.position})");
        }

        switch (state)
        {
            case BossState.Sleep: break;
            case BossState.Wake:      UpdateWake();      break;
            case BossState.Chase:     UpdateChase();     break;
            case BossState.Telegraph: UpdateTelegraph(); break;
            case BossState.Attack:    UpdateAttack();    break;
            case BossState.Weak:      UpdateWeak();      break;
            case BossState.Summon:    UpdateSummon();    break;
            case BossState.Roar:      UpdateRoar();      break;
            case BossState.Dead:      UpdateDead();      break;
        }
        UpdateFlash();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        DebugKeys();
#endif
    }

    void SetState(BossState next)
    {
        state = next;
        timer = 0f;
        animator.speed = 1f;                      // 돌진 때 빠르게 돌린 애니 속도를 원래대로
        if (lineBack != null) { lineBack.enabled = false; lineFill.enabled = false; }   // 예고선 숨김
        if (agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = next != BossState.Chase;
            if (next != BossState.Chase) agent.velocity = Vector3.zero;
        }
    }

    // 애니메이션 바꾸기 — Animator 안의 상태 이름으로 0.15초 동안 부드럽게 넘어감
    void PlayAnim(string animState)
    {
        animator.CrossFadeInFixedTime(animState, 0.15f);
    }

    public void Wake()
    {
        if (state != BossState.Sleep) return;
        SetState(BossState.Wake);
        AudioManager.Play(SoundId.BossWake, transform.position);
        PlayAnim("Wake");                     // 바닥에서 일어나기
    }

    void UpdateWake()
    {
        timer += Time.deltaTime;
        float k = Mathf.Clamp01(timer / data.wakeTime);
        glow.Set(data.glowNormal, Mathf.Lerp(0.15f, 1f, k));

        if (timer >= data.wakeTime)
            GoChase(AttackInterval * 0.6f);
    }

    // ── 기준선 ──
    BossEvent NextEvent(out int hpLine)
    {
        hpLine = 0;
        if (!summon1Done) { hpLine = Mathf.CeilToInt(MaxHealth * data.summonRatio1); return BossEvent.Summon1; }
        if (phase == 1)   { hpLine = Mathf.CeilToInt(MaxHealth * data.phase2Ratio);  return BossEvent.Phase2; }
        if (!summon2Done) { hpLine = Mathf.CeilToInt(MaxHealth * data.summonRatio2); return BossEvent.Summon2; }
        return BossEvent.None;
    }

    void StartEvent(BossEvent ev)
    {
        if (ev == BossEvent.Phase2) { StartRoar(); return; }
        if (ev == BossEvent.Summon1) summon1Done = true;
        else summon2Done = true;
        StartSummon();
    }

    void GoChase(float cooldown)
    {
        BossEvent ev = NextEvent(out int hpLine);
        if (ev != BossEvent.None && health <= hpLine) { StartEvent(ev); return; }

        attackCooldown = cooldown;
        SetState(BossState.Chase);
        PlayAnim("Locomotion");               // 대기 ↔ 걷기 (Speed 값으로 섞임)
    }

    // ── 추격 ──
    void UpdateChase()
    {
        timer += Time.deltaTime;
        agent.SetDestination(player.position);
        FacePlayer();
        glow.Set(GlowColor, 1f);

        // 실제 걷는 빠르기(0 ~ 1)를 Animator에 → 멈추면 대기, 걸으면 걷기
        animator.SetFloat("Speed", agent.velocity.magnitude / data.moveSpeed, 0.1f, Time.deltaTime);

        attackCooldown = Mathf.Max(0f, attackCooldown - Time.deltaTime);
        if (attackCooldown <= 0f)
            StartAttack(PickPattern());
    }

    // 장판 / 탄막 / 돌진 중 무작위. 단, 같은 패턴 3번 연속은 안 됨 (다시 뽑기)
    BossPattern PickPattern()
    {
        BossPattern[] all = { BossPattern.Blast, BossPattern.Fan, BossPattern.Charge };
        BossPattern p;
        do p = all[Random.Range(0, all.Length)];
        while (p == last1 && p == last2);
        last2 = last1;
        last1 = p;
        return p;
    }

    void StartAttack(BossPattern p)
    {
        pattern = p;
        if (p == BossPattern.Blast)
        {
            blastWarn = CastFloorBlast();
            AudioManager.Play(SoundId.BossBlastWarn, transform.position);
            SetState(BossState.Attack);
            PlayAnim("Blast");                // 팔을 들어 올리는 동작
        }
        else if (p == BossPattern.Charge)
        {
            SetState(BossState.Telegraph);
            PlayAnim("Telegraph");            // 힘 모으기 (돌진 예고)
            PrepareCharge();                  // 방향·거리를 정하고 바닥에 빨간 예고선
            AudioManager.Play(SoundId.BossBlastWarn, transform.position);
        }
        else
        {
            SetState(BossState.Telegraph);
            PlayAnim("Telegraph");            // 주문 외우기 (탄막 예고)
        }
    }

    // ── 예고 (탄막 전) ──
    void UpdateTelegraph()
    {
        timer += Time.deltaTime;
        float k = Mathf.Clamp01(timer / (pattern == BossPattern.Charge ? ChargeTelegraphTime : TelegraphTime));
        glow.Set(GlowColor, 1f + 1.5f * k);   // 빛이 점점 강해짐

        if (pattern == BossPattern.Charge)
        {
            // 앞 60% 동안은 플레이어를 따라 방향을 다시 정함 → 그 뒤엔 고정 (벽을 등지고 있다가 옆으로 피하면 벽에 박음)
            bool tracking = k < data.chargeTrackRatio;
            if (tracking) PrepareCharge();
            Color c = lineFill.startColor;
            c.a = tracking ? 0.6f : 0.95f;    // 방향이 멈추면 더 진한 빨강
            lineFill.startColor = lineFill.endColor = c;
            SetLine(lineFill, lineStart, Vector3.Lerp(lineStart, lineEnd, k));   // 예고선이 보스 쪽에서 끝까지 차오름
            if (k >= 1f) StartCharge();
            return;
        }

        FacePlayer();

        if (k >= 1f)
        {
            SetState(BossState.Attack);
            PlayAnim("Shoot");                // 앞으로 내미는 발사 동작
            secondFanFired = false;
            FireFan(false);
        }
    }

    // ── 공격 ──
    void UpdateAttack()
    {
        timer += Time.deltaTime;
        glow.Set(GlowColor, 1.3f);

        if (pattern == BossPattern.Charge)
        {
            UpdateCharge();
            return;
        }

        if (pattern == BossPattern.Blast)
        {
            if (timer >= blastWarn + 0.2f) StartWeak();
            return;
        }

        FacePlayer();
        bool twice = phase == 2;
        if (twice && !secondFanFired && timer >= data.fanRepeatDelay)
        {
            secondFanFired = true;
            animator.Play("Shoot", 0, 0f);    // 발사 동작을 처음부터 한 번 더
            FireFan(true);
        }
        float lastShot = twice ? data.fanRepeatDelay : 0f;
        if (timer >= lastShot + 0.4f) GoChase(AttackInterval);
    }

    // ── 약점 노출 ──
    void StartWeak()
    {
        SetState(BossState.Weak);
        PlayAnim("Weak");                     // 축 처져 숨 고르는 자세
    }

    void UpdateWeak()
    {
        timer += Time.deltaTime;
        glow.Set(data.weakColor, 2f + 0.8f * Mathf.Sin(timer * 25f));
        if (timer >= data.weakTime) GoChase(AttackInterval);
    }

    // ── 소환 + 보호막 ──
    void StartSummon()
    {
        int count = phase == 2 ? data.summonCount2 : data.summonCount;
        summons.Clear();

        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            Vector3 p = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * data.summonDistance;
            p.y = data.summonHeight;

            FlyingEnemy w = PoolManager.Instance.wisp.Get(p, Quaternion.identity).GetComponent<FlyingEnemy>();
            w.ResetForSummon(roomCenter, new Vector2(roomHalfSize - 1f, roomHalfSize - 1f), 7f);
            summons.Add(w);
        }

        // 빠른 해골도 보스 둘레 바닥에 (도깨비불 사이 각도), 길찾기 바닥 위로 맞춰서
        meleeSummons.Clear();
        int melee = meleeSummonPrefab == null ? 0 : (phase == 2 ? data.summonMelee2 : data.summonMelee);
        for (int i = 0; i < melee; i++)
        {
            float a = (i + 0.5f) * Mathf.PI * 2f / Mathf.Max(1, melee) + 0.6f;
            Vector3 p = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (data.summonDistance + 1f);
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;
            GameObject m = Instantiate(meleeSummonPrefab, hit.position, Quaternion.LookRotation(player.position - hit.position));
            EnemyBase e = m.GetComponent<EnemyBase>();
            e.Alert();                                     // 처음부터 플레이어를 쫓음
            meleeSummons.Add(e);
        }

        shield.Show();
        shieldBlastTimer = AttackInterval * data.shieldBlastIntervalMult;
        castTimer = 99f;
        shieldBlastAnim = false;
        SetState(BossState.Summon);
        animator.SetFloat("Speed", 0f);       // 소환 동작이 끝나면 대기 자세로
        AudioManager.Play(SoundId.BossSummon, transform.position);
        PlayAnim("Summon");                   // 소환 동작 (끝나면 Animator가 Locomotion으로)
    }

    void UpdateSummon()
    {
        timer += Time.deltaTime;
        castTimer += Time.deltaTime;
        FacePlayer();
        glow.Set(GlowColor, 1.2f);

        shieldBlastTimer -= Time.deltaTime;
        if (shieldBlastTimer <= 0f)
        {
            blastWarn = CastFloorBlast();
            AudioManager.Play(SoundId.BossBlastWarn, transform.position);
            castTimer = 0f;
            shieldBlastTimer = blastWarn + AttackInterval * data.shieldBlastIntervalMult;
            PlayAnim("Blast");
            shieldBlastAnim = true;
        }

        // 장판이 터지고 조금 지나면 대기 자세로
        if (shieldBlastAnim && castTimer >= blastWarn + 0.3f)
        {
            shieldBlastAnim = false;
            PlayAnim("Locomotion");
        }

        if (AllSummonsDead())
        {
            shield.Break();
            StartWeak();
        }
    }

    bool AllSummonsDead()
    {
        foreach (FlyingEnemy w in summons)
            if (w.IsAlive) return false;
        foreach (EnemyBase e in meleeSummons)
            if (e != null && e.IsAlive) return false;
        return true;
    }

    // ── 포효 → 2페이즈 ──
    void StartRoar()
    {
        phase = 2;
        if (roarImpulse != null) roarImpulse.GenerateImpulse();
        AudioManager.Play(SoundId.BossRoar, transform.position);
        SetState(BossState.Roar);
        PlayAnim("Roar");
    }

    void UpdateRoar()
    {
        timer += Time.deltaTime;
        float k = Mathf.Clamp01(timer / data.roarTime);
        glow.Set(GlowColor, 1f + 1.5f * Mathf.Sin(k * Mathf.PI));
        if (k >= 1f) GoChase(AttackInterval * 0.5f);
    }

    // ── 돌진 ──
    // 1) 예고: 플레이어 쪽을 보고, 그 방향으로 최대 거리까지 길찾기 바닥 위에 선을 그어 봄
    //    → 중간에 바닥이 끝나면(= 벽) 거기까지만 달리고, 부딪혔다고 기억
    void PrepareCharge()
    {
        FacePlayer();
        chargeDir = transform.forward;
        chargeTraveled = 0f;
        chargeHitPlayer = false;

        Vector3 start = transform.position;
        Vector3 end = start + chargeDir * data.chargeMaxDistance;
        NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas };
        chargeHitsWall = NavMesh.Raycast(start, end, out NavMeshHit hit, filter);
        chargeDistance = chargeHitsWall ? hit.distance : data.chargeMaxDistance;

        // 선은 보스 가운데부터, 멈춘 뒤 보스 몸 앞쪽 끝까지
        lineStart = start;
        lineEnd = start + chargeDir * (chargeDistance + data.bodyRadius);
        SetLine(lineBack, lineStart, lineEnd);
        SetLine(lineFill, lineStart, lineStart);
    }

    // 2) 출발: 걷기 애니를 빠르게 돌리며 달림
    void StartCharge()
    {
        SetState(BossState.Attack);
        PlayAnim("Locomotion");
        animator.SetFloat("Speed", 1f);
        animator.speed = 2.5f;
        AudioManager.Play(SoundId.BossRoar, transform.position);
    }

    // 3) 달리기: 정한 방향으로 곧게. 플레이어에 닿으면 한 번만 피해 + 밀어내기
    void UpdateCharge()
    {
        float step = Mathf.Min(data.chargeSpeed * Time.deltaTime, chargeDistance - chargeTraveled);
        agent.Move(chargeDir * step);         // 길찾기 바닥 밖으로는 못 나감
        chargeTraveled += step;

        if (!chargeHitPlayer) CheckChargeHit();

        bool arrived = chargeTraveled >= chargeDistance - 0.01f;
        bool tooLong = timer > chargeDistance / data.chargeSpeed + 0.5f;   // 무언가에 걸렸을 때 안전장치
        if (arrived || tooLong) EndCharge();
    }

    void CheckChargeHit()
    {
        if (playerHealth.IsDead) return;
        Vector3 d = player.position - transform.position;
        if (Mathf.Abs(d.y) > 3f) return;      // 높이가 많이 다르면 안 맞음
        d.y = 0f;
        if (d.magnitude > data.bodyRadius + playerCC.radius + 0.3f) return;

        chargeHitPlayer = true;
        playerHealth.TakeDamage(new DamageInfo { amount = data.chargeDamage, point = player.position + Vector3.up, direction = chargeDir });

        // 옆으로 튕겨 나가게 (앞으로만 밀면 보스에게 계속 밀려감): 보스 진행 방향의 옆 + 조금 앞
        Vector3 side = Vector3.Cross(Vector3.up, chargeDir);
        if (Vector3.Dot(d, side) < 0f) side = -side;
        playerMove.Push(side + chargeDir * 0.5f, data.chargeKnockback, 0.3f);
    }

    // 4) 끝: 벽에 부딪혔으면 쿵(효과·소리·흔들림) → 돌아서서 약점 노출, 아니면 바로 추격
    void EndCharge()
    {
        if (chargeHitsWall)
        {
            Vector3 front = Ground(transform.position + chargeDir * data.bodyRadius);
            PoolManager.Instance.floorBlastBoom.Get(front, Quaternion.identity);
            AudioManager.Play(SoundId.BossChargeHit, front);
            if (roarImpulse != null) roarImpulse.GenerateImpulseWithForce(0.5f);
            FacePlayer();                     // 약점(눈·가슴)이 플레이어 쪽을 보게
            StartWeak();
        }
        else
        {
            GoChase(AttackInterval);
        }
    }

    // 바닥에 눕힌 빨간 띠(LineRenderer) 하나 만들기. 재질은 장판 테두리 것을 빌려 씀
    LineRenderer MakeChargeLine(string name, float alpha)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);   // 띠가 바닥에 눕도록 (위를 봄)

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.alignment = LineAlignment.TransformZ;
        lr.positionCount = 2;
        lr.widthMultiplier = data.chargeLineWidth;
        lr.numCapVertices = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.sharedMaterial = PoolManager.Instance.floorBlast.prefab.GetComponent<FloorBlast>().ring.sharedMaterial;
        Color c = new Color(1f, 0.165f, 0.102f, alpha);       // 장판 경고와 같은 빨강
        lr.startColor = c;
        lr.endColor = c;
        lr.enabled = false;
        return lr;
    }

    void SetLine(LineRenderer lr, Vector3 a, Vector3 b)
    {
        float y = transform.position.y + (lr == lineFill ? 0.06f : 0.04f);   // 두 띠가 겹쳐 깜빡이지 않게 높이를 조금 다르게
        lr.SetPosition(0, new Vector3(a.x, y, a.z));
        lr.SetPosition(1, new Vector3(b.x, y, b.z));
        lr.enabled = true;
    }

    float CastFloorBlast()
    {
        int count = phase == 2 ? data.blastCount2 : data.blastCount;
        float warn = phase == 2 ? data.blastWarn2 : data.blastWarn;
        FloorBlast.BlastGroup group = new FloorBlast.BlastGroup();

        List<Vector3> spots = new List<Vector3>();
        spots.Add(Ground(player.position));
        for (int i = 1; i < count; i++)
            spots.Add(RandomSpot(spots));

        foreach (Vector3 s in spots)
        {
            GameObject fb = PoolManager.Instance.floorBlast.Get(s, Quaternion.identity);
            fb.GetComponent<FloorBlast>().Init(data.blastRadius, warn, data.blastDamage, group, playerHealth);
        }
        return warn;
    }

    Vector3 RandomSpot(List<Vector3> spots)
    {
        Vector3 found = Ground(player.position);
        for (int t = 0; t < 30; t++)
        {
            Vector2 r = Random.insideUnitCircle * data.blastRandomRange;
            Vector3 p = Ground(player.position) + new Vector3(r.x, 0f, r.y);

            // 둥근 보스 동굴 안쪽(벽에서 2m 이상)만
            Vector2 fromCenter = new Vector2(p.x - roomCenter.x, p.z - roomCenter.z);
            if (fromCenter.magnitude > roomHalfSize - 2f) continue;

            found = p;
            bool farEnough = true;
            foreach (Vector3 s in spots)
                if (Vector3.Distance(s, p) < data.blastMinGap) farEnough = false;
            if (farEnough) break;
        }
        return found;
    }

    Vector3 Ground(Vector3 v) => new Vector3(v.x, roomCenter.y + 0.03f, v.z);

    void FireFan(bool shiftHalf)
    {
        AudioManager.Play(SoundId.BossFan, transform.position + Vector3.up * 3f);
        int count = phase == 2 ? data.fanCount2 : data.fanCount;
        Vector3 origin = transform.position + Vector3.up * 2.8f + transform.forward * 1f;
        Vector3 chest = player.position + Vector3.up * 0.9f;
        Vector3 baseDir = (chest - origin).normalized;

        float step = data.fanSpreadDeg / (count - 1);
        float start = -data.fanSpreadDeg / 2f + (shiftHalf ? step / 2f : 0f);

        PoolManager pools = PoolManager.Instance;
        for (int i = 0; i < count; i++)
        {
            Vector3 dir = Quaternion.AngleAxis(start + step * i, Vector3.up) * baseDir;
            GameObject orb = pools.bossOrb.Get(origin, Quaternion.LookRotation(dir));
            orb.GetComponent<Projectile>().Launch(dir, data.fanSpeed, data.fanDamage, data.fanRange,
                                                  pools.enemyOrbHit);
        }
    }

    void FacePlayer()
    {
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(d);
    }

    // ── 피해 받기 ──
    public void TakeDamage(DamageInfo info)
    {
        if (state == BossState.Sleep || state == BossState.Wake || state == BossState.Dead) return;
        if (shield.IsActive)
        {
            if (!info.quiet) HitFeedback.Report(info.point, 0, HitKind.Blocked, false);   // 범위 폭발이 보호막에 막힘
            return;
        }

        int amount = info.amount;
        bool weakHit = false;

        if (state == BossState.Weak && info.isFireball && HitsWeakPoint(info, out Vector3 weakPos))
        {
            weakHit = true;
            amount *= data.weakDamageMult;
            PoolManager.Instance.weakSpark.Get(weakPos, Quaternion.identity);
            AudioManager.Play(SoundId.WeakHit, weakPos);
            Debug.Log($"약점 명중! {amount} 피해");
        }

        BossEvent ev = NextEvent(out int hpLine);
        int hp = health - amount;
        if (ev != BossEvent.None) hp = Mathf.Max(hp, hpLine);
        health = Mathf.Max(0, hp);
        HitFeedback.Report(info.point, amount, health <= 0 ? HitKind.Kill : weakHit ? HitKind.Weak : HitKind.Normal, !info.isFireball, info.quiet);
        StartFlash();

        if (health <= 0) { Die(info); return; }      // 맞은 정보를 넘김 (래그돌 방향)

        if (ev != BossEvent.None && health <= hpLine && state != BossState.Roar)
            StartEvent(ev);
    }

    bool HitsWeakPoint(DamageInfo info, out Vector3 weakPos)
    {
        weakPos = Vector3.zero;
        if (Vector3.Dot(info.direction, transform.forward) > 0f) return false;

        Vector3 start = info.point - info.direction * 1.5f;
        if (Physics.Raycast(start, info.direction, out RaycastHit hit, 4.5f,
                            weakPointMask, QueryTriggerInteraction.Collide))
        {
            weakPos = hit.collider.transform.position;
            return true;
        }
        return false;
    }

    // 죽음 = 래그돌
    void Die(DamageInfo info)
    {
        SetState(BossState.Dead);
        shield.Hide();

        PoolManager.Instance.bossOrb.ReleaseAll();
        PoolManager.Instance.floorBlast.ReleaseAll();

        foreach (FlyingEnemy w in summons)
            if (w.IsAlive) w.TakeDamage(new DamageInfo { amount = 9999, point = w.transform.position });
        foreach (EnemyBase e in meleeSummons)
            if (e != null && e.IsAlive) e.TakeDamage(new DamageInfo { amount = 9999, point = e.transform.position, direction = Vector3.up });

        // 애니메이션·길찾기·몸통 판정 끄고, 뼈 물리 켜고, 맞은 방향으로 밀기
        ragdoll.Activate(info.point, info.direction, data.ragdollForce);
        AudioManager.Play(SoundId.BossDeath, transform.position);

        GameManager.Instance.OnBossDefeated();
    }

    // 1초 동안 빛이 꺼지고, 4초 뒤 뼛가루와 함께 사라짐
    void UpdateDead()
    {
        timer += Time.deltaTime;
        glow.Set(GlowColor, Mathf.Max(0f, 1f - timer));

        if (!corpseGone && timer >= data.corpseTime)
        {
            corpseGone = true;
            Vector3 c = ragdoll.CenterPosition;
            for (int i = 0; i < 3; i++)       // 큰 몸이라 뼛가루 3번 (높이 0, 1, 2)
                PoolManager.Instance.boneDust.Get(c + Vector3.up * i, Quaternion.identity);
            model.gameObject.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (state == BossState.Dead) return;

        Vector3 d = player.position - transform.position;
        d.y = 0f;
        float dist = d.magnitude;
        float minDist = data.bodyRadius + playerCC.radius;
        if (dist < 0.001f || dist >= minDist) return;

        playerCC.Move(d / dist * (minDist - dist));
    }

    // 번쩍임 = 색 + Emission을 잠깐 흰색으로
    void StartFlash()
    {
        flashTimer = FlashTime;
        foreach (Renderer r in renderers)
        {
            r.material.color = Color.white;
            if (r.material.HasProperty("_EmissionColor"))
            {
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", FlashEmission);
            }
        }
    }

    void UpdateFlash()
    {
        if (flashTimer <= 0f) return;
        flashTimer -= Time.deltaTime;
        if (flashTimer > 0f) return;

        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].material.color = originalColors[i];
            if (renderers[i].material.HasProperty("_EmissionColor"))
                renderers[i].material.SetColor("_EmissionColor", originalEmissions[i]);
        }
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // F1 = 지금 소환, F2 = 지금 약점 노출, F3 = 보스 체력 50%로 (75% 소환 건너뜀), F4 = 지금 돌진
    void DebugKeys()
    {
        if (Keyboard.current == null) return;
        bool canDebug = state == BossState.Chase || state == BossState.Telegraph ||
                        state == BossState.Attack || state == BossState.Weak;
        if (!canDebug) return;

        if (Keyboard.current.f1Key.wasPressedThisFrame) StartSummon();
        if (Keyboard.current.f2Key.wasPressedThisFrame && state != BossState.Weak) StartWeak();
        if (Keyboard.current.f4Key.wasPressedThisFrame && state == BossState.Chase) StartAttack(BossPattern.Charge);
        if (Keyboard.current.f3Key.wasPressedThisFrame && phase == 1)
        {
            summon1Done = true;
            health = Mathf.CeilToInt(MaxHealth * data.phase2Ratio);
            StartRoar();
        }
    }
#endif

    // 게임 중에 난이도를 바꾸면: 남은 체력 비율은 그대로 두고 최대 체력에 맞춤
    int lastMaxHealth;      // 지난번 최대 체력 (비율 계산용)
    void OnDifficultyChanged()
    {
        if (health <= 0) return;
        health = Mathf.Max(1, Mathf.RoundToInt(MaxHealth * (health / (float)lastMaxHealth)));
        lastMaxHealth = MaxHealth;
    }

    void OnDestroy()
    {
        GameSettings.DifficultyChanged -= OnDifficultyChanged;
    }
}
