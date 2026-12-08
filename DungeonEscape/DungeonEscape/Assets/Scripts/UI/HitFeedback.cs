using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 맞혔을 때의 손맛 (타격감)
// - 피해 숫자: 맞은 곳 위에 튀어나와 0.8초 동안 떠오르며 흐려짐
//     보통 = 흰색, 약점 2배 = 노랑·크게, 막힘 = 회색·작게 (0이면 "막힘")
// - 적중 표시: 조준점 둘레에 X (보통 흰색, 약점 노랑, 처치 빨강·크게)
// - 멈칫(히트스톱): 아주 짧게 세상을 거의 멈춤 (보통 0.03초, 처치·약점·범위 폭발 0.06초)
// 쓰는 법: HitFeedback.Report(맞은 곳, 피해, 종류, 큰 타격인지)
// UI는 처음 불릴 때 HUD 캔버스 아래에 코드로 직접 만든다 (씬 설정이 필요 없음)
public enum HitKind { Normal, Weak, Blocked, Kill }

public class HitFeedback : MonoBehaviour
{
    static HitFeedback instance;

    // 멈칫이 끝나는 시각 (실제 시간). GameManager가 이 시각 전에는 timeScale을 낮춤
    public static float HitStopUntil { get; private set; }
    public const float HitStopScale = 0.05f;

