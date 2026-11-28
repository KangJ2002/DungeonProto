using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// 게임 흐름: 진행 중 / 게임 오버 / 탈출 성공, 일시정지, 체크포인트(방 단위 다시 시작)
// - 방에 들어가면 그 방 번호를 기억 (CurrentRoom)
// - 죽으면 게임 오버 → 클릭: 씬을 다시 불러오고 "그 방 입구"에서 체력 가득으로 시작
//   (앞 방들은 이미 깬 것으로 처리, 그 방 몬스터는 처음 상태로 되살아남)
// - 탈출 성공 → 클릭: 처음(방 1)부터
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public enum GameState { Playing, GameOver, Escaped }
    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPaused { get; private set; }
    public int CurrentRoom { get; private set; } = 1;     // 지금 방 (1~3, 보스방 = 4)

    [Header("연결")]
    public PlayerHealth playerHealth;
    public PlayerController playerController;
    public PlayerAttack playerAttack;
    public GateDoor exitDoor;          // 보스를 잡으면 열릴 출구 문

    [Header("보스방 시작 위치 (보스방부터 다시 할 때)")]
    public Transform room4Spawn;

    [Header("설정")]
    public float deathDelay = 1f;     // 죽고 나서 게임 오버 화면까지 (쓰러지는 애니 시간)
    public float fallLimitY = -10f;   // 이보다 아래로 떨어지면 게임 오버
    public float clickDelay = 0.5f;   // 게임 오버 뒤 이 시간이 지나야 클릭을 받음

    // static = 씬을 다시 불러와도 값이 남음 → "다시 불러온 뒤 어느 방에서 시작할지" 전달용
    static int startRoom = 1;

    float endTime;                    // 게임 오버·탈출 화면이 뜬 시각
    float deathTime = -1f;            // 죽은 시각 (-1 = 아직 안 죽음)

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    // 모든 RoomManager의 Awake가 끝난 뒤 실행됨
    void Start()
    {
        int start = startRoom;
        startRoom = 1;                       // 다음 기본값은 언제나 방 1

        // 시작 방보다 앞의 방은 "이미 깸"
        foreach (RoomManager r in RoomManager.All)
            if (r.roomNumber < start) r.SkipAsCleared();

        if (start <= 1)
        {
            CurrentRoom = 1;
            RoomManager room1 = RoomManager.Get(1);
            if (room1 != null) room1.Enter();          // 방 1은 시작하자마자 "들어온 상태"
            return;
        }

        // 그 방 입구 앞(복도)에서 시작
        Transform spawn = start >= 4 ? room4Spawn : RoomManager.Get(start)?.spawnPoint;
        if (spawn != null) MovePlayer(spawn);
        CurrentRoom = start;
    }

    void Update()
    {
        if (State == GameState.Playing)
        {
            if (playerHealth.IsDead)
            {
                // 죽음 → 조작만 끄고 1초 쓰러지는 모습을 보여 준 뒤 게임 오버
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
                GameOver();
            }
            else
            {
                // 마우스가 안 잠겨 있으면 일시정지 (클릭하면 다시 잠금 → 계속)
                IsPaused = Cursor.lockState != CursorLockMode.Locked;
                Time.timeScale = IsPaused ? 0f : 1f;
                SetPlayerControl(!IsPaused);
            }
        }

        // 끝 화면에서 클릭: 게임 오버 = 이 방 처음부터, 탈출 = 처음부터
        if (State != GameState.Playing && Mouse.current.leftButton.wasPressedThisFrame &&
            Time.unscaledTime - endTime > clickDelay)
            GotoRoom(State == GameState.GameOver ? CurrentRoom : 1);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 개발용 키 (정식 빌드에서는 이 코드가 아예 빠짐): R = 이 방 처음부터, 2·3·4 = 그 방 입구로
        Keyboard k = Keyboard.current;
        if (k.rKey.wasPressedThisFrame) GotoRoom(CurrentRoom);
        if (k.digit2Key.wasPressedThisFrame || k.numpad2Key.wasPressedThisFrame) GotoRoom(2);
        if (k.digit3Key.wasPressedThisFrame || k.numpad3Key.wasPressedThisFrame) GotoRoom(3);
        if (k.digit4Key.wasPressedThisFrame || k.numpad4Key.wasPressedThisFrame) GotoRoom(4);
#endif
    }

    // RoomManager.Enter가 부름 (방 1~3)
    public void EnterRoom(int number)
    {
        CurrentRoom = number;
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

    // 그 방 입구부터 다시 (씬을 다시 불러오면 체력·몬스터·문이 모두 처음 상태)
    public void GotoRoom(int number)
    {
        startRoom = Mathf.Clamp(number, 1, 4);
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
