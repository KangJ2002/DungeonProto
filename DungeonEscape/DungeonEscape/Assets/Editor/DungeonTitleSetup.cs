using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UI = DungeonPauseMenuSetup;   // UI 만들기 도우미 (일시정지 메뉴와 같은 모양)

// 메뉴 Dungeon → 시작 화면 만들기
// 1) TitleCam: 방 1을 천천히 둘러보는 Cinemachine 카메라 (우선순위가 높아서 시작 화면 동안 이 카메라가 보임)
// 2) HUD 아래 TitleScreen: 왼쪽이 어두운 막 + 왼쪽 정렬 로고(그림, 한국어·영어) + 부제목 + 시작 / 게임 방법 / 설정 / 종료
//    로고·그라데이션 그림은 tools/genlogo.py가 Assets/UI/Title에 만든 것
// 3) 시작 화면 동안 숨길 HUD(체력바·쿨타임·조준점·방 정보) 연결 → 씬 저장
// 여러 번 눌러도 같은 결과
public static class DungeonTitleSetup
{
    [MenuItem("Dungeon/시작 화면 만들기")]
    public static void Run()
    {
        UI.InitResources();
        var scene = EditorSceneManager.GetActiveScene();
        GameObject[] roots = scene.GetRootGameObjects();

        // ── 1) 둘러보는 카메라
        GameObject cam = roots.FirstOrDefault(g => g.name == "TitleCam");
        if (cam != null) Object.DestroyImmediate(cam);
        cam = new GameObject("TitleCam");
        var cc = cam.AddComponent<CinemachineCamera>();
        cc.Priority = new PrioritySettings { Enabled = true, Value = 20 };   // 플레이어 카메라(0)보다 높음
        cc.Lens.FieldOfView = 60f;
        var orbit = cam.AddComponent<TitleCameraOrbit>();     // 자리는 동굴 던전 만들기가 동굴 모양에 맞춰 다시 정함
        cam.transform.position = orbit.viewPoint;
        cam.transform.LookAt(orbit.lookAt);

        // ── 2) 화면
        GameObject hud = roots.First(g => g.name == "HUD");
        Transform old = hud.transform.Find("TitleScreen");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        RectTransform holder = UI.NewRect("TitleScreen", hud.transform);   // 항상 켜짐 (스크립트)
        UI.Stretch(holder);
        Transform pause = hud.transform.Find("PauseMenu");
        if (pause != null) holder.SetSiblingIndex(pause.GetSiblingIndex());  // 일시정지(설정창)보다 아래에 그려짐
        else holder.SetAsLastSibling();

        RectTransform root = UI.NewRect("Title", holder);
        UI.Stretch(root);
        // 왼쪽은 어둡고 오른쪽으로 갈수록 투명한 막 → 메뉴 글자는 잘 보이고 오른쪽 동굴 풍경은 그대로
        var shade = root.gameObject.AddComponent<Image>();
        shade.sprite = LoadSprite(TitleDir + "title_shade.png");
        if (shade.sprite == null) shade.color = new Color(0f, 0f, 0f, 0.35f);

        // 로고 그림 (왼쪽 위). 언어에 따라 TitleScreen이 한국어·영어 그림으로 바꿈
        Sprite logoKo = LoadSprite(TitleDir + "logo_ko.png");
        Sprite logoEn = LoadSprite(TitleDir + "logo_en.png");
        RectTransform logoRt = Left(UI.NewRect("Logo", root), new Vector2(90, 250), new Vector2(720, 330));
        var logo = logoRt.gameObject.AddComponent<Image>();
        logo.sprite = logoKo;
        logo.preserveAspect = true;          // 그림 비율 그대로
        logo.raycastTarget = false;

        Text sub = UI.Label("Subtitle", root, "감옥의 파수꾼을 쓰러뜨리고 빠져나가라", 30, Vector2.zero, Vector2.zero, UI.Orange, false);
        Left(sub.rectTransform, new Vector2(110, 60), new Vector2(760, 46));

        // 버튼: 왼쪽에 세로로, 글자도 왼쪽 정렬
        Button start = MenuButton("Start", root, "시작", -40);
        Button howTo = MenuButton("HowTo", root, "게임 방법", -120);
        Button settings = MenuButton("Settings", root, "설정", -200);
        Button quit = MenuButton("Quit", root, "종료", -280);

        // 게임 방법 창: 왼쪽 조작법, 오른쪽 규칙
        RectTransform how = UI.Panel("HowToPanel", holder, new Vector2(1100, 640));
        UI.Label("Title", how, "게임 방법", 44, new Vector2(0, 265), new Vector2(1000, 60), Color.white, true);
        UI.Label("ControlsHead", how, "조작", 30, new Vector2(-270, 195), new Vector2(460, 44), UI.Orange, true);
        UI.Label("Controls", how, string.Join("\n",
            "WASD  이동",
            "Space  점프",
            "마우스  둘러보기 · 조준",
            "왼쪽 클릭  파이어볼",
            "오른쪽 클릭  누르고 조준 → 떼면 범위 폭발",
            "    (누른 채 왼쪽 클릭 = 취소)",
            "왼쪽 Shift  순간이동",
            "ESC  일시정지 · 설정"),
            25, new Vector2(-270, 20), new Vector2(480, 330), Color.white, false, TextAnchor.UpperLeft);
        UI.Label("RulesHead", how, "규칙", 30, new Vector2(270, 195), new Vector2(460, 44), UI.Orange, true);
        UI.Label("Rules", how, string.Join("\n",
            "• 동굴 깊은 곳으로 나아가 감옥의 파수꾼을 쓰러뜨려라",
            "• 금색 화살표가 갈 길을 알려 준다",
            "• 구역에 들어가면 체크포인트. 죽으면 그 구역 처음부터",
            "• 빨간 바닥은 곧 터지거나 가시가 솟는다 — 피하라",
            "• 방패병은 정면 공격을 막는다 — 옆·뒤를 노려라",
            "• 보스가 노랗게 빛나면 눈·가슴을 맞혀라 (2배)",
            "• 구역의 몬스터를 다 잡으면 빨간 물약 (체력 +40)"),
            23, new Vector2(270, 20), new Vector2(500, 330), Color.white, false, TextAnchor.UpperLeft);
        Button howBack = UI.MakeButton("Back", how, "뒤로", new Vector2(0, -255), new Vector2(240, 60));

        // ── 3) 연결
        var ts = holder.gameObject.AddComponent<TitleScreen>();
        ts.root = root.gameObject;
        ts.logo = logo; ts.logoKorean = logoKo; ts.logoEnglish = logoEn;
        ts.startButton = start; ts.settingsButton = settings; ts.quitButton = quit;
        ts.howToButton = howTo; ts.howToBackButton = howBack; ts.howToPanel = how.gameObject;
        ts.titleCamera = cam;
        GameObject player = roots.First(g => g.name == "Player");
        ts.playerLook = player.GetComponent<PlayerLook>();
        ts.pauseMenu = pause != null ? pause.GetComponent<PauseMenu>() : null;
        if (ts.pauseMenu == null) Debug.LogWarning("시작 화면: PauseMenu가 없습니다. 먼저 Dungeon → 소리 연결(또는 일시정지·설정 메뉴 만들기)을 눌러 주세요.");

        // 시작 화면 동안 숨길 HUD: 체력·쿨타임·조준점·방 정보 (덮개·일시정지·보스바·피격 표시는 그대로)
        string[] keep = { "TitleScreen", "PauseMenu", "Overlay", "Vignette", "BossBar", "RoomStatus" };   // RoomStatus는 길 안내가 없앰
        ts.hideWhileShowing = hud.transform.Cast<Transform>()
                                 .Where(t => !keep.Contains(t.name))
                                 .Select(t => t.gameObject).ToArray();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"시작 화면을 만들고 씬을 저장했습니다. (숨길 HUD {ts.hideWhileShowing.Length}개)");
    }

    const string TitleDir = "Assets/UI/Title/";

    // 왼쪽 가운데를 기준으로 놓기 (pos.x = 화면 왼쪽 끝에서 오른쪽으로, pos.y = 화면 가운데에서 위로)
    static RectTransform Left(RectTransform rt, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);       // 커질 때도 왼쪽 끝은 그대로
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    // 왼쪽 메뉴 버튼 하나: 일시정지 메뉴와 같은 버튼을 만들고 왼쪽에 붙임, 글자는 왼쪽 정렬
    static Button MenuButton(string name, Transform parent, string text, float y)
    {
        Button b = UI.MakeButton(name, parent, text, Vector2.zero, new Vector2(360, 64));
        Left((RectTransform)b.transform, new Vector2(110, y), new Vector2(360, 64));
        Text label = b.GetComponentInChildren<Text>(true);
        label.alignment = TextAnchor.MiddleLeft;
        label.rectTransform.sizeDelta = new Vector2(320, 64);     // 왼쪽 여백 20
        label.rectTransform.anchoredPosition = new Vector2(10, 0);
        b.GetComponent<Image>().color = new Color(0.12f, 0.09f, 0.07f, 0.75f);   // 조금 투명한 어두운 바탕
        return b;
    }

    // 그림 파일을 UI 그림(Sprite)으로 불러오기 (처음이면 가져오기 설정을 Sprite로 바꿈)
    static Sprite LoadSprite(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) { Debug.LogWarning("그림이 없습니다: " + path + " (python tools/genlogo.py)"); return null; }
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