    // Play를 누를 때마다 static 값 지우기 (Domain Reload를 꺼 둬서 지난 판 값이 남음)
    // 안 지우면: 지난 판의 "멈칫 끝 시각"이 남아 새 판이 몇 분 동안 슬로모션이 됨
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        HitStopUntil = 0f;
        instance = null;
    }

    class Number { public Text text; public Vector3 world; public float t; }
    const int MaxNumbers = 24;          // 한꺼번에 보이는 숫자 최대 (넘으면 가장 오래된 것을 다시 씀)
    static float lastStopAt = -1f;
    readonly List<Number> numbers = new List<Number>();
    const float NumberLife = 0.8f;

    RectTransform marker;               // X 표시 (작은 막대 4개)
    Image[] markerLines;
    float markerTimer, markerLife;
    Camera cam;
    Font font;

    // quiet = 화상·불바다 같은 작은 피해: 작은 주황 숫자만 (조준점 표시·멈칫 없음)
    public static void Report(Vector3 worldPos, int amount, HitKind kind, bool big, bool quiet = false)
    {
        if (instance == null && !Create()) return;
        Number n = instance.ShowNumber(worldPos, amount, kind);
        if (quiet && kind != HitKind.Kill)
        {
            n.text.fontSize = 24;
            n.text.color = new Color(1f, 0.6f, 0.2f);
            return;
        }
        instance.ShowMarker(kind);

        // 멈칫: 0.15초에 한 번까지 (여러 발이 한꺼번에 맞으면 계속 멈춰서 슬로모션이 되지 않게)
        if (Time.unscaledTime - lastStopAt < 0.15f) return;
        lastStopAt = Time.unscaledTime;
        float stop = (big || kind == HitKind.Kill || kind == HitKind.Weak) ? 0.06f : 0.03f;
        HitStopUntil = Mathf.Max(HitStopUntil, Time.unscaledTime + stop);
    }

    // HUD 캔버스를 찾아 그 아래에 만들기
    static bool Create()
    {
        GameObject hud = GameObject.Find("HUD");
        if (hud == null) return false;
        var go = new GameObject("HitFeedback", typeof(RectTransform));
        go.transform.SetParent(hud.transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        go.AddComponent<Canvas>();     // 숫자가 매 프레임 움직여도 HUD 전체를 다시 그리지 않게 (따로 그림)
        Transform pause = hud.transform.Find("TitleScreen");
        if (pause == null) pause = hud.transform.Find("PauseMenu");
        if (pause != null) go.transform.SetSiblingIndex(pause.GetSiblingIndex());   // 메뉴 화면보다 아래
        instance = go.AddComponent<HitFeedback>();
        instance.Build();
        return true;
    }

    void Build()
    {
        cam = Camera.main;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // X 표시: 가운데를 비운 대각선 막대 4개
        marker = NewRect("HitMarker", transform);
        marker.sizeDelta = new Vector2(60, 60);
        markerLines = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            RectTransform line = NewRect("Line", marker);
            line.sizeDelta = new Vector2(4, 14);
            float a = 45f + 90f * i;
            Vector2 dir = new Vector2(Mathf.Sin(a * Mathf.Deg2Rad), Mathf.Cos(a * Mathf.Deg2Rad));
            line.anchoredPosition = dir * 14f;
            line.localRotation = Quaternion.Euler(0f, 0f, -a);
            markerLines[i] = line.gameObject.AddComponent<Image>();
            markerLines[i].raycastTarget = false;
        }
        marker.gameObject.SetActive(false);
    }

    RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        return rt;
    }

    Number ShowNumber(Vector3 world, int amount, HitKind kind)
    {
        // 쉬고 있는 글자를 다시 쓰거나, 없으면 새로 (풀과 같은 생각)
        Number n = numbers.Find(x => !x.text.gameObject.activeSelf);
        if (n == null && numbers.Count >= MaxNumbers)
        {
            n = numbers[0];
            foreach (Number x in numbers) if (x.t > n.t) n = x;     // 가장 오래된 것
        }
        if (n == null)
        {
            RectTransform rt = NewRect("Damage", transform);
            rt.anchorMin = rt.anchorMax = Vector2.zero;            // 화면 왼쪽 아래 기준 = 화면 좌표 그대로
            rt.sizeDelta = new Vector2(200, 60);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font; t.alignment = TextAnchor.MiddleCenter; t.raycastTarget = false;
            t.fontStyle = FontStyle.Bold;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f); o.effectDistance = new Vector2(2, -2);
            n = new Number { text = t };
            numbers.Add(n);
        }

        n.text.text = kind == HitKind.Blocked && amount <= 0 ? Loc.T("막힘") : amount.ToString();
        n.text.fontSize = kind == HitKind.Weak ? 46 : kind == HitKind.Blocked ? 26 : 34;
        n.text.color = kind == HitKind.Weak ? new Color(1f, 0.77f, 0f) : kind == HitKind.Blocked ? new Color(0.7f, 0.7f, 0.7f) : Color.white;
        // 같은 곳에 여러 개가 겹치지 않게 옆으로 조금씩 흩음
        n.world = world + new Vector3(Random.Range(-0.3f, 0.3f), 0.3f, Random.Range(-0.3f, 0.3f));
        n.t = 0f;
        n.text.gameObject.SetActive(true);
        return n;
    }

    void ShowMarker(HitKind kind)
    {
        Color c = kind == HitKind.Kill ? new Color(1f, 0.2f, 0.15f) : kind == HitKind.Weak ? new Color(1f, 0.77f, 0f)
                : kind == HitKind.Blocked ? new Color(0.7f, 0.7f, 0.7f) : Color.white;
        foreach (Image l in markerLines) l.color = c;
        markerLife = kind == HitKind.Kill ? 0.3f : 0.2f;
        markerTimer = markerLife;
        marker.localScale = Vector3.one * (kind == HitKind.Kill ? 1.4f : 1f);
        marker.gameObject.SetActive(true);
    }

    // 멈칫 중에도 움직이도록 실제 시간(unscaled)으로
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (cam == null) cam = Camera.main;

        foreach (Number n in numbers)
        {
            if (!n.text.gameObject.activeSelf) continue;
            n.t += dt;
            float k = n.t / NumberLife;                             // 0 → 1
            if (k >= 1f) { n.text.gameObject.SetActive(false); continue; }

            Vector3 world = n.world + Vector3.up * (1.2f * k);       // 떠오름
            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z < 0f) { n.text.enabled = false; continue; } // 카메라 뒤면 숨김
            n.text.enabled = true;
            n.text.rectTransform.position = screen;
            float pop = k < 0.12f ? Mathf.Lerp(1.5f, 1f, k / 0.12f) : 1f;   // 처음엔 크게 튀어나옴
            n.text.rectTransform.localScale = Vector3.one * pop;
            Color c = n.text.color;
            c.a = k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;           // 뒤 40% 동안 흐려짐
            n.text.color = c;
        }

        if (markerTimer > 0f)
        {
            markerTimer -= dt;
            float a = Mathf.Clamp01(markerTimer / markerLife);
            foreach (Image l in markerLines) { Color c = l.color; c.a = a; l.color = c; }
            if (markerTimer <= 0f) marker.gameObject.SetActive(false);
        }
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
