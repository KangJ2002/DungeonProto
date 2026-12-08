using UnityEngine;
using UnityEngine.UI;

// 시작 화면 (게임을 켤 때 + 탈출 성공 뒤)
// - 같은 씬 위에 겹쳐 띄움: 뒤에서는 TitleCam이 방 1을 천천히 둘러봄
// - 시작: 난이도 버튼 4개(+뒤로)가 나옴 → 고르면 둘러보던 카메라를 끄고 Cinemachine이 플레이어 카메라로 넘어감 → 게임
// - 게임 방법: 조작법 + 규칙 창 / 설정: 일시정지 메뉴의 설정창을 그대로 빌려 씀 / 종료: 게임 끄기
// - 보이는 동안: 플레이어 조작 끔, 몬스터는 플레이어를 알아채지 않음, HUD 숨김, 마우스 보임
public class TitleScreen : MonoBehaviour
{
    // 지금 시작 화면이 떠 있는지 (몬스터·GameManager·PlayerLook이 봄)
    public static bool IsShowing { get; private set; }

    // 다음에 씬을 불러올 때 시작 화면을 띄울지 (처음 켤 때 true, 방 다시 시작은 false, 탈출 뒤 true)
    public static bool ShowOnNextLoad = true;

    // 에디터에서 Play를 다시 누를 때마다 처음 켠 것처럼 (도메인 다시 불러오기를 꺼 둔 설정 대비)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { ShowOnNextLoad = true; IsShowing = false; }

    [Header("화면")]
    public GameObject root;            // 로고 + 버튼 화면
    public Image logo;                 // 게임 로고 그림 (언어에 따라 바뀜)
    public Sprite logoKorean;
    public Sprite logoEnglish;
    public GameObject[] hideWhileShowing;   // 시작 화면 동안 숨길 HUD (체력바, 쿨타임, 조준점 등)

    [Header("버튼")]
    public Button startButton;
    public Button howToButton;
    public Button howToBackButton;
    public GameObject howToPanel;      // 게임 방법 창
    public Button settingsButton;
    public Button quitButton;

    [Header("연결")]
    public GameObject titleCamera;     // 둘러보는 Cinemachine 카메라 (끄면 플레이어 카메라로 넘어감)
    public PlayerLook playerLook;
    public PauseMenu pauseMenu;

    readonly System.Collections.Generic.List<Button> difficultyButtons = new System.Collections.Generic.List<Button>();   // 쉬움~매우 어려움 + 뒤로

    void Awake()
    {
        // 일시정지 메뉴를 다시 만들어 연결이 끊겼어도 찾아서 씀
        if (pauseMenu == null) pauseMenu = FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);

        BuildDifficultyButtons();                                  // 버튼 효과(MenuButtonFx)를 붙이기 전에 복사해야 깔끔함
        startButton.onClick.AddListener(() => ShowDifficulty(true));
        settingsButton.onClick.AddListener(() =>
        {
            root.SetActive(false);
            pauseMenu.OpenSettingsOnly(() => root.SetActive(true));   // 설정창의 "뒤로" → 다시 시작 화면
        });
        quitButton.onClick.AddListener(QuitGame);
        howToButton.onClick.AddListener(() => { root.SetActive(false); PanelPop.Show(howToPanel, true); });
        howToBackButton.onClick.AddListener(() => { PanelPop.Show(howToPanel, false); root.SetActive(true); });
        howToPanel.SetActive(false);
        howToPanel.AddComponent<PanelPop>();                     // 게임 방법 창이 부드럽게 열리고 닫힘
        foreach (Button b in new[] { startButton, howToButton, howToBackButton, settingsButton, quitButton })
            b.onClick.AddListener(() => AudioManager.Play2D(SoundId.UIClick));
        MenuButtonFx.AddTo(startButton, howToButton, howToBackButton, settingsButton, quitButton);   // 마우스 올리면 커짐
        MenuButtonFx.AddTo(difficultyButtons.ToArray());

        IsShowing = ShowOnNextLoad;
        ShowOnNextLoad = false;
        SetShowing(IsShowing);
    }

    // 로고: 지금 언어에 맞는 그림 (그림을 아직 안 넣었으면 건너뜀)
    void OnEnable()  { Loc.Changed += UpdateLogo; UpdateLogo(); }
    void OnDisable() { Loc.Changed -= UpdateLogo; }

    void UpdateLogo()
    {
        if (logo == null || logoKorean == null || logoEnglish == null) return;
        logo.sprite = Loc.Current == Language.Korean ? logoKorean : logoEnglish;
    }

    // "시작" 버튼을 복사해서 같은 자리(왼쪽 세로)에 난이도 4개 + 뒤로. 처음엔 숨김
    void BuildDifficultyButtons()
    {
        RectTransform start = (RectTransform)startButton.transform;
        string[] names = { "쉬움", "보통", "어려움", "매우 어려움", "뒤로" };
        for (int i = 0; i < names.Length; i++)
        {
            GameObject go = Instantiate(startButton.gameObject, start.parent);
            go.name = "Difficulty_" + i;
            ((RectTransform)go.transform).anchoredPosition = start.anchoredPosition + new Vector2(0f, -80f * i);
            Text label = go.GetComponentInChildren<Text>(true);
            LocalizedText copied = label.GetComponent<LocalizedText>();
            if (copied != null) DestroyImmediate(copied);           // 복사된 "시작" 번역은 지움
            label.text = names[i];
            LocalizedText.Attach(label, names[i]);

            Button b = go.GetComponent<Button>();
            b.onClick.RemoveAllListeners();
            int index = i;
            b.onClick.AddListener(() => AudioManager.Play2D(SoundId.UIClick));
            if (i < 4) b.onClick.AddListener(() => { GameSettings.SetDifficulty((Difficulty)index); StartGame(); });
            else b.onClick.AddListener(() => ShowDifficulty(false));
            go.SetActive(false);
            difficultyButtons.Add(b);
        }
    }

    // 난이도 고르기 화면 ↔ 원래 버튼들. 지금 난이도는 주황 글자
    void ShowDifficulty(bool show)
    {
        foreach (Button b in new[] { startButton, howToButton, settingsButton, quitButton })
            b.gameObject.SetActive(!show);
        for (int i = 0; i < difficultyButtons.Count; i++)
        {
            difficultyButtons[i].gameObject.SetActive(show);
            Text label = difficultyButtons[i].GetComponentInChildren<Text>(true);
            bool current = i == (int)GameSettings.CurrentDifficulty;
            label.color = current ? new Color(1f, 0.62f, 0.2f) : Color.white;
        }
    }

    void SetShowing(bool show)
    {
        IsShowing = show;
        root.SetActive(show);
        ShowDifficulty(false);
        if (!show) howToPanel.SetActive(false);
        titleCamera.SetActive(show);
        foreach (GameObject g in hideWhileShowing)
            if (g != null) g.SetActive(!show);
        if (show)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    void StartGame()
    {
        SetShowing(false);
        playerLook.SetLocked(true);    // 마우스 잠그고 바로 조작
    }

    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
