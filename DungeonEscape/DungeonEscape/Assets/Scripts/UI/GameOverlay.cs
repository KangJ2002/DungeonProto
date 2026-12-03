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
            Show("게임 오버", "클릭: 이 방 처음부터", true);
        else if (gm.State == GameManager.GameState.Escaped)
        {
            // 결과: 걸린 시간, 죽은 횟수, 쓰러뜨린 몬스터, 등급
            float t = GameManager.PlayTime;
            string result = string.Join("\n",
                $"걸린 시간  {(int)(t / 60)}분 {(int)(t % 60):00}초",
                $"죽은 횟수  {GameManager.Deaths}번",
                $"쓰러뜨린 몬스터  {GameManager.Kills}마리",
                "",
                "클릭: 시작 화면으로");
            sub.verticalOverflow = VerticalWrapMode.Overflow;   // 여러 줄이 잘리지 않게
            Show($"탈출 성공!  등급 {GameManager.Grade()}", result, false);
        }
        else if (gm.IsPaused && !PauseMenu.IsOpen)
            Show("일시정지", "화면을 클릭하면 계속", false);   // 창 밖을 눌러 마우스가 풀렸을 때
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