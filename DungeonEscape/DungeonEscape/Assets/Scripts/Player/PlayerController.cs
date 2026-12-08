using UnityEngine;

// 플레이어 이동 (숫자는 PlayerData 파일에서 읽음)
// - WASD: 바라보는 방향 기준으로 걷기
// - 스페이스: 점프 (땅에 있을 때만)
// - Shift: 순간이동 (벽 앞에서 멈춤, 공중에서도 가능)
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerLook))]
public class PlayerController : MonoBehaviour
{
    [Header("데이터")]
    public PlayerData data;                 // 숫자가 들어 있는 파일 (Assets/Data/PlayerData)

    [Header("연결")]
    public LayerMask environmentMask;       // 막히는 것 = 벽·기둥 (Environment 레이어)

    CharacterController controller;
    InputSystem_Actions actions;
    PlayerLook look;
    float velocityY;
    float teleportTimer;
    bool wasGrounded = true;    // 지난 프레임에 땅에 있었는지 (착지 소리용)
    float stepTimer;            // 다음 발소리까지
    Vector3 pushVelocity;       // 밀려나는 빠르기 (보스 돌진에 맞았을 때), 점점 0으로 줄어듦
    float pushSlowDown;         // 1초에 줄어드는 양

    public Vector3 HorizontalVelocity { get; private set; }
    public bool IsGrounded { get; private set; }
    public float TeleportCooldownLeft => teleportTimer;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        actions = new InputSystem_Actions();
        look = GetComponent<PlayerLook>();

        if (data == null)                                  // 칸을 비웠을 때 알아보기 쉽게
            Debug.LogError("PlayerController: Data 칸에 PlayerData를 넣어 주세요.");
    }

    void OnEnable()  { actions.Player.Enable(); }
    void OnDisable() { actions.Player.Disable(); }

    void Update()
    {
        // 1) 바라보는 좌우 각도로 앞·오른쪽 방향 만들기
        Quaternion yawRot = Quaternion.Euler(0f, look.Yaw, 0f);
        Vector3 forward = yawRot * Vector3.forward;
        Vector3 right   = yawRot * Vector3.right;

        // 2) WASD 입력을 이동 방향으로 바꾸기
        Vector2 input = actions.Player.Move.ReadValue<Vector2>();
        Vector3 move = forward * input.y + right * input.x;
        if (move.sqrMagnitude > 1f) move.Normalize();

        // 3) 순간이동 (쿨타임이 끝났을 때만)
        teleportTimer = Mathf.Max(0f, teleportTimer - Time.deltaTime);
        if (actions.Player.Teleport.WasPressedThisFrame() && teleportTimer <= 0f)
        {
            Vector3 dir = move.sqrMagnitude > 0.01f ? move.normalized : forward;
            Teleport(dir);
        }

        move *= data.moveSpeed;
        HorizontalVelocity = move;

        // 4) 점프와 중력
        if (controller.isGrounded && velocityY < 0f)
            velocityY = -2f;
        if (controller.isGrounded && actions.Player.Jump.WasPressedThisFrame())
        {
            velocityY = Mathf.Sqrt(2f * data.gravity * data.jumpHeight);
            AudioManager.Play(SoundId.Jump, transform.position);
        }
        velocityY -= data.gravity * Time.deltaTime;

        // 5) 실제로 움직이기 (밀려나는 중이면 그 빠르기도 더함)
        pushVelocity = Vector3.MoveTowards(pushVelocity, Vector3.zero, pushSlowDown * Time.deltaTime);
        controller.Move((move + pushVelocity + Vector3.up * velocityY) * Time.deltaTime);
        IsGrounded = controller.isGrounded;

        // 소리: 세게 떨어져 땅에 닿으면 착지 소리, 땅에서 움직이면 0.32초마다 발소리
        if (IsGrounded && !wasGrounded && velocityY < -6f) AudioManager.Play(SoundId.Land, transform.position);
        wasGrounded = IsGrounded;
        if (IsGrounded && move.sqrMagnitude > 1f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f) { stepTimer = 0.32f; AudioManager.Play(SoundId.Footstep, transform.position); }
        }
        else stepTimer = 0.1f;

        // 6) 몸은 좌우 각도만 따라 돎
        transform.rotation = yawRot;
    }

    // 밀려나기: direction 쪽으로 distance(m)만큼, time(초) 동안 점점 느려지며 밀림
    // 처음 빠르기 v로 시작해 일정하게 줄면 간 거리 = v × time ÷ 2 → v = 2 × distance ÷ time
    public void Push(Vector3 direction, float distance, float time)
    {
        direction.y = 0f;
        float speed = 2f * distance / time;
        pushVelocity = direction.normalized * speed;
        pushSlowDown = speed / time;
    }

    // 순간이동: 가려는 방향으로 "내 몸 모양(캡슐)"을 미리 쏴 보고,
    // 벽에 걸리면 그 바로 앞까지만 간다.
    void Teleport(Vector3 dir)
    {
        Vector3 start = transform.position;
        float radius = controller.radius;
        float height = controller.height;

        Vector3 bottom = start + Vector3.up * radius;
        Vector3 top    = start + Vector3.up * (height - radius);

        float distance = data.teleportDistance;
        if (Physics.CapsuleCast(bottom, top, radius - 0.02f, dir,
                                out RaycastHit hit, distance, environmentMask))
        {
            distance = Mathf.Max(0f, hit.distance - 0.05f);
        }

        controller.enabled = false;
        transform.position = start + dir * distance;
        controller.enabled = true;

        teleportTimer = data.teleportCooldown;
        AudioManager.Play(SoundId.Teleport, transform.position);

        SpawnFlash(start);
        SpawnFlash(transform.position);
    }

    void SpawnFlash(Vector3 feetPosition)
    {
        // 새로 만들지 않고 풀에서 꺼냄 (가슴 높이)
        PoolManager.Instance.teleportFlash.Get(feetPosition + Vector3.up * 0.9f, Quaternion.identity);
    }
}