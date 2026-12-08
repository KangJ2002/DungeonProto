using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 일시정지 메뉴 (ESC)
// - ESC: 메뉴 열기 / 닫기. 설정·종료 확인 창이 열려 있으면 한 단계 뒤로
// - 계속하기 / 설정 / 게임 종료("정말 종료할까요?" 확인)
// - 설정: 마우스 감도, 화면 밝기, 효과음·음악 크기, 언어, 난이도 (바꾸면 바로 적용 + 자동 저장), 기본값으로, 뒤로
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
    Text difficultyValue;             // 난이도 버튼의 글자 (쉬움 / 보통 / 어려움 / 매우 어려움)
    GameObject currentPanel;          // 지금 보이는 창 (닫히는 중인 창과 헷갈리지 않게 따로 기억)

    void Awake()
    {
        IsOpen = false;
        GameSettings.Load();
        BuildExtraRows();                 // 언어·난이도 줄 (버튼 연결·딸깍 소리보다 먼저 만들어야 함께 연결됨)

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

        if (UpgradeScreen.IsOpen) return;     // 강화 고르는 중에는 ESC 메뉴 안 열림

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
        if (difficultyValue != null) difficultyValue.text = GameSettings.DifficultyName(GameSettings.CurrentDifficulty);
        brightnessValue.text = GameSettings.Brightness >= 0f ? $"+{GameSettings.Brightness:0.0}" : $"{GameSettings.Brightness:0.0}";
        sfxValue.text = $"{Mathf.RoundToInt(GameSettings.SfxVolume * 100)}%";
        musicValue.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100)}%";
    }

    // 설정 창에 "언어  [한국어]", "난이도  [보통]" 두 줄을 코드로 추가 (씬을 다시 만들 필요 없음)
    // 창을 위아래로 늘리고, 원래 있던 제목·슬라이더 4줄은 위로, 아래 버튼 두 개는 아래로 옮겨 자리를 만든다
    void BuildExtraRows()
    {
        RectTransform panel = (RectTransform)settingsPanel.transform;
        RectTransform musicRow = (RectTransform)musicSlider.transform.parent;

        // 1) 창 높이 +80, 원래 있던 것(버튼 빼고)은 40 위로
        panel.sizeDelta += new Vector2(0f, 80f);
        foreach (RectTransform child in panel)
            if (child != resetButton.transform && child != backButton.transform)
                child.anchoredPosition += new Vector2(0f, 40f);

        // 2) 음악 줄 아래에 두 줄 (75 간격)
        languageValue = AddButtonRow("Language", "언어", musicRow.anchoredPosition.y - 75f, ToggleLanguage);
        difficultyValue = AddButtonRow("Difficulty", "난이도", musicRow.anchoredPosition.y - 150f, ToggleDifficulty);

        // 3) 기본값으로·뒤로 버튼은 난이도 줄 아래로
        foreach (Button b in new[] { resetButton, backButton })
        {
            RectTransform rt = (RectTransform)b.transform;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, musicRow.anchoredPosition.y - 230f);
        }
    }

    // "이름  [버튼]" 줄 하나: 음악 줄을 복사(이름 글자만 남김) + "기본값으로" 버튼을 복사해서 슬라이더 자리에 둠
    // 돌려주는 것 = 버튼의 글자 (RefreshLabels가 바꿔 씀)
    Text AddButtonRow(string name, string labelKorean, float y, UnityEngine.Events.UnityAction onClick)
    {
        RectTransform musicRow = (RectTransform)musicSlider.transform.parent;
        RectTransform row = (RectTransform)Instantiate(musicRow.gameObject, musicRow.parent).transform;
        row.name = name;
        row.anchoredPosition = new Vector2(musicRow.anchoredPosition.x, y);
        Destroy(row.Find("Slider").gameObject);
        Destroy(row.Find("Value").gameObject);
        LocalizedText.Attach(row.Find("Label").GetComponent<Text>(), labelKorean);

        RectTransform sliderRt = (RectTransform)musicSlider.transform;
        RectTransform btn = (RectTransform)Instantiate(resetButton.gameObject, row).transform;
        btn.name = name + "Button";
        btn.anchoredPosition = sliderRt.anchoredPosition;
        btn.sizeDelta = new Vector2(sliderRt.sizeDelta.x, 50f);
        Text value = btn.GetComponentInChildren<Text>(true);   // true = 숨겨진 창 안에서도 찾음
        LocalizedText copied = value.GetComponent<LocalizedText>();
        if (copied != null) DestroyImmediate(copied);           // 복사된 "기본값으로" 번역은 필요 없음
        btn.GetComponent<Button>().onClick.AddListener(onClick);
        return value;
    }

    // 누를 때마다 쉬움 → 보통 → 어려움 → 매우 어려움 → 쉬움
    void ToggleDifficulty()
    {
        GameSettings.SetDifficulty((Difficulty)(((int)GameSettings.CurrentDifficulty + 1) % 4));   // 지금 있는 몬스터·보스 체력도 바로 바뀜
        RefreshLabels();
    }

    void ToggleLanguage()
    {
        Loc.Set(Loc.Current == Language.Korean ? Language.English : Language.Korean);   // 화면의 글자들이 바로 바뀜
        RefreshLabels();
    }
}
