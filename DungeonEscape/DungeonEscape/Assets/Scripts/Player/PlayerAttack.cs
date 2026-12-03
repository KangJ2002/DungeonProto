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

    bool aoeAiming;
    float aoeTimer;
    Vector3 aoeTarget;

    public bool IsSwinging => swinging;
    public float FireCooldownLeft => swinging ? fireData.cooldown - swingTimer : 0f;
    public float AoeCooldownLeft => aoeTimer;

    // "휘두르기 시작" 소식 → PlayerAnimator가 공격 애니를 튼다
    public event System.Action SwingStarted;

    void Awake()
    {
        actions = new InputSystem_Actions();
        look = GetComponent<PlayerLook>();
        mainCam = Camera.main;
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
    }

    // ───────── 파이어볼 ─────────

    void OnAttackPressed()
    {
        if (aoeAiming) { CancelAoe(); return; }

        if (!swinging) { StartSwing(); return; }

        float timeLeft = fireData.cooldown - swingTimer;
        if (timeLeft <= fireData.reserveWindow)
            queued = true;
    }

    void UpdateSwing()
    {
        if (!swinging) return;
        swingTimer += Time.deltaTime;

        // 시간으로 발사하던 줄을 지움 → 이제 애니메이션의 FireStaff 이벤트가 OnFireEvent를 부름

        if (swingTimer >= fireData.cooldown)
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

        PoolManager pools = PoolManager.Instance;
        GameObject ball = pools.fireball.Get(origin, Quaternion.LookRotation(dir));
        AudioManager.Play(SoundId.FireballCast, origin);
        ball.GetComponent<Projectile>().Launch(dir, fireData.speed, fireData.damage, fireData.range,
                                               pools.fireballHit);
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
                amount = aoeData.damage,
                point = col.bounds.center,
                direction = dir,
                isFireball = false
            });
        }

        aoeTimer = aoeData.cooldown;
        AudioManager.Play(SoundId.AoeBlast, center);
        PoolManager.Instance.aoeBlast.Get(center + Vector3.up * 1f, Quaternion.identity);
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