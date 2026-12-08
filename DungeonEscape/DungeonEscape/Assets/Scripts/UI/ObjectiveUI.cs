using UnityEngine;
using UnityEngine.UI;

// 길 안내 (목표 문구 + 방향 화살표 + 방 입장 카드)
// - 화면 위 가운데: 지금 할 일 한 줄 ("동굴 깊은 곳으로 나아가라 (이 구역 몬스터 5)" → "감옥의 파수꾼을 쓰러뜨려라" → "출구로 탈출하라")
// - 방향 화살표: 다음 구역 입구·보스 동굴 입구·출구를 가리킴. 화면 안이면 그 위에 떠 있고, 밖이면 화면 테두리에 붙어 방향을 가리킴 + 거리(m)
//   (열쇠 없이 이어진 동굴이라 몬스터를 다 잡지 않아도 지나갈 수 있음)
// - 입장 카드: 구역에 들어가면 "구역 2 — 버려진 창고" + "체크포인트 저장"이 크게 떴다 사라짐 (= 체크포인트 알림)
// - 오른쪽 위 임시 방 정보(RoomStatus)는 끔
// GameManager가 시작할 때 Create()로 HUD 아래에 코드로 만든다 (씬 설정이 필요 없음)
public class ObjectiveUI : MonoBehaviour
{
    static readonly string[] RoomNames = { "", "동굴 입구의 서재", "버려진 창고", "해골들의 무기고" };
    static readonly Color Gold = new Color(1f, 0.82f, 0.3f);

    Text objective;
    RectTransform arrow;      // 화살표 (그림은 코드로 만든 삼각형)
    Text distance;
    CanvasGroup card;
    Text cardTitle;
    float cardTimer = -1f;
    int announcedRoom = -1;   // 마지막으로 입장 카드를 띄운 방 (같은 방은 다시 안 띄움)

    Camera cam;
    Transform player;
    BossController boss;
    BossRoomTrigger bossTrigger;
    GameObject bossBar;
    Transform guide;          // 화살표가 실제로 가리키는 점: 목표까지 동굴 길을 따라 20m 앞
    Font font;

    public static void Create()
    {
        GameObject hud = GameObject.Find("HUD");
        if (hud == null) return;
        Transform roomStatus = hud.transform.Find("RoomStatus");
        if (roomStatus != null) Destroy(roomStatus.gameObject);   // 임시 방 정보 없애기 (끄기만 하면 시작 버튼이 다시 켬)

        var go = new GameObject("Objective", typeof(RectTransform));
        go.transform.SetParent(hud.transform, false);
        Stretch((RectTransform)go.transform);
        Transform menu = hud.transform.Find("TitleScreen");
        if (menu == null) menu = hud.transform.Find("PauseMenu");
        if (menu != null) go.transform.SetSiblingIndex(menu.GetSiblingIndex());   // 메뉴 화면보다 아래
        go.AddComponent<ObjectiveUI>().Build(hud);
    }

    void Build(GameObject hud)
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        cam = Camera.main;
        player = GameObject.FindWithTag("Player").transform;
        boss = FindFirstObjectByType<BossController>();
        bossTrigger = FindFirstObjectByType<BossRoomTrigger>();
        Transform bb = hud.transform.Find("BossBar");
        bossBar = bb != null ? bb.gameObject : null;

        // 목표 문구 (위 가운데)
        guide = new GameObject("GuidePoint").transform;   // 보이지 않는 점 (화살표용)
        guide.SetParent(transform, false);

        objective = MakeText("Goal", transform, 28, Color.white, new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(1000, 44));

        // 화살표 + 거리
        arrow = NewRect("Arrow", transform, new Vector2(0f, 0f));
        arrow.sizeDelta = new Vector2(46, 46);
        var img = arrow.gameObject.AddComponent<Image>();
        img.sprite = MakeArrowSprite();
        img.color = Gold;
        img.raycastTarget = false;
        distance = MakeText("Distance", transform, 22, Gold, Vector2.zero, Vector2.zero, new Vector2(120, 30));

