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

    // 플레이 기록 (에디터에서만, Logs/Editor.log에 [기록]으로 남김 → 밸런스 조정용)
    static float runStartTime = -1f;  // 방 1부터 시작한 시각 (실제 시간)
    static int deathCount;
    static float playTime;            // 실제로 플레이한 시간 (시작 화면·일시정지는 빼고)

    public static int Deaths => deathCount;
    public static float PlayTime => playTime;

    // 탈출 등급 (제안 기준): S = 8분 안 + 안 죽음, A = 12분 안 + 2번 이하, B = 18분 안 또는 5번 이하, 그 밖 C
    public static string Grade()
    {
        float min = playTime / 60f;
        if (min <= 8f && deathCount == 0) return "S";
        if (min <= 12f && deathCount <= 2) return "A";
        if (min <= 18f || deathCount <= 5) return "B";
        return "C";
    }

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
        if (start <= 1 || runStartTime < 0f)
        {
            runStartTime = Time.realtimeSinceStartup;   // 처음부터 시작하면 기록도 처음부터
            deathCount = 0;
            playTime = 0f;
        }
        Record($"시작 (방 {start})");
        AudioManager.PlayMusic(MusicId.Dungeon);       // 보스방에서 다시 시작해도 보스가 깨기 전엔 던전 음악
        ObjectiveUI.Create();                          // 목표 문구·방향 화살표·입장 카드 (코드로 만듦)
        UpgradeScreen.Create();                        // 강화 고르기 화면·가진 강화 목록 (코드로 만듦)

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
            if (TitleScreen.IsShowing)
            {
                // 시작 화면: 세상은 움직이되(횃불·카메라) 플레이어 조작은 끔
                IsPaused = false;
                Time.timeScale = 1f;
                SetPlayerControl(false);
            }
            else if (playerHealth.IsDead)
            {
                // 죽음 → 조작만 끄고 1초 쓰러지는 모습을 보여 준 뒤 게임 오버
                if (deathTime < 0f)
                {
                    Time.timeScale = 1f;               // 멈칫(히트스톱) 중에 죽어도 쓰러지는 모습은 보통 속도로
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
                IsPaused = Cursor.lockState != CursorLockMode.Locked && !PresentationShots.Running;   // 사진 찍는 중엔 마우스가 풀려도 계속
                // 일시정지면 0, 맞혔을 때 멈칫(히트스톱) 중이면 아주 느리게, 아니면 1
                bool hitStop = Time.unscaledTime < HitFeedback.HitStopUntil;
                Time.timeScale = IsPaused ? 0f : (hitStop ? HitFeedback.HitStopScale : 1f);
                SetPlayerControl(!IsPaused);
                if (!IsPaused) playTime += Time.unscaledDeltaTime;   // 실제 플레이한 시간만
            }
        }

        // 끝 화면에서 클릭: 게임 오버 = 이 방 처음부터, 탈출 = 처음부터
        if (State != GameState.Playing && Mouse.current.leftButton.wasPressedThisFrame &&
            Time.unscaledTime - endTime > clickDelay)
            GotoRoom(State == GameState.GameOver ? CurrentRoom : 1, State == GameState.Escaped);   // 탈출 뒤엔 시작 화면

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
        Record($"방 {number} 입장 (체력 {playerHealth.Current})");
    }

    // BossRoomTrigger가 부름
    public void EnterBossRoom()
    {
        CurrentRoom = 4;
        Record($"보스방 입장 (체력 {playerHealth.Current})");
        AudioManager.PlayMusic(MusicId.Boss);
    }

    // BossController가 죽을 때 부름
    public void OnBossDefeated()
    {
        exitDoor.Open();
        AudioManager.PlayMusic(MusicId.None);          // 보스가 쓰러지면 음악이 잦아듦
    }

    // EscapeTrigger가 부름
    public void Escape()
    {
        if (State != GameState.Playing) return;
        State = GameState.Escaped;
        Record($"탈출 성공! 총 죽은 횟수 {deathCount}");
        AudioManager.Play2D(SoundId.Escape);
        EndGame();
    }

    public void GameOver()
    {
        deathCount++;
        Record($"죽음 (방 {CurrentRoom}, {deathCount}번째)");
        AudioManager.Play2D(SoundId.GameOver);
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

    // 에디터에서만: "[기록] 03:25 방 2 입장" 처럼 처음부터 지난 시간과 함께 로그에 남김
    void Record(string what)
    {
#if UNITY_EDITOR
        float t = Time.realtimeSinceStartup - runStartTime;
        Debug.Log($"[기록] {(int)(t / 60):00}:{(int)(t % 60):00} {what}");
#endif
    }

    // 그 방 입구부터 다시 (씬을 다시 불러오면 체력·몬스터·문이 모두 처음 상태)
    public void GotoRoom(int number, bool showTitle = false)
    {
        if (ScreenFader.IsBusy) return;                 // 이미 전환 중이면 무시 (두 번 클릭)
        TitleScreen.ShowOnNextLoad = showTitle;
        if (showTitle) Upgrades.ResetRun();             // 시작 화면으로 = 새 판 → 강화도 처음부터 (죽어서 다시 할 때는 남음)
        startRoom = Mathf.Clamp(number, 1, 4);
        ScreenFader.LoadScene(SceneManager.GetActiveScene().name);   // 어두워진 뒤 다시 불러오고 밝아짐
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
