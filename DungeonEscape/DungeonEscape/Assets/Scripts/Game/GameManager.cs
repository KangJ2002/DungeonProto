using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 게임 흐름: 진행 중 / 게임 오버 / 탈출 성공, 일시정지, 다시 시작
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public enum GameState { Playing, GameOver, Escaped }
    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPaused { get; private set; }
    public int CurrentRoom { get; private set; } = 1;

    [Header("연결")]
    public PlayerHealth playerHealth;
    public PlayerController playerController;
    public PlayerAttack playerAttack;
    public GateDoor exitDoor;          // 보스를 잡으면 열릴 출구 문

    [Header("보스방 바로 가기 (개발용 4 키, 보스방에서 R)")]
    public Transform room4Spawn;
    public GameObject room1Enemies;

    [Header("설정")]
    public float deathDelay = 1f;     // ★ 17: 죽고 나서 게임 오버 화면까지 (쓰러지는 애니 시간)
    public float fallLimitY = -10f;   // 이보다 아래로 떨어지면 게임 오버
    public float clickDelay = 0.5f;   // 게임 오버 뒤 이 시간이 지나야 클릭을 받음

    // static = 씬을 다시 불러와도 값이 남음 → "다시 불러온 뒤 어느 방에서 시작할지" 전달용
    static int startRoom = 1;

    float endTime;                    // 게임 오버·탈출 화면이 뜬 시각
    float deathTime = -1f;            // ★ 17: 죽은 시각 (-1 = 아직 안 죽음)

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (startRoom == 4)
        {
            room1Enemies.SetActive(false);
            MovePlayer(room4Spawn);
            CurrentRoom = 4;
        }
        startRoom = 1;
    }

    void Update()
    {
        if (State == GameState.Playing)
        {
            if (playerHealth.IsDead)
            {
                // ★ 17: 죽음 → 조작만 끄고 1초 쓰러지는 모습을 보여 준 뒤 게임 오버
                if (deathTime < 0f)
                {
                    deathTime = Time.time;
                    SetPlayerControl(false);
                }
                if (Time.time - deathTime >= deathDelay)
                    GameOver();
            }
            else if (playerController.transform.position.y < fallLimitY)
            {
                GameOver();                    // 떨어지면 바로
            }
            else
            {
                // 마우스가 안 잠겨 있으면 일시정지 (클릭하면 다시 잠금 → 계속)
                IsPaused = Cursor.lockState != CursorLockMode.Locked;
                Time.timeScale = IsPaused ? 0f : 1f;
                SetPlayerControl(!IsPaused);
            }
        }

        // 1 키: 언제든 처음부터
        if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame)
            GotoStart();

        // 게임 오버·탈출 화면에서 클릭: 처음부터
        if (State != GameState.Playing && Mouse.current.leftButton.wasPressedThisFrame &&
            Time.unscaledTime - endTime > clickDelay)
            GotoStart();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 개발용 키 (정식 빌드에서는 이 코드가 아예 빠짐)
        if (Keyboard.current.rKey.wasPressedThisFrame)                 // R: 지금 방 처음부터
        {
            startRoom = CurrentRoom;
            Reload();
        }
        if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame)
        {
            startRoom = 4;                                             // 4: 보스방 입구로
            Reload();
        }
#endif
    }

    // BossRoomTrigger가 부름
    public void EnterBossRoom()
    {
        CurrentRoom = 4;
    }

    // BossController가 죽을 때 부름
    public void OnBossDefeated()
    {
        exitDoor.Open();
    }

    // EscapeTrigger가 부름
    public void Escape()
    {
        if (State != GameState.Playing) return;
        State = GameState.Escaped;
        EndGame();
    }

    public void GameOver()
    {
        State = GameState.GameOver;
        EndGame();
    }

    // 게임 오버·탈출 공통: 세상 멈춤, 조작 끔
    void EndGame()
    {
        endTime = Time.unscaledTime;
        IsPaused = false;
        Time.timeScale = 0f;
        SetPlayerControl(false);
    }

    void SetPlayerControl(bool on)
    {
        playerController.enabled = on;
        playerAttack.enabled = on;
    }

    // 처음부터 = 방 1부터
    public void GotoStart()
    {
        startRoom = 1;
        Reload();
    }

    // 씬을 다시 불러오면 체력·몬스터·문이 모두 처음 상태
    void Reload()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    // 플레이어 순간 옮기기 (CharacterController는 잠깐 꺼야 위치를 바꿀 수 있음)
    void MovePlayer(Transform spot)
    {
        CharacterController cc = playerController.GetComponent<CharacterController>();
        cc.enabled = false;
        playerController.transform.SetPositionAndRotation(spot.position, spot.rotation);
        cc.enabled = true;
    }
}