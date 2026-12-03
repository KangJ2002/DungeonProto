using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 Dungeon → 일시정지·설정 메뉴 만들기
// HUD 캔버스 아래에 PauseMenu(항상 켜짐, 스크립트) → Menu(어두운 배경 + 메인 / 설정 / 종료 확인 창)를 만들고 연결
// 여러 번 눌러도 같은 결과 (있던 PauseMenu는 지우고 새로 만듦)
public static class DungeonPauseMenuSetup
{
    static Font font;
    static Sprite uiSprite, bgSprite, knobSprite;

    static readonly Color PanelColor = new Color(0.08f, 0.07f, 0.06f, 0.92f);
    static readonly Color ButtonColor = new Color(0.25f, 0.20f, 0.16f, 1f);
    internal static readonly Color Orange = new Color(1f, 0.63f, 0.24f);   // 주황 (HUD 쿨타임 테두리와 같은 색)

    [MenuItem("Dungeon/일시정지·설정 메뉴 만들기")]
    public static void Run()
    {
        InitResources();

        var scene = EditorSceneManager.GetActiveScene();
        GameObject hud = scene.GetRootGameObjects().First(g => g.name == "HUD");
        Transform old = hud.transform.Find("PauseMenu");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        // 바깥(항상 켜짐, 스크립트가 ESC를 받음) + 안쪽 Menu(전체 화면을 덮는 어두운 배경, 열고 닫음)
        RectTransform holder = NewRect("PauseMenu", hud.transform);
        Stretch(holder);
        holder.SetAsLastSibling();                 // 다른 HUD보다 위에 그려짐
        RectTransform root = NewRect("Menu", holder);
        Stretch(root);
        root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        // ── 메인 창
        RectTransform main = Panel("MainPanel", root, new Vector2(420, 420));
        Label("Title", main, "일시정지", 44, new Vector2(0, 140), new Vector2(380, 60), Color.white, true);
        Button resume = MakeButton("Resume", main, "계속하기", new Vector2(0, 40));
        Button settings = MakeButton("Settings", main, "설정", new Vector2(0, -40));
        Button quit = MakeButton("Quit", main, "게임 종료", new Vector2(0, -120));

        // ── 설정 창
        RectTransform set = Panel("SettingsPanel", root, new Vector2(620, 580));
        Label("Title", set, "설정", 40, new Vector2(0, 230), new Vector2(560, 60), Color.white, true);
        Slider sens = SliderRow("Sensitivity", set, "마우스 감도", new Vector2(0, 140), out Text sensValue);
        Slider bright = SliderRow("Brightness", set, "화면 밝기", new Vector2(0, 65), out Text brightValue);
        Slider sfx = SliderRow("Sfx", set, "효과음", new Vector2(0, -10), out Text sfxValue);
        Slider music = SliderRow("Music", set, "음악", new Vector2(0, -85), out Text musicValue);
        Button reset = MakeButton("Reset", set, "기본값으로", new Vector2(-130, -210), new Vector2(220, 56));
        Button back = MakeButton("Back", set, "뒤로", new Vector2(130, -210), new Vector2(220, 56));

        // ── 종료 확인 창
        RectTransform conf = Panel("ConfirmPanel", root, new Vector2(460, 240));
        Label("Question", conf, "정말 종료할까요?", 34, new Vector2(0, 50), new Vector2(420, 60), Color.white, true);
        Button yes = MakeButton("Yes", conf, "예", new Vector2(-105, -55), new Vector2(180, 56));
        Button no = MakeButton("No", conf, "아니오", new Vector2(105, -55), new Vector2(180, 56));

        // ── 스크립트 연결
        PauseMenu pm = holder.gameObject.AddComponent<PauseMenu>();
        pm.root = root.gameObject;
        pm.mainPanel = main.gameObject;
        pm.settingsPanel = set.gameObject;
        pm.confirmPanel = conf.gameObject;
        pm.resumeButton = resume; pm.settingsButton = settings; pm.quitButton = quit;
        pm.resetButton = reset; pm.backButton = back; pm.quitYesButton = yes; pm.quitNoButton = no;
        pm.sensitivitySlider = sens; pm.sensitivityValue = sensValue;
        pm.brightnessSlider = bright; pm.brightnessValue = brightValue;
        pm.sfxSlider = sfx; pm.sfxValue = sfxValue;
        pm.musicSlider = music; pm.musicValue = musicValue;
        GameObject player = scene.GetRootGameObjects().First(g => g.name == "Player");
        pm.playerLook = player.GetComponent<PlayerLook>();
        pm.playerHealth = player.GetComponent<PlayerHealth>();

        // Menu는 켜 둔 채 저장해도 됨 (PauseMenu.Awake가 버튼을 연결한 뒤 Menu를 숨김)
        set.gameObject.SetActive(false);
        conf.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("일시정지·설정 메뉴를 만들고 씬을 저장했습니다.");
    }

