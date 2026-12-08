using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 강화 고르기 화면 + 오른쪽의 "가진 강화" 목록 (모두 코드로 만듦, 씬 설정 필요 없음)
// - 마법서를 주우면 Open(무리 번호): 게임이 멈추고 카드 3장 → 하나를 클릭하면 강화를 얻고 게임 계속
// - 게임이 멈추는 방법은 일시정지 메뉴와 같음: 마우스 잠금을 풀면 GameManager가 세상을 멈춘다
// - 개발용: F5 = 지금 강화 고르기 (에디터·개발 빌드에서만)
public class UpgradeScreen : MonoBehaviour
{
    public static bool IsOpen { get; private set; }
    static UpgradeScreen instance;

    static readonly Color Gold = new Color(1f, 0.8f, 0.35f);
    static readonly Color Orange = new Color(1f, 0.54f, 0.16f);

    Font font;
    Text ownedList;          // 오른쪽 가운데 "강화" 목록
    GameObject overlay;      // 카드 화면 (열 때 만들고 닫을 때 지움)
    int openKey;             // 이 카드 화면을 연 무리 번호 (Upgrades.GroupKey)
    PlayerLook playerLook;

    // GameManager.Start가 부름: HUD 아래에 만들기
    public static void Create()
    {
        IsOpen = false;
        GameObject hud = GameObject.Find("HUD");
        if (hud == null) return;
        var go = new GameObject("Upgrades", typeof(RectTransform));
        go.transform.SetParent(hud.transform, false);
        Stretch((RectTransform)go.transform);
        Transform menu = hud.transform.Find("TitleScreen");
        if (menu == null) menu = hud.transform.Find("PauseMenu");
        if (menu != null) go.transform.SetSiblingIndex(menu.GetSiblingIndex());   // 메뉴 화면보다 아래
        instance = go.AddComponent<UpgradeScreen>();
        instance.Build();
    }

    void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        playerLook = FindFirstObjectByType<PlayerLook>();

        ownedList = MakeText("OwnedList", transform, 22, Gold, new Vector2(1f, 0.5f), new Vector2(-24, 0), new Vector2(380, 220));
        ownedList.rectTransform.pivot = new Vector2(1f, 0.5f);
        ownedList.alignment = TextAnchor.MiddleRight;

        Upgrades.Changed += RefreshList;
        Loc.Changed += RefreshList;
        RefreshList();
    }

    void OnDestroy()
    {
        Upgrades.Changed -= RefreshList;
        Loc.Changed -= RefreshList;
        if (instance == this) { instance = null; IsOpen = false; }
    }

    void RefreshList()
    {
        var sb = new StringBuilder();
        foreach (UpgradeId id in Upgrades.Owned)
            sb.Append(sb.Length == 0 ? Loc.T("강화") + "\n" : "\n").Append(Upgrades.Name(id, Upgrades.Level(id)));
        ownedList.text = sb.ToString();
    }

    void Update()
    {
        ownedList.enabled = !TitleScreen.IsShowing;   // 시작 화면에서는 숨김

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Keyboard.current != null && Keyboard.current.f5Key.wasPressedThisFrame
            && !IsOpen && !TitleScreen.IsShowing && !PauseMenu.IsOpen)
            Open(-1);                                  // 테스트: 보상 기록 없이 하나 고르기
#endif
    }

    // ── 카드 화면 ──
    // 열었으면 true (이미 열려 있으면 false → 마법서는 그대로 남아 있다가 나중에 다시)
    public static bool Open(int key)
    {
        if (instance == null || IsOpen) return false;
        List<UpgradeId> choices = Upgrades.RandomChoices(3);
        if (choices.Count == 0) return true;           // 이미 다 가짐 (마법서는 그냥 사라짐)
        instance.ShowCards(key, choices);
        return true;
    }

    void ShowCards(int key, List<UpgradeId> choices)
    {
        IsOpen = true;
        openKey = key;
        playerLook.SetLocked(false);                   // 마우스 풀기 → GameManager가 일시정지

        // 어두운 배경 (뒤의 화면을 못 누르게)
        RectTransform bg = NewRect("UpgradeCards", transform, new Vector2(0.5f, 0.5f));
        Stretch(bg);
        bg.SetAsLastSibling();
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.72f);
        overlay = bg.gameObject;

        Text title = MakeText("Title", bg, 44, Gold, new Vector2(0.5f, 0.5f), new Vector2(0, 270), new Vector2(1100, 70));
        title.text = Loc.T("마법서 — 강화 하나를 고르세요");
        title.fontStyle = FontStyle.Bold;

        var buttons = new List<Button>();
        for (int i = 0; i < choices.Count; i++)
        {
            float x = (i - (choices.Count - 1) / 2f) * 360f;
            buttons.Add(MakeCard(bg, choices[i], new Vector2(x, -10)));
        }
        MenuButtonFx.AddTo(buttons.ToArray());          // 마우스를 올리면 커짐
    }

    Button MakeCard(Transform parent, UpgradeId id, Vector2 pos)
    {
        RectTransform card = NewRect("Card_" + id, parent, new Vector2(0.5f, 0.5f));
        card.anchoredPosition = pos;
        card.sizeDelta = new Vector2(320, 400);
        var img = card.gameObject.AddComponent<Image>();
        img.color = new Color(0.1f, 0.08f, 0.07f, 0.96f);
        var outline = card.gameObject.AddComponent<Outline>();
        outline.effectColor = Upgrades.Tint(id);
        outline.effectDistance = new Vector2(3, -3);

        Text name = MakeText("Name", card, 34, Upgrades.Tint(id), new Vector2(0.5f, 0.5f), new Vector2(0, 140), new Vector2(300, 60));
        int next = Upgrades.Level(id) + 1;             // 고르면 될 단계
        name.text = Upgrades.Name(id, next);
        name.fontStyle = FontStyle.Bold;

        Text desc = MakeText("Desc", card, 24, Color.white, new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(280, 220));
        desc.text = Upgrades.Description(id, next);
        desc.alignment = TextAnchor.UpperCenter;

        Text hint = MakeText("Hint", card, 20, new Color(0.7f, 0.7f, 0.7f), new Vector2(0.5f, 0.5f), new Vector2(0, -165), new Vector2(300, 36));
        hint.text = Loc.T("클릭해서 고르기");

        var button = card.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        button.onClick.AddListener(() => Choose(id));
        return button;
    }

    void Choose(UpgradeId id)
    {
        if (!IsOpen) return;
        Upgrades.Claim(openKey, id);
        AudioManager.Play2D(SoundId.UIClick);
        Destroy(overlay);
        IsOpen = false;
        playerLook.SetLocked(true);                    // 마우스 다시 잠그기 → 게임 계속 (이 클릭은 공격으로 안 침)
    }

    // ── UI 만들기 도우미 ──
    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static RectTransform NewRect(string name, Transform parent, Vector2 anchor)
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
}
