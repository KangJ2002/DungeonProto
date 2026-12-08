using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 일시정지 메뉴 (ESC)
// - ESC: 메뉴 열기 / 닫기. 설정·종료 확인 창이 열려 있으면 한 단계 뒤로
// - 계속하기 / 설정 / 게임 종료("정말 종료할까요?" 확인)
// - 설정: 마우스 감도, 화면 밝기, 효과음·음악 크기, 언어 (바꾸면 바로 적용 + 자동 저장), 기본값으로, 뒤로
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

    Text languageValue;               // 언어 버튼의 글자 ("한국어" / "English")
    GameObject currentPanel;          // 지금 보이는 창 (닫히는 중인 창과 헷갈리지 않게 따로 기억)

    void Awake()
    {
        IsOpen = false;
        GameSettings.Load();
        BuildLanguageRow();               // 버튼 연결·딸깍 소리보다 먼저 만들어야 함께 연결됨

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
        // 모든 버튼: 누르면 딸깍 소리 + 마우스 올리면 커짐
        foreach (Button b in GetComponentsInChildren<Button>(true))
            b.onClick.AddListener(() => AudioManager.Play2D(SoundId.UIClick));
        MenuButtonFx.AddTo(GetComponentsInChildren<Button>(true));
        // 세 창: 부드럽게 열리고 닫힘
        foreach (GameObject panel in new[] { mainPanel, settingsPanel, confirmPanel })
            panel.AddComponent<PanelPop>();
        brightnessSlider.onValueChanged.AddListener(v => { GameSettings.SetBrightness(v); RefreshLabels(); });
        RefreshSliders();
        Loc.LocalizeScene();              // 메뉴 글자들을 지금 언어로 (씬 불러옴 알림이 늦거나 빠져도)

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
        else if (currentPanel == mainPanel) Resume();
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
        mainPanel.SetActive(false);         // 다른 창이 사라지는 모습이 보이지 않게 바로 끔
        confirmPanel.SetActive(false);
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

    // 세 창 중 하나만 보이게 (나머지는 작아지며 사라짐)
    void Show(GameObject panel)
    {
        currentPanel = panel;
        PanelPop.Show(mainPanel, panel == mainPanel);
        PanelPop.Show(settingsPanel, panel == settingsPanel);
        PanelPop.Show(confirmPanel, panel == confirmPanel);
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
        sensitivityValue.text = Loc.F("{0:0.0}배", GameSettings.Sensitivity);
        if (languageValue != null) languageValue.text = Loc.Current == Language.Korean ? "한국어" : "English";
        brightnessValue.text = GameSettings.Brightness >= 0f ? $"+{GameSettings.Brightness:0.0}" : $"{GameSettings.Brightness:0.0}";
        sfxValue.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100)}%";
        musicValue.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100)}%";
    }

    // 설정 창에 "언어  [한국어]" 줄을 코드로 추가 (씬을 다시 만들 필요 없음)
    // 모양은 기존 "음악" 줄(글자)과 "기본값으로" 버튼을 복사해서 맞춘다
    void BuildLanguageRow()
    {
        RectTransform musicRow = (RectTransform)musicSlider.transform.parent;

        // 1) 음악 줄을 복사 → 슬라이더와 값 글자는 지우고 이름 글자만 남김
        RectTransform row = (RectTransform)Instantiate(musicRow.gameObject, musicRow.parent).transform;
        row.name = "Language";
        row.anchoredPosition = musicRow.anchoredPosition + new Vector2(0f, -70f);
        Destroy(row.Find("Slider").gameObject);
        Destroy(row.Find("Value").gameObject);
        LocalizedText.Attach(row.Find("Label").GetComponent<Text>(), "언어");

        // 2) 버튼을 복사해서 슬라이더가 있던 자리에 둠. 누르면 한국어 ↔ English
        RectTransform sliderRt = (RectTransform)musicSlider.transform;
        RectTransform btn = (RectTransform)Instantiate(resetButton.gameObject, row).transform;
        btn.name = "LanguageButton";
        btn.anchoredPosition = sliderRt.anchoredPosition;
        btn.sizeDelta = new Vector2(sliderRt.sizeDelta.x, 50f);
        languageValue = btn.GetComponentInChildren<Text>(true);   // true = 숨겨진 창 안에서도 찾음
        LocalizedText copied = languageValue.GetComponent<LocalizedText>();
        if (copied != null) DestroyImmediate(copied);     // 복사된 "기본값으로" 번역은 필요 없음
        btn.GetComponent<Button>().onClick.AddListener(ToggleLanguage);

        // 3) 아래 버튼 두 개(기본값으로·뒤로)를 한 줄만큼 내림
        foreach (Button b in new[] { resetButton, backButton })
        {
            RectTransform rt = (RectTransform)b.transform;
            rt.anchoredPosition += new Vector2(0f, -25f);
        }
    }

    void ToggleLanguage()
    {
        Loc.Set(Loc.Current == Language.Korean ? Language.English : Language.Korean);   // 화면의 글자들이 바로 바뀜
        RefreshLabels();
    }
}
