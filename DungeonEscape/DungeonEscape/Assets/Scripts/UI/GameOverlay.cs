using UnityEngine;
using UnityEngine.UI;

// 화면 가운데 큰 글씨: 게임 오버 / 탈출 성공 / 일시정지
public class GameOverlay : MonoBehaviour
{
    public GameObject panel;
    public Text title;
    public Text sub;
    public Text devHint;

    void Update()
    {
        GameManager gm = GameManager.Instance;

        if (gm.State == GameManager.GameState.GameOver)
            Show("게임 오버", "1 또는 클릭: 처음부터", true);
        else if (gm.State == GameManager.GameState.Escaped)            // ★ 16
            Show("탈출 성공!", "1 또는 클릭: 처음부터", true);
        else if (gm.IsPaused)
            Show("일시정지", "화면을 클릭하면 계속", false);
        else
            panel.SetActive(false);
    }

    void Show(string titleText, string subText, bool showDevHint)
    {
        panel.SetActive(true);
        title.text = titleText;
        sub.text = subText;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        devHint.gameObject.SetActive(showDevHint);
#else
        devHint.gameObject.SetActive(false);
#endif
    }
}