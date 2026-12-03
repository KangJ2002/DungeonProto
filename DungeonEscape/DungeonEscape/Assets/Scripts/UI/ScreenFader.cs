using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 화면 전환 페이드 (검은 화면)
// - 게임을 켜면 검은 화면에서 서서히 밝아짐
// - 다시 시작·시작 화면으로 갈 때: 0.4초 동안 어두워짐 → 씬 불러오기 → 0.6초 동안 밝아짐
// - 씬이 바뀌어도 살아남는 맨 위 캔버스를 코드로 직접 만든다 (씬 설정이 필요 없음)
// - 일시정지(timeScale 0) 중에도 움직이도록 실제 시간으로 잼
public class ScreenFader : MonoBehaviour
{
    const float FadeOutTime = 0.4f, FadeInTime = 0.6f;

    static ScreenFader instance;
    Image black;
    bool busy;                       // 지금 어두워지는 중 (두 번 누르기 방지)

    public static bool IsBusy => instance != null && instance.busy;

    // 게임을 켤 때 자동으로 만들고 검은 화면에서 시작
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        Ensure();
        instance.SetAlpha(1f);
        instance.StartCoroutine(instance.FadeIn());
    }

    static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("ScreenFader");
        DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;               // 모든 UI보다 위
        var img = new GameObject("Black", typeof(RectTransform)).AddComponent<Image>();
        img.transform.SetParent(go.transform, false);
        var rt = img.rectTransform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        img.color = Color.black;
        img.raycastTarget = false;
        instance = go.AddComponent<ScreenFader>();
        instance.black = img;
    }

    // 어두워진 뒤 씬 불러오기 (GameManager가 부름)
    public static void LoadScene(string sceneName)
    {
        Ensure();
        if (instance.busy) return;
        instance.StartCoroutine(instance.FadeOutAndLoad(sceneName));
    }

    IEnumerator FadeOutAndLoad(string sceneName)
    {
        busy = true;
        for (float t = 0f; t < FadeOutTime; t += Time.unscaledDeltaTime)
        {
            SetAlpha(t / FadeOutTime);
            yield return null;
        }
        SetAlpha(1f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
        yield return null;                        // 새 씬이 한 프레임 그려진 뒤
        busy = false;
        yield return FadeIn();
    }

    IEnumerator FadeIn()
    {
        for (float t = 0f; t < FadeInTime; t += Time.unscaledDeltaTime)
        {
            SetAlpha(1f - t / FadeInTime);
            yield return null;
        }
        SetAlpha(0f);
    }

    void SetAlpha(float a)
    {
        Color c = black.color;
        c.a = Mathf.Clamp01(a);
        black.color = c;
        black.enabled = c.a > 0.001f;             // 투명할 땐 아예 안 그림
    }
}
