using System.Collections.Generic;
using UnityEngine;

// 플레이어 공격 (Animation Event로 발사)
// [파이어볼] 좌클릭 → 휘두르기 시작(공격 애니) → 애니의 FireStaff 이벤트 순간 발사 → 0.4초에 끝
//   - 연사 없음, 끝나기 0.15초 전부터의 클릭은 예약
//   - 안전장치: 이벤트가 안 오면(애니가 끊김 등) 끝날 때라도 발사
// [범위 폭발] 우클릭을 누르는 동안 바닥에 원 → 떼면 폭발
[RequireComponent(typeof(PlayerLook))]
public class PlayerAttack : MonoBehaviour
{
    [Header("데이터")]
    public FireballData fireData;
    public AoeData aoeData;

    [Header("연결")]
    public Transform staffTip;
    public Transform cameraTarget;
    public AoeIndicator aoeIndicator;
    public LayerMask aimMask;
    public LayerMask environmentMask;
    public LayerMask enemyMask;

    InputSystem_Actions actions;
    PlayerLook look;
    Camera mainCam;

    bool swinging, fired, queued;
    float swingTimer;

    int volleysLeft;          // 연발: 아직 남은 발 수
    float volleyTimer;        // 연발: 다음 발까지 남은 시간

    bool aoeAiming;
    float aoeTimer;
    Vector3 aoeTarget;

    public bool IsSwinging => swinging;
    public float FireCooldown => fireData.cooldown * Upgrades.CooldownMult;   // 강화 "빠른 손"이면 짧아짐
    public float FireCooldownLeft => swinging ? FireCooldown - swingTimer : 0f;
    public float AoeCooldownLeft => aoeTimer;

    // "휘두르기 시작" 소식 → PlayerAnimator가 공격 애니를 튼다
    public event System.Action SwingStarted;

    void Awake()
    {
        actions = new InputSystem_Actions();
        look = GetComponent<PlayerLook>();
        mainCam = Camera.main;
        if (aoeIndicator != null && aoeIndicator.ring != null)
            UpgradeEffects.LineMaterial = aoeIndicator.ring.sharedMaterial;   // 번개·불바다 선에 빌려 씀
    }

    void OnEnable()  { actions.Player.Enable(); }
    void OnDisable() { actions.Player.Disable(); }

    void Update()
    {
        aoeTimer = Mathf.Max(0f, aoeTimer - Time.deltaTime);

        if (look.CanAct)
        {
            if (actions.Player.Attack.WasPressedThisFrame())
                OnAttackPressed();
            if (actions.Player.AreaBlast.WasPressedThisFrame())
                aoeAiming = true;
        }

        if (aoeAiming && actions.Player.AreaBlast.WasReleasedThisFrame())
            OnAreaBlastReleased();

        if (aoeAiming && Cursor.lockState != CursorLockMode.Locked)
            CancelAoe();

        UpdateAoeAiming();
        UpdateSwing();
        UpdateVolleys();
    }

    // 강화 "연발": 첫 발 뒤 0.12초마다 한 발씩 더 (그때의 조준 방향으로)
    void UpdateVolleys()
    {
        if (volleysLeft <= 0) return;
        volleyTimer -= Time.deltaTime;
        if (volleyTimer > 0f) return;
        volleysLeft--;
        volleyTimer += Upgrades.MultiShotGap;
        FireVolley(Upgrades.MultiShotDamage);
    }

    // ───────── 파이어볼 ─────────

    void OnAttackPressed()
    {
        if (aoeAiming) { CancelAoe(); return; }

        if (!swinging) { StartSwing(); return; }

        float timeLeft = FireCooldown - swingTimer;
        if (timeLeft <= fireData.reserveWindow)
            queued = true;
    }

    void UpdateSwing()
    {
        if (!swinging) return;
        swingTimer += Time.deltaTime;

        // 시간으로 발사하던 줄을 지움 → 이제 애니메이션의 FireStaff 이벤트가 OnFireEvent를 부름

        if (swingTimer >= FireCooldown)
        {
            if (!fired) OnFireEvent();       // 안전장치: 이벤트가 안 왔으면 여기서라도 발사
            swinging = false;
            if (queued && !aoeAiming) StartSwing();
        }
    }

    void StartSwing()
    {
        swinging = true;
        fired = false;
        queued = false;
        swingTimer = 0f;
        SwingStarted?.Invoke();              // 공격 애니 시작
    }

    // AnimationEventRelay가 부름 (애니메이션에서 지팡이를 내미는 순간)
    public void OnFireEvent()
    {
        if (!swinging || fired) return;      // 한 번 휘두르기에 한 발만
        fired = true;
        FireFireball();
    }

    void FireFireball()
    {
        FireVolley(1f);
        volleysLeft = Upgrades.ExtraShots;          // 연발 강화가 없으면 0
        volleyTimer = Upgrades.MultiShotGap;
    }

