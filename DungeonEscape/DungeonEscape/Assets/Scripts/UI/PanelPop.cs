using UnityEngine;

// 창이 부드럽게 열리고 닫힘
// - 열릴 때(켜질 때): 85% 크기·투명 → 100% 크기·불투명으로 0.15초 동안 튀어나오듯
// - 닫을 때: PanelPop.Show(창, false) → 반대로 작아지며 사라진 뒤 꺼짐
// - 닫히는 중에는 버튼이 눌리지 않음 (CanvasGroup)
// 메뉴가 멈춘 게임 위에도 뜨므로 실제 시간(unscaledDeltaTime)으로 움직임
public class PanelPop : MonoBehaviour
{
    public float duration = 0.15f;

    CanvasGroup group;
    float k;            // 0 = 닫힘, 1 = 다 열림
    bool closing;

    // 창 보이기/숨기기. PanelPop이 없는 창은 그냥 켜고 끔
    public static void Show(GameObject panel, bool show)
    {
        PanelPop p = panel.GetComponent<PanelPop>();
        if (p == null) { panel.SetActive(show); return; }

        if (show)
        {
            p.closing = false;                     // 닫히던 중이면 다시 열기
            if (!panel.activeSelf) panel.SetActive(true);
        }
        else if (panel.activeSelf)
        {
            p.closing = true;                      // 다 작아지면 Update에서 끔
        }
    }

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        k = 0f;
        closing = false;
        Apply();
    }

    void Update()
    {
        float dir = closing ? -1f : 1f;
        k = Mathf.Clamp01(k + dir * Time.unscaledDeltaTime / duration);
        Apply();

        if (closing && k <= 0f)
        {
            closing = false;
            gameObject.SetActive(false);
        }
    }

    void Apply()
    {
        float e = 1f - (1f - k) * (1f - k);        // 처음엔 빠르게, 끝에서 부드럽게 멈춤
        transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, e);
        group.alpha = e;
        group.interactable = !closing;
        group.blocksRaycasts = !closing;
    }
}
