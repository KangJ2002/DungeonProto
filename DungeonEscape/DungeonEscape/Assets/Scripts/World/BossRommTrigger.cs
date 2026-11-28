using UnityEngine;

// 보스방 입구에서 3m 안쪽부터 방 끝까지 덮는 Trigger 상자.
// 플레이어가 처음 들어오면: 입구 문 닫기 → "지금 방 4" 알리기 → 보스 깨우기
// 체력은 건드리지 않는다 (방 1에서 깎인 체력 그대로 보스전).
public class BossRoomTrigger : MonoBehaviour
{
    public GateDoor entranceDoor;
    public BossController boss;       // ★ 14

    bool triggered;   // 한 번만

    void OnTriggerEnter(Collider other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        triggered = true;

        entranceDoor.Close();
        GameManager.Instance.EnterBossRoom();
        boss.Wake();                  // ★ 14
    }
}