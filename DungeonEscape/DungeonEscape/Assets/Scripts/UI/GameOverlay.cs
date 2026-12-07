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
        if (TitleScreen.IsShowing) { panel.SetActive(false); return; }

        if (gm.State == GameManager.GameState.GameOver)
            Show("게임 오버", "클릭: 이 구역 처음부터", true);
        else if (gm.State == GameManager.GameState.Escaped)
        {
            // 결과: 걸린 시간, 죽은 횟수, 등급
            float t = GameManager.PlayTime;
            string result = string.Join("\n",
                $"걸린 시간  {(int)(t / 60)}분 {(int)(t % 60):00}초",
                $"죽은 횟수  {GameManager.Deaths}번",
                "",
                "클릭: 시작 화면으로");
            Show($"탈출 성공!  등급 {GameManager.Grade()}", result, false);
            // 여러 줄: 가운데 정렬이면 위로도 넘쳐서 제목과 겹침 → 칸 위쪽부터 아래로 쓰기
            sub.verticalOverflow = VerticalWrapMode.Overflow;
            sub.alignment = TextAnchor.UpperCenter;
        }
        else if (gm.IsPaused && !PauseMenu.IsOpen)
            Show("일시정지", "화면을 클릭하면 계속", false);   // 창 밖을 눌러 마우스가 풀렸을 때
        else
            panel.SetActive(false);
    }

    void Show(string titleText, string subText, bool showDevHint)
    {
        panel.SetActive(true);
        sub.alignment = TextAnchor.MiddleCenter;   // 기본은 한 줄 가운데 (탈출 화면만 위에서 정렬을 바꿈)
        title.text = titleText;
        sub.text = subText;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        devHint.gameObject.SetActive(showDevHint);
#else
        devHint.gameObject.SetActive(false);
#endif
    }
}