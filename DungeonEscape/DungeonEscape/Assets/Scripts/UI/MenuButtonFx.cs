using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 메뉴 버튼 꾸밈: 마우스를 올리면 버튼이 살짝 커지고, 왼쪽에 주황 표시(>)가 나타남
// 메뉴가 멈춘 게임(timeScale 0) 위에도 뜨므로 실제 시간(unscaledDeltaTime)으로 움직임
// 시작 화면·일시정지 메뉴가 Awake에서 AddTo(...)로 붙인다 (씬 설정 필요 없음)
public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float hoverScale = 1.08f;     // 올렸을 때 크기 (1.08 = 8% 커짐)
    public float speed = 1.2f;           // 1초에 바뀌는 크기 (0.08 커지는 데 약 0.07초)

    static readonly Color Orange = new Color(1f, 0.63f, 0.24f);

    Button button;
    Text marker;
    Vector3 baseScale;
    float current = 1f;
    bool hover;

    // 여러 버튼에 한 번에 붙이기 (이미 붙어 있으면 건너뜀)
    public static void AddTo(params Button[] buttons)
    {
        foreach (Button b in buttons)
            if (b != null && b.GetComponent<MenuButtonFx>() == null)
                b.gameObject.AddComponent<MenuButtonFx>();
    }

    void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
        Text label = GetComponentInChildren<Text>(true);   // 버튼 글자 (표시를 같은 글꼴로)

        // 버튼 왼쪽 바깥에 ">" 표시 (처음엔 숨김)
        RectTransform rt = new GameObject("Marker", typeof(RectTransform)).GetComponent<RectTransform>();
        rt.gameObject.layer = gameObject.layer;
        rt.SetParent(transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-10f, 0f);
        rt.sizeDelta = new Vector2(40f, 60f);

        marker = rt.gameObject.AddComponent<Text>();
        marker.font = label != null ? label.font : null;
        marker.text = ">";
        marker.fontSize = 36;
        marker.fontStyle = FontStyle.Bold;
        marker.color = Orange;
        marker.alignment = TextAnchor.MiddleRight;
        marker.raycastTarget = false;
        marker.enabled = false;
    }

    public void OnPointerEnter(PointerEventData e) { hover = true; }
    public void OnPointerExit(PointerEventData e)  { hover = false; }

    // 창이 닫히면 원래대로 (다음에 열 때 커진 채로 남지 않게)
    void OnDisable()
    {
        hover = false;
        current = 1f;
        transform.localScale = baseScale;
        if (marker != null) marker.enabled = false;
    }

    void Update()
    {
        bool on = hover && button.interactable;
        current = Mathf.MoveTowards(current, on ? hoverScale : 1f, speed * Time.unscaledDeltaTime);
        transform.localScale = baseScale * current;
        marker.enabled = on;
    }
}