        // 입장 카드 (가운데 위쪽, 처음엔 투명)
        RectTransform cardRt = NewRect("RoomCard", transform, new Vector2(0.5f, 0.5f));
        cardRt.anchoredPosition = new Vector2(0, 210);
        cardRt.sizeDelta = new Vector2(1000, 160);
        card = cardRt.gameObject.AddComponent<CanvasGroup>();
        card.alpha = 0f; card.blocksRaycasts = false;
        cardTitle = MakeText("Title", cardRt, 60, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1000, 90));
        cardTitle.fontStyle = FontStyle.Bold;
        cardTitle.resizeTextForBestFit = true;      // 영어 이름이 길면 글자를 줄여서 한 줄에
        cardTitle.resizeTextMinSize = 30; cardTitle.resizeTextMaxSize = 60;
        LocalizedText.Attach(MakeText("Sub", cardRt, 26, Gold, new Vector2(0.5f, 0.5f), new Vector2(0, -45), new Vector2(1000, 40)), "체크포인트 저장");
    }

    void Update()
    {
        bool hidden = TitleScreen.IsShowing || GameManager.Instance.State != GameManager.GameState.Playing;
        objective.gameObject.SetActive(!hidden);
        if (hidden) { ShowArrow(null); return; }

        int n = GameManager.Instance.CurrentRoom;
        Transform target = null;
        string goal;

        if (n >= 4)
        {
            // 보스방: 쓰러뜨리기 → 탈출
            if (boss != null && boss.IsAlive)
            {
                bool entered = boss.State != BossState.Sleep;
                goal = Loc.T(entered ? "감옥의 파수꾼을 쓰러뜨려라" : "보스 동굴로 들어가라");
                if (!entered && bossTrigger != null) target = bossTrigger.entranceDoor.transform;
            }
            else
            {
                goal = Loc.T("출구로 탈출하라");
                target = GameManager.Instance.exitDoor.transform;
            }
        }
        else
        {
            RoomManager room = RoomManager.Get(n);
            if (room == null) { ShowArrow(null); return; }
            AnnounceRoomOnEnter(room, n);

            // 다음 목표 지점: 다음 구역의 시작 위치, 구역 3 다음은 보스 동굴 입구
            RoomManager next = RoomManager.Get(n + 1);
            if (next != null && next.spawnPoint != null) target = next.spawnPoint;
            else if (bossTrigger != null) target = bossTrigger.entranceDoor.transform;

            int alive = room.Entered ? room.RemainingEnemies : 0;
            goal = alive > 0 ? Loc.F("동굴 깊은 곳으로 나아가라  (이 구역 몬스터 {0})", alive) : Loc.T("동굴 깊은 곳으로 나아가라");
        }

        objective.text = goal;
        // 보스 체력바가 위에 있으면 그 아래로
        bool barShown = bossBar != null && bossBar.activeInHierarchy;
        objective.rectTransform.anchoredPosition = new Vector2(0, barShown ? -150 : -36);
        ShowArrow(UpgradeBook.Nearest(player.position));   // 화살표는 마법서가 있을 때만 (가장 가까운 것)
        UpdateCard();
    }

    // 구역에 들어가면 입장 카드 (구역이 바뀔 때 한 번)
    void AnnounceRoomOnEnter(RoomManager room, int n)
    {
        if (room.Entered && announcedRoom != n)
        {
            announcedRoom = n;
            cardTitle.text = Loc.F("구역 {0} — {1}", n, Loc.T(RoomNames[Mathf.Clamp(n, 0, RoomNames.Length - 1)]));
            cardTimer = 0f;
        }
    }

    void UpdateCard()
    {
        if (cardTimer < 0f) return;
        cardTimer += Time.unscaledDeltaTime;
        // 0.5초 나타남 → 1.8초 머묾 → 0.8초 사라짐
        float a = cardTimer < 0.5f ? cardTimer / 0.5f : cardTimer < 2.3f ? 1f : 1f - (cardTimer - 2.3f) / 0.8f;
        card.alpha = Mathf.Clamp01(a);
        if (cardTimer > 3.1f) { card.alpha = 0f; cardTimer = -1f; }
    }

    // 동굴이 휘어 있어서 먼 목표를 곧장 가리키면 바위벽을 가리킴
    // → 목표가 20m보다 멀면, 동굴 길 가운데를 따라 20m 앞 지점을 대신 가리킨다
    Transform AlongCave(Transform target)
    {
        if (target == null) return null;
        float goalZ = target.position.z;
        if (player.position.z - goalZ <= 20f) return target;
        float z = player.position.z - 20f;
        guide.position = new Vector3(LevelBuilder.CenterX(z), 0f, z);
        return guide;
    }

    // 화살표: 화면 안이면 대상 위에 떠서 아래를 가리키고, 밖이면 테두리에서 그쪽을 가리킴
    // goal = 거리를 잴 진짜 목표 (없으면 target)
    void ShowArrow(Transform target, Transform goal = null)
    {
        bool on = target != null;
        arrow.gameObject.SetActive(on);
        distance.gameObject.SetActive(on);
        if (!on) return;

        Vector3 world = target.position + Vector3.up * 2.2f;
        Vector3 sp = cam.WorldToScreenPoint(world);
        bool behind = sp.z < 0f;
        if (behind) sp = -sp;                                   // 카메라 뒤면 방향을 뒤집어 테두리로
        Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
        float margin = 60f;
        bool inside = !behind && sp.x > margin && sp.x < Screen.width - margin && sp.y > margin && sp.y < Screen.height - margin;

        Vector2 pos;
        float angle;
        if (inside)
        {
            float bob = Mathf.Sin(Time.unscaledTime * 4f) * 6f;  // 위아래로 살랑
            pos = new Vector2(sp.x, sp.y + 40f + bob);
            angle = 180f;                                       // 아래(대상)를 가리킴
        }
        else
        {
            Vector2 d = ((Vector2)sp - center).normalized;
            float sx = (Screen.width * 0.5f - margin) / Mathf.Max(0.001f, Mathf.Abs(d.x));
            float sy = (Screen.height * 0.5f - margin) / Mathf.Max(0.001f, Mathf.Abs(d.y));
            pos = center + d * Mathf.Min(sx, sy);              // 테두리에 붙임
            angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f; // 그 방향을 가리킴
        }
        arrow.position = pos;
        arrow.localRotation = Quaternion.Euler(0f, 0f, angle);

        if (goal == null) goal = target;
        // 거리: 동굴 길을 따라 대략 (앞뒤 거리 + 옆 거리)
        float meters = Mathf.Abs(player.position.z - goal.position.z) + Mathf.Abs(player.position.x - goal.position.x) * 0.5f;
        distance.text = $"{meters:0}m";
        distance.rectTransform.position = pos + new Vector2(0, inside ? 36f : -36f);
    }

    // ───── 만들기 도우미 ─────

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    RectTransform NewRect(string name, Transform parent, Vector2 anchor)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = anchor;
        return rt;
    }

    Text MakeText(string name, Transform parent, int size, Color color, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        RectTransform rt = NewRect(name, parent, anchor);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font; t.fontSize = size; t.color = color;
        t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
        var o = rt.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.85f); o.effectDistance = new Vector2(2, -2);
        return t;
    }

    // 위를 가리키는 삼각형 그림을 코드로 만들기 (그림 파일 필요 없음)
    static Sprite MakeArrowSprite()
    {
        int s = 64;
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float half = (y / (float)s) * 0.5f;                 // 위로 갈수록 좁아짐
                float dx = Mathf.Abs(x / (float)s - 0.5f);
                float a = dx < 0.5f - half ? 1f : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
    }
}