    // 한 번 쏘기 (갈래 강화면 여러 갈래). damageScale = 연발의 두 번째 발부터 줄어든 비율
    void FireVolley(float damageScale)
    {
        Vector3 origin = staffTip.position;
        if (Physics.CheckSphere(origin, 0.05f, environmentMask))
            origin = transform.position + Vector3.up * 1.2f;

        Vector3 dir = ComputeAimPoint() - origin;
        // 몬스터와 딱 붙었을 때: 조준점이 지팡이 끝보다 가깝거나 옆·뒤에 생겨서 엉뚱한 방향이 됨
        // → 그럴 땐 화면 정면 방향으로 쏜다
        Vector3 camForward = mainCam.transform.forward;
        if (dir.magnitude < 1.5f || Vector3.Dot(dir.normalized, camForward) < 0.5f)
            dir = camForward;
        dir.Normalize();

        AudioManager.Play(SoundId.FireballCast, origin);
        int damage = Mathf.CeilToInt(fireData.damage * Upgrades.DamageMult * damageScale);
        LaunchBall(origin, dir, damage);              // 가운데 (조준한 곳)

        // 강화 "갈래": 옆 파이어볼을 양쪽 55°(합쳐 110°) 안에 고르게 폄. 가운데는 조준한 곳 그대로
        //   한쪽 자리 수 = 옆 파이어볼 수의 절반(올림), 칸 = 55° ÷ 자리 수. 남는 1발은 오른쪽
        //   2갈래: 오른쪽 55° / 3갈래: ±55° / 4갈래: 오른쪽 27.5·55, 왼쪽 27.5 / 5갈래: ±27.5·±55
        //   6갈래: 오른쪽 18.3·36.7·55, 왼쪽 18.3·36.7
        if (Upgrades.Has(UpgradeId.Spread))
        {
            int sideDamage = Mathf.CeilToInt(damage * Upgrades.SpreadDamage);
            int sides = Upgrades.SpreadBalls - 1;
            int perSide = (sides + 1) / 2;
            float step = Upgrades.SpreadHalfAngle / perSide;
            for (int i = 0; i < sides; i++)
            {
                float angle = (i % 2 == 0 ? 1f : -1f) * step * (i / 2 + 1);
                LaunchBall(origin, Quaternion.AngleAxis(angle, Vector3.up) * dir, sideDamage);
            }
        }
    }

    // 파이어볼 한 발 + 가진 강화 켜기
    void LaunchBall(Vector3 origin, Vector3 dir, int damage)
    {
        PoolManager pools = PoolManager.Instance;
        GameObject ball = pools.fireball.Get(origin, Quaternion.LookRotation(dir));
        Projectile p = ball.GetComponent<Projectile>();
        p.Launch(dir, fireData.speed, damage, fireData.range, pools.fireballHit);
        p.SetUpgrades(Upgrades.PierceCount,
                      Upgrades.Has(UpgradeId.Burn), Upgrades.Has(UpgradeId.Explode), Upgrades.Has(UpgradeId.Chain),
                      Upgrades.Has(UpgradeId.Homing));
    }

    // ───────── 범위 폭발 ─────────

    void UpdateAoeAiming()
    {
        if (!aoeAiming)
        {
            aoeIndicator.Hide();
            return;
        }
        aoeTarget = ComputeAoeTarget();
        aoeIndicator.Show(aoeTarget, aoeData.radius, aoeTimer <= 0f);
    }

    void OnAreaBlastReleased()
    {
        aoeAiming = false;
        aoeIndicator.Hide();
        if (aoeTimer <= 0f)
            ExplodeAoe(aoeTarget);
    }

    void CancelAoe()
    {
        aoeAiming = false;
        aoeIndicator.Hide();
    }

    Vector3 ComputeAoeTarget()
    {
        Vector3 me = transform.position;
        Vector3 aim = ComputeAimPoint();

        Vector3 flat = new Vector3(aim.x - me.x, 0f, aim.z - me.z);
        if (flat.magnitude > aoeData.maxDistance)
            flat = flat.normalized * aoeData.maxDistance;

        if (flat.magnitude > 0.1f)
            flat -= flat.normalized * 0.1f;

        Vector3 p = me + flat;

        for (int i = 0; i < 30; i++)
        {
            Vector3 from = new Vector3(p.x, me.y + 2f, p.z);
            if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, 10f,
                                environmentMask, QueryTriggerInteraction.Ignore))
                return hit.point;
            p = Vector3.MoveTowards(p, me, 1f);
        }
        return me;
    }

    void ExplodeAoe(Vector3 center)
    {
        Collider[] hits = Physics.OverlapCapsule(center, center + Vector3.up * aoeData.maxHeight,
                                                 aoeData.radius, enemyMask, QueryTriggerInteraction.Ignore);

        HashSet<IDamageable> done = new HashSet<IDamageable>();

        foreach (Collider col in hits)
        {
            if (col.bounds.min.y > center.y + aoeData.maxHeight) continue;

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null || !done.Add(target)) continue;

            Vector3 dir = col.bounds.center - center;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.up;

            target.TakeDamage(new DamageInfo
            {
                amount = Mathf.CeilToInt(aoeData.damage * Upgrades.DamageMult),
                point = col.bounds.center,
                direction = dir,
                isFireball = false
            });
        }

        aoeTimer = aoeData.cooldown;
        AudioManager.Play(SoundId.AoeBlast, center);
        GameObject fx = PoolManager.Instance.aoeBlast.Get(center + Vector3.up * 1f, Quaternion.identity);
        fx.transform.localScale = Vector3.one;      // "터지는 파이어볼"이 작게 줄여 쓴 것일 수 있어서 원래 크기로

        // 강화 "불바다": 폭발 자리에 불이 남음
        if (Upgrades.Has(UpgradeId.FireField))
            FireField.Spawn(center, aoeData.radius, aoeData.maxHeight);
    }

    // ───────── 조준 (공용) ─────────

    Vector3 ComputeAimPoint()
    {
        Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        float skip = Vector3.Dot(cameraTarget.position - ray.origin, ray.direction);
        ray.origin += ray.direction * Mathf.Max(0f, skip);

        if (Physics.Raycast(ray, out RaycastHit hit, fireData.range, aimMask, QueryTriggerInteraction.Ignore))
            return hit.point;
        return ray.origin + ray.direction * fireData.range;
    }
}