using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 일시정지 메뉴 (ESC)
// - ESC: 메뉴 열기 / 닫기. 설정·종료 확인 창이 열려 있으면 한 단계 뒤로
// - 계속하기 / 설정 / 게임 종료("정말 종료할까요?" 확인)
// - 설정: 마우스 감도, 화면 밝기, 효과음·음악 크기 (바꾸면 바로 적용 + 자동 저장), 기본값으로, 뒤로
// 메뉴가 열려 있는 동안 마우스가 풀리고, GameManager가 그걸 보고 세상을 멈춘다.
public class PauseMenu : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    System.Action settingsOnlyBack;   // 시작 화면에서 설정만 열었을 때 "뒤로" 누르면 할 일

    [Header("창")]
    public GameObject root;            // 메뉴 화면 전체 (어두운 배경). 이 스크립트는 그 바깥의 항상 켜진 오브젝트에 붙음
    public GameObject mainPanel;       // 계속하기 / 설정 / 게임 종료
    public GameObject settingsPanel;   // 설정
    public GameObject confirmPanel;    // 정말 종료할까요?

    [Header("버튼")]
    public Button resumeButton;
    public Button settingsButton;
    public Button quitButton;
    public Button resetButton;
    public Button backButton;
    public Button quitYesButton;
    public Button quitNoButton;

    [Header("설정")]
    public Slider sensitivitySlider;
    public Text sensitivityValue;
    public Slider brightnessSlider;
    public Text brightnessValue;
    public Slider sfxSlider;
    public Text sfxValue;
    public Slider musicSlider;
    public Text musicValue;

    [Header("연결")]
    public PlayerLook playerLook;
    public PlayerHealth playerHealth;

    void Awake()
    {
        IsOpen = false;
        GameSettings.Load();

        resumeButton.onClick.AddListener(Resume);
        settingsButton.onClick.AddListener(() => Show(settingsPanel));
        quitButton.onClick.AddListener(() => Show(confirmPanel));
        backButton.onClick.AddListener(Back);
        quitNoButton.onClick.AddListener(() => Show(mainPanel));
        quitYesButton.onClick.AddListener(QuitGame);
        resetButton.onClick.AddListener(() => { GameSettings.ResetToDefault(); RefreshSliders(); });

        sensitivitySlider.minValue = GameSettings.MinSensitivity;
        sensitivitySlider.maxValue = GameSettings.MaxSensitivity;
        brightnessSlider.minValue = GameSettings.MinBrightness;
        brightnessSlider.maxValue = GameSettings.MaxBrightness;
        sensitivitySlider.onValueChanged.AddListener(v => { GameSettings.SetSensitivity(v); RefreshLabels(); });
        sfxSlider.minValue = 0f; sfxSlider.maxValue = 1f;
        musicSlider.minValue = 0f; musicSlider.maxValue = 1f;
        sfxSlider.onValueChanged.AddListener(v => { GameSettings.SetSfxVolume(v); RefreshLabels(); });
        musicSlider.onValueChanged.AddListener(v => { GameSettings.SetMusicVolume(v); RefreshLabels(); });
        // 모든 버튼: 누르면 딸깍 소리
        foreach (Button b in GetComponentsInChildren<Button>(true))
            b.onClick.AddListener(() => AudioManager.Play2D(SoundId.UIClick));
        brightnessSlider.onValueChanged.AddListener(v => { GameSettings.SetBrightness(v); RefreshLabels(); });
        RefreshSliders();

        root.SetActive(false);
    }

    void Update()
    {
        // 시작 화면에서는 ESC로 메뉴를 열지 않음 (설정만 열려 있으면 ESC = 뒤로)
        if (TitleScreen.IsShowing)
        {
            if (settingsOnlyBack != null && Keyboard.current.escapeKey.wasPressedThisFrame) Back();
            return;
        }

        GameManager gm = GameManager.Instance;
        if (gm.State != GameManager.GameState.Playing || playerHealth.IsDead) return;   // 게임 오버·탈출 중엔 안 열림
        if (!Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (!IsOpen) Open();
        else if (mainPanel.activeSelf) Resume();
        else Show(mainPanel);                 // 설정·확인 창에서는 한 단계 뒤로
    }

    void Open()
    {
        IsOpen = true;
        AudioManager.Play2D(SoundId.UIClick);
        root.SetActive(true);
        Show(mainPanel);
        RefreshSliders();
        playerLook.SetLocked(false);          // 마우스 풀기 → GameManager가 일시정지
    }

    public void Resume()
    {
        IsOpen = false;
        root.SetActive(false);
        playerLook.SetLocked(true);           // 마우스 다시 잠그기 → 게임 계속
    }

    // 시작 화면에서 설정창만 열기 (뒤로 → onBack)
    public void OpenSettingsOnly(System.Action onBack)
    {
        settingsOnlyBack = onBack;
        IsOpen = true;
        root.SetActive(true);
        Show(settingsPanel);
        RefreshSliders();
    }

    // 설정창의 "뒤로": 시작 화면에서 왔으면 메뉴를 닫고 돌려보냄, 아니면 일시정지 메뉴로
    void Back()
    {
        if (settingsOnlyBack != null)
        {
            System.Action cb = settingsOnlyBack;
            settingsOnlyBack = null;
            IsOpen = false;
            root.SetActive(false);
            cb();
            return;
        }
        Show(mainPanel);
    }

    // 세 창 중 하나만 보이게
    void Show(GameObject panel)
    {
        mainPanel.SetActive(panel == mainPanel);
        settingsPanel.SetActive(panel == settingsPanel);
        confirmPanel.SetActive(panel == confirmPanel);
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // 에디터에서는 Play 멈춤
#else
        Application.Quit();
#endif
    }

    // 저장된 값으로 슬라이더 맞추기 (값이 바뀌어도 다시 저장하지 않게 WithoutNotify)
    void RefreshSliders()
    {
        sensitivitySlider.SetValueWithoutNotify(GameSettings.Sensitivity);
        brightnessSlider.SetValueWithoutNotify(GameSettings.Brightness);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
        RefreshLabels();
    }

    void RefreshLabels()
    {
        sensitivityValue.text = $"{GameSettings.Sensitivity:0.0}배";
        brightnessValue.text = GameSettings.Brightness >= 0f ? $"+{GameSettings.Brightness:0.0}" : $"{GameSettings.Brightness:0.0}";
        sfxValue.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100)}%";
        musicValue.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100)}%";
    }
}
