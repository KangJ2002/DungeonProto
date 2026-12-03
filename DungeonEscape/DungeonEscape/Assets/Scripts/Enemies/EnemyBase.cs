using UnityEngine;

// 몬스터 상태 4가지
public enum EnemyState { Idle, Chase, Attack, Dead }

// 모든 몬스터의 공통 부분 (상태머신 뼈대, 체력, 맞으면 번쩍)
public abstract class EnemyBase : MonoBehaviour, IDamageable
{
    [Header("확인용 (보기만 하세요)")]
    [SerializeField] protected EnemyState state = EnemyState.Idle;
    [SerializeField] int health;

    public int Health => health;
    public int MaxHealth { get; private set; }
    public bool IsAlive => health > 0;
    public EnemyState State => state;

    protected Transform player;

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

        renderers = GetComponentsInChildren<Renderer>();
        originalColors = new Color[renderers.Length];
        originalEmissions = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material m = renderers[i].material;
            originalColors[i] = m.color;
            originalEmissions[i] = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
        }
    }

    protected void SetupHealth(int max)
    {
        MaxHealth = max;
        health = max;
    }

    protected virtual void Update()
    {
        switch (state)
        {
            case EnemyState.Idle:   UpdateIdle();   break;
            case EnemyState.Chase:  UpdateChase();  break;
            case EnemyState.Attack: UpdateAttack(); break;
            case EnemyState.Dead:   UpdateDead();   break;
        }
        UpdateFlash();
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
                               !info.isFireball);
        if (health > 0 && !blocked) Knockback(info.direction);      // 살짝 밀림
        AudioManager.Play(health > 0 ? SoundId.EnemyHurt : DeathSound, transform.position + Vector3.up);

        if (health <= 0)
        {
            state = EnemyState.Dead;
            if (info.amount < 9999) GameManager.CountKill();   // 보스가 소환체를 없앤 것은 안 셈
            OnDeath(info);
            return;
        }

        OnHit(info);

        if (state == EnemyState.Idle)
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