    // ───── UI 만들기 도우미 (시작 화면 만들기에서도 씀) ─────

    internal static void InitResources()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
    }

    internal static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    internal static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    internal static RectTransform Place(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    internal static RectTransform Panel(string name, Transform parent, Vector2 size)
    {
        RectTransform rt = Place(NewRect(name, parent), Vector2.zero, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = uiSprite; img.type = Image.Type.Sliced; img.color = PanelColor;
        var outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = Orange; outline.effectDistance = new Vector2(2, -2);
        return rt;
    }

    internal static Text Label(string name, Transform parent, string text, int size, Vector2 pos, Vector2 box, Color color,
                      bool center, TextAnchor? align = null)
    {
        RectTransform rt = Place(NewRect(name, parent), pos, box);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font; t.text = text; t.fontSize = size; t.color = color;
        t.alignment = align ?? (center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
        t.raycastTarget = false;
        return t;
    }

    internal static Button MakeButton(string name, Transform parent, string text, Vector2 pos, Vector2? size = null)
    {
        RectTransform rt = Place(NewRect(name, parent), pos, size ?? new Vector2(320, 62));
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = uiSprite; img.type = Image.Type.Sliced; img.color = ButtonColor;
        var b = rt.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1.6f, 1.4f, 1.1f);   // 마우스를 올리면 밝아짐
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = colors;
        Label("Text", rt, text, 30, Vector2.zero, rt.sizeDelta, Color.white, true);
        return b;
    }

    // "이름  [━━━●━━]  값" 한 줄
    internal static Slider SliderRow(string name, Transform parent, string label, Vector2 pos, out Text value)
    {
        RectTransform row = Place(NewRect(name, parent), pos, new Vector2(560, 60));
        Label("Label", row, label, 28, new Vector2(-185, 0), new Vector2(170, 50), Color.white, false);
        value = Label("Value", row, "", 28, new Vector2(225, 0), new Vector2(100, 50), Orange, false, TextAnchor.MiddleRight);

        RectTransform s = Place(NewRect("Slider", row), new Vector2(35, 0), new Vector2(280, 24));
        var slider = s.gameObject.AddComponent<Slider>();

        RectTransform bg = NewRect("Background", s); Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = bgSprite; bgImg.type = Image.Type.Sliced; bgImg.color = new Color(0.35f, 0.35f, 0.35f);

        RectTransform fillArea = NewRect("Fill Area", s); Stretch(fillArea);
        fillArea.offsetMin = new Vector2(5, 0); fillArea.offsetMax = new Vector2(-15, 0);
        RectTransform fill = NewRect("Fill", fillArea); Stretch(fill);
        var fillImg = fill.gameObject.AddComponent<Image>();
        fillImg.sprite = uiSprite; fillImg.type = Image.Type.Sliced; fillImg.color = Orange;

        RectTransform handleArea = NewRect("Handle Slide Area", s); Stretch(handleArea);
        handleArea.offsetMin = new Vector2(10, 0); handleArea.offsetMax = new Vector2(-10, 0);
        RectTransform handle = NewRect("Handle", handleArea);
        handle.sizeDelta = new Vector2(30, 0);
        var hImg = handle.gameObject.AddComponent<Image>();
        hImg.sprite = knobSprite; hImg.color = Color.white;

        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = hImg;
        slider.direction = Slider.Direction.LeftToRight;
        return slider;
    }
}
