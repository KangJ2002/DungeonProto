using UnityEngine;

// 몬스터 상태 5가지 (Return = 너무 멀리 따라와서 제자리로 돌아가는 중)
public enum EnemyState { Idle, Chase, Attack, Dead, Return }

// 모든 몬스터의 공통 부분 (상태머신 뼈대, 체력, 맞으면 번쩍)
public abstract class EnemyBase : MonoBehaviour, IDamageable
{
    [Header("확인용 (보기만 하세요)")]
    [SerializeField] protected EnemyState state = EnemyState.Idle;
    [SerializeField] int health;

    [Header("제자리 (멀리 따라가지 않기)")]
    public float leashRange = 35f;           // 플레이어가 내 제자리에서 이만큼 멀어지면 포기하고 돌아감
                                             // (단, 한 번이라도 맞은 몬스터는 끝까지 쫓아옴)

    public int Health => health;
    public int MaxHealth { get; private set; }
    public bool IsAlive => health > 0;
    public EnemyState State => state;

    protected Transform player;

    // 길찾기 바닥 위에 있는지 확인용 (도깨비불처럼 없는 몬스터는 null)
    UnityEngine.AI.NavMeshAgent navAgent;
    bool navFixTried;
    Vector3 home;                            // 처음 놓인 자리 (돌아갈 곳)
    int baseMaxHealth;                       // 데이터에 적힌 체력 (난이도 배율을 곱하기 전)
    float areaMult = 1f;                     // 구역 배율 (뒤 구역일수록 튼튼함, RoomManager가 넣어 줌)
    bool provoked;                           // 한 번이라도 맞았으면 true → 제자리로 안 돌아가고 끝까지 쫓아옴

    // 맞으면 하얗게 번쩍
    Renderer[] renderers;
    Color[] originalColors;
    Color[] originalEmissions;               // 원래 스스로 빛나는 색
    float flashTimer;
    const float FlashTime = 0.1f;
    static readonly Color FlashEmission = new Color(0.6f, 0.6f, 0.6f);   // 번쩍일 때 빛 세기

