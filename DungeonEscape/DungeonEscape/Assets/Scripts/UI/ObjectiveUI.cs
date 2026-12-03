using UnityEngine;
using UnityEngine.UI;

// 길 안내 (목표 문구 + 방향 화살표 + 방 입장 카드)
// - 화면 위 가운데: 지금 할 일 한 줄 ("몬스터를 모두 처치하라 (남은 수 5)" → "열쇠를 주워라" → "열쇠로 문을 열어라" ...)
// - 방향 화살표: 열쇠·문·다음 방 입구를 가리킴. 화면 안이면 그 위에 떠 있고, 밖이면 화면 테두리에 붙어 방향을 가리킴 + 거리(m)
// - 입장 카드: 방에 들어가면 "방 2 — 창고" + "체크포인트 저장"이 크게 떴다 사라짐 (= 체크포인트 알림)
// - 오른쪽 위 임시 방 정보(RoomStatus)는 끔
// GameManager가 시작할 때 Create()로 HUD 아래에 코드로 만든다 (씬 설정이 필요 없음)
public class ObjectiveUI : MonoBehaviour
{
    static readonly string[] RoomNames = { "", "마법사의 서재", "창고", "무기고" };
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
        MakeText("Sub", cardRt, 26, Gold, new Vector2(0.5f, 0.5f), new Vector2(0, -45), new Vector2(1000, 40)).text = "체크포인트 저장";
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
                goal = entered ? "감옥의 파수꾼을 쓰러뜨려라" : "보스방으로 들어가라";
                if (!entered && bossTrigger != null) target = bossTrigger.entranceDoor.transform;
            }
            else
            {
                goal = "출구로 탈출하라";
                target = GameManager.Instance.exitDoor.transform;
            }
        }
        else
        {
            RoomManager room = RoomManager.Get(n);
            if (room == null) { ShowArrow(null); return; }
            AnnounceRoomOnEnter(room, n);

            if (!room.Entered)
            {
                goal = "앞으로 나아가라";
                if (room.entranceDoor != null) target = room.entranceDoor.transform;
            }
            else if (!room.Cleared)
            {
                goal = $"몬스터를 모두 처치하라  (남은 수 {room.RemainingEnemies})";
            }
            else if (!room.HasKey)
            {
                goal = "열쇠를 주워라";
                if (room.key != null && room.key.activeInHierarchy) target = room.key.transform;
            }
            else
            {
                // 열쇠 있음: 이 방 출구 문 → (문이 열렸으면) 다음 방 입구
                Door exit = FindExitDoor(room);
                bool opened = exit != null && exit.transform.position.y > 0.5f;
                if (!opened)
                {
                    goal = "열쇠로 문을 열어라";
                    if (exit != null) target = exit.transform;
                }
                else
                {
                    goal = "앞으로 나아가라";
                    RoomManager next = RoomManager.Get(n + 1);
                    if (next != null && next.entranceDoor != null) target = next.entranceDoor.transform;
                    else if (bossTrigger != null) target = bossTrigger.entranceDoor.transform;
                }
            }
        }

        objective.text = goal;
        // 보스 체력바가 위에 있으면 그 아래로
        bool barShown = bossBar != null && bossBar.activeInHierarchy;
        objective.rectTransform.anchoredPosition = new Vector2(0, barShown ? -150 : -36);
        ShowArrow(target);
        UpdateCard();
    }

    // 방에 들어가면 입장 카드 (방이 바뀔 때 한 번)
    void AnnounceRoomOnEnter(RoomManager room, int n)
    {
        if (room.Entered && announcedRoom != n)
        {
            announcedRoom = n;
            cardTitle.text = $"방 {n} — {RoomNames[Mathf.Clamp(n, 0, RoomNames.Length - 1)]}";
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

    Door FindExitDoor(RoomManager room)
    {
        foreach (Door d in FindObjectsByType<Door>(FindObjectsSortMode.None))
            if (d.room == room) return d;
        return null;
    }

    // 화살표: 화면 안이면 대상 위에 떠서 아래를 가리키고, 밖이면 테두리에서 그쪽을 가리킴
    void ShowArrow(Transform target)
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

        float meters = Vector3.Distance(player.position, target.position);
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
