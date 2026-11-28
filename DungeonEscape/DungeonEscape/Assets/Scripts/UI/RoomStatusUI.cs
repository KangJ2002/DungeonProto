using UnityEngine;
using UnityEngine.UI;

// 오른쪽 위 글씨
// - 방 1: 남은 몬스터 수와 열쇠 상태
// - 방 4: "방 4 — 보스"
public class RoomStatusUI : MonoBehaviour
{
    public Text text;

    void Update()
    {
        if (GameManager.Instance.CurrentRoom == 4)
        {
            text.text = "방 4 — 보스";
            return;
        }

        Room1Manager r = Room1Manager.Instance;
        string keyState = r.HasKey ? "보유!" : (r.KeySpawned ? "문 앞에 나타남" : "없음");
        text.text = $"남은 몬스터: {r.RemainingEnemies}\n열쇠: {keyState}";
    }
}