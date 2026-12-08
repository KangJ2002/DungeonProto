using UnityEngine;
using UnityEngine.UI;

// 오른쪽 위 글씨
// - 방 1~3: 방 번호, 남은 몬스터 수, 열쇠 상태
// - 방 4: "방 4 — 보스"
public class RoomStatusUI : MonoBehaviour
{
    public Text text;

    void Update()
    {
        if (text == null) { enabled = false; return; }   // 길 안내가 이 글자를 없앴으면 그만
        int n = GameManager.Instance.CurrentRoom;
        if (n == 4)
        {
            text.text = Loc.T("방 4 — 보스");
            return;
        }

        RoomManager r = RoomManager.Get(n);
        if (r == null) { text.text = ""; return; }
        string keyState = Loc.T(r.HasKey ? "보유!" : (r.KeySpawned ? "문 앞에 나타남" : "없음"));
        text.text = Loc.F("방 {0}\n남은 몬스터: {1}\n열쇠: {2}", n, r.RemainingEnemies, keyState);
    }
}
