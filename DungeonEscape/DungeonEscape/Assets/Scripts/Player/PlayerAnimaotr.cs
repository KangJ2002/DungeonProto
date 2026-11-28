using UnityEngine;

// 플레이어 애니메이션에 값을 넣어 주는 스크립트 (플레이어 루트에 붙임)
// - MoveX, MoveY : 몸 기준 이동 방향 → 2D Blend Tree가 앞·뒤·옆걸음을 섞음
// - IsGrounded   : 0.1초 넘게 공중이면 false → 공중 애니
// - Attack       : 휘두르기 시작 (상체 레이어)
// - Hit          : 맞았을 때 상체만 움찔 (공격 중이면 생략)
// - Dead         : 죽으면 쓰러짐, 상체 레이어 끔
public class PlayerAnimator : MonoBehaviour
{
    [Header("연결")]
    public Animator animator;            // 자식 모델(Mage)의 Animator
    public PlayerController controller;
    public PlayerHealth health;
    public PlayerAttack attack;

    [Header("설정")]
    public float airDelay = 0.1f;        // 이만큼 공중에 있어야 공중 애니 (작은 턱에서 깜빡이지 않게)
    public float moveDamp = 0.1f;        // MoveX·Y가 0.1초 동안 부드럽게 바뀜

    float airTime;
    bool dead;

    // 소식 등록 / 해제
    void OnEnable()
    {
        health.Damaged += OnDamaged;
        attack.SwingStarted += OnSwingStarted;
    }

    void OnDisable()
    {
        health.Damaged -= OnDamaged;
        attack.SwingStarted -= OnSwingStarted;
    }

    void Update()
    {
        if (dead) return;

        // 죽음: 한 번만
        if (health.IsDead)
        {
            dead = true;
            animator.SetBool("Dead", true);
            animator.SetLayerWeight(1, 0f);   // 상체 레이어(1번)를 꺼서 쓰러지는 동작이 온몸에 보이게
            return;
        }

        // 월드 기준 이동 속도 → 몸 기준으로: 앞이면 (0, 1), 오른쪽이면 (1, 0), 뒤면 (0, -1)
        Vector3 local = transform.InverseTransformDirection(controller.HorizontalVelocity) / controller.data.moveSpeed;
        animator.SetFloat("MoveX", local.x, moveDamp, Time.deltaTime);
        animator.SetFloat("MoveY", local.z, moveDamp, Time.deltaTime);

        // 공중에 있던 시간 재기
        airTime = controller.IsGrounded ? 0f : airTime + Time.deltaTime;
        animator.SetBool("IsGrounded", airTime < airDelay);
    }

    void OnSwingStarted()
    {
        animator.SetTrigger("Attack");
    }

    void OnDamaged()
    {
        if (attack.IsSwinging || health.IsDead) return;   // 공격 동작이 우선, 죽었으면 쓰러짐이 우선
        animator.SetTrigger("Hit");
    }
}