    protected virtual void Awake()
    {
        player = GameObject.FindWithTag("Player").transform;
        navAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();
        home = transform.position;
        GameSettings.DifficultyChanged += OnDifficultyChanged;

        renderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[renderers.Length];
        originalEmissions = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material m = renderers[i].material;
            if (Tint != Color.white) m.color *= Tint;      // 종류마다 몸 색 (자폭 = 붉게, 강령술사 = 보라 ...)
            originalColors[i] = m.color;
            originalEmissions[i] = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        }
    }

    // 몸 색 (흰색 = 모델 색 그대로). 새 몬스터 종류가 바꿈
    protected virtual Color Tint => Color.white;

    // 몸에 작은 조명 달기 (종류 구별용)
    protected Light AddGlow(Color color, float intensity, float range, float height)
    {
        var go = new GameObject("Glow");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * height;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
        return l;
    }

    // 예고선·빛줄기용 선 재질 (플레이어 범위 폭발 원의 재질을 빌림)
    protected static Material LineMaterial()
    {
        if (UpgradeEffects.LineMaterial == null)
            UpgradeEffects.LineMaterial = new Material(Shader.Find("Sprites/Default"));
        return UpgradeEffects.LineMaterial;
    }

    // 체력 회복 (강령술사가 부름). 최대 체력을 넘지 않음
    public void Heal(int amount)
    {
        if (!IsAlive || amount <= 0) return;
        health = Mathf.Min(MaxHealth, health + amount);
    }

    protected void SetupHealth(int max)
    {
        baseMaxHealth = max;
        MaxHealth = ScaledMaxHealth();
        health = MaxHealth;
    }

    // 난이도에 따른 최대 체력 (GameSettings의 난이도 표). 난이도를 안 타게 하려면 물려받는 쪽에서 false로
    protected virtual bool ScalesWithDifficulty => true;
    int ScaledMaxHealth() =>
        Mathf.RoundToInt(baseMaxHealth * areaMult * (ScalesWithDifficulty ? GameSettings.EnemyHealthMult : 1f));

    // 구역 배율 넣기 (RoomManager.Awake). 체력이 아직 안 정해졌으면 기억만 해 둠
    public void SetAreaHealth(float mult)
    {
        areaMult = mult;
        if (baseMaxHealth <= 0) return;
        float ratio = health / (float)MaxHealth;
        MaxHealth = ScaledMaxHealth();
        health = Mathf.Max(1, Mathf.RoundToInt(MaxHealth * ratio));
    }

    // 게임 중에 난이도를 바꾸면: 남은 체력 비율은 그대로 두고 최대 체력만 바꿈
    void OnDifficultyChanged()
    {
        if (!IsAlive || MaxHealth <= 0) return;
        float ratio = health / (float)MaxHealth;
        MaxHealth = ScaledMaxHealth();
        health = Mathf.Max(1, Mathf.RoundToInt(MaxHealth * ratio));
    }

    protected virtual void OnDestroy()
    {
        GameSettings.DifficultyChanged -= OnDifficultyChanged;
    }

    protected virtual void Update()
    {
        // 길찾기 바닥 밖에 놓였으면 움직이지 않음 (매 프레임 오류가 쏟아지지 않게)
        if (!OnNavMeshOrFix()) { UpdateFlash(); return; }

        switch (state)
        {
            case EnemyState.Idle:   UpdateIdle();   break;
            case EnemyState.Chase:  UpdateChase();  break;
            case EnemyState.Attack: UpdateAttack(); break;
            case EnemyState.Dead:   UpdateDead();   break;
            case EnemyState.Return: UpdateReturn(); break;
        }
        CheckLeash();
        UpdateFlash();
    }

    // 플레이어가 내 제자리에서 너무 멀어지면 추격을 그만두고 돌아감 (길찾기를 쓰는 해골만)
    void CheckLeash()
    {
        if (navAgent == null || !navAgent.isOnNavMesh || provoked) return;
        if (state != EnemyState.Chase && state != EnemyState.Attack) return;
        if (FlatDistance(player.position, home) <= leashRange) return;

        state = EnemyState.Return;
        navAgent.isStopped = false;
        navAgent.SetDestination(home);
    }

    // 제자리로 걸어가는 중: 도착하면 대기, 플레이어가 내 구역으로 돌아오면 다시 추격
    void UpdateReturn()
    {
        if (FlatDistance(player.position, home) < leashRange * 0.7f)
        {
            state = EnemyState.Chase;
            return;
        }

        // 가는 방향을 봄
        Vector3 v = navAgent.desiredVelocity;
        v.y = 0f;
        if (v.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(v), 360f * Time.deltaTime);

        if (!navAgent.pathPending && navAgent.remainingDistance < 1f)
        {
            navAgent.ResetPath();
            state = EnemyState.Idle;
        }
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f; b.y = 0f;
        return Vector3.Distance(a, b);
    }

    // 길찾기 바닥 위에 있으면 true. 아니면 한 번만 가까운 바닥(4m 안)으로 옮겨 보고, 못 찾으면 로그를 남김
    bool OnNavMeshOrFix()
    {
        if (navAgent == null || !navAgent.enabled || navAgent.isOnNavMesh) return true;
        if (navFixTried) return false;
        navFixTried = true;

        var filter = new UnityEngine.AI.NavMeshQueryFilter { agentTypeID = navAgent.agentTypeID, areaMask = UnityEngine.AI.NavMesh.AllAreas };
        if (UnityEngine.AI.NavMesh.SamplePosition(transform.position, out UnityEngine.AI.NavMeshHit hit, 4f, filter))
        {
            navAgent.Warp(hit.position);
            Debug.LogWarning($"[길찾기] {name}: 바닥 밖이라 {Vector3.Distance(transform.position, hit.position):0.0}m 옆 바닥으로 옮김 ({hit.position})");
            return navAgent.isOnNavMesh;
        }
        Debug.LogWarning($"[길찾기] {name}: 근처에 길찾기 바닥이 없어 멈춤 ({transform.position})");
        return false;
    }

    protected abstract void UpdateIdle();
    protected abstract void UpdateChase();
    protected abstract void UpdateAttack();
    protected abstract void UpdateDead();
    protected abstract void OnDeath(DamageInfo info);

    // 맞았지만 살아 있을 때 (물려받는 스크립트가 필요하면 내용을 채움. 예: 움찔 애니)
    protected virtual void OnHit(DamageInfo info) { }

    // 맞으면 살짝 밀림 (길찾기를 쓰는 해골은 NavMeshAgent로, 도깨비불은 위치를 직접). 기본은 안 밀림
    protected virtual void Knockback(Vector3 direction) { }

    // 수평 방향으로 0.3m (밀림 거리)
    protected static Vector3 KnockbackStep(Vector3 direction)
    {
        direction.y = 0f;
        return direction.sqrMagnitude > 0.001f ? direction.normalized * 0.3f : Vector3.zero;
    }

    // 죽을 때 소리 (해골 = 뼈가 우르르, 도깨비불은 바꿈)
    protected virtual SoundId DeathSound => SoundId.BoneDeath;

    // 실제로 받을 피해 (방패병은 앞에서 온 파이어볼을 20%로 줄임). 0 이하면 아무 일도 없음
    protected virtual int ModifyDamage(DamageInfo info) { return info.amount; }

    public void TakeDamage(DamageInfo info)
    {
        if (!IsAlive) return;
        int amount = ModifyDamage(info);
        if (amount <= 0) return;

        health = Mathf.Max(0, health - amount);
        StartFlash();

        // 타격감: 피해 숫자·적중 표시·멈칫 (보스가 소환체를 한꺼번에 없앨 때의 큰 피해는 빼고)
        bool blocked = amount < info.amount;                       // 방패에 막혀 줄어듦
        if (info.amount < 9999)
            HitFeedback.Report(info.point, amount, health <= 0 ? HitKind.Kill : blocked ? HitKind.Blocked : HitKind.Normal,
                               !info.isFireball, info.quiet);
        if (health > 0 && !blocked && !info.quiet) Knockback(info.direction);      // 살짝 밀림
        if (health <= 0 || !info.quiet)
            AudioManager.Play(health > 0 ? SoundId.EnemyHurt : DeathSound, transform.position + Vector3.up);

        if (health <= 0)
        {
            state = EnemyState.Dead;
            OnDeath(info);
            return;
        }

        OnHit(info);

        // 맞으면 화나서 끝까지 쫓아옴 (멀리서 일방적으로 쏘지 못하게). 돌아가던 중이어도 다시 쫓아옴
        provoked = true;
        if (state == EnemyState.Idle || state == EnemyState.Return)
            state = EnemyState.Chase;
    }

    // 바로 플레이어를 쫓게 함 (보스가 소환했을 때)
    public void Alert()
    {
        if (state == EnemyState.Idle) state = EnemyState.Chase;
    }

    // 플레이어를 알아챌 수 있는지 (시작 화면 동안은 못 알아챔)
    protected bool CanDetect(float range)
    {
        return !TitleScreen.IsShowing && DistanceToPlayer() <= range;
    }

    protected float DistanceToPlayer()
    {
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.magnitude;
    }

    protected Vector3 DirectionToPlayer()
    {
        Vector3 d = player.position - transform.position;
        d.y = 0f;
        return d.sqrMagnitude > 0.0001f ? d.normalized : transform.forward;
    }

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
}