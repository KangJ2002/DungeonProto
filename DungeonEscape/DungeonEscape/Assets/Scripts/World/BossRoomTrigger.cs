using UnityEngine;

// 보스방 입구에서 3m 안쪽부터 방 끝까지 덮는 Trigger 상자.
// 플레이어가 들어오면: 입구 문 닫기 → "지금 방 4" 알리기 → 보스 깨우기
// 체력은 건드리지 않는다 (앞 방에서 깎인 체력 그대로 보스전).
// 문이 닫히기 전에 복도로 되돌아 나가면 문을 다시 연다 (복도에 갇히지 않게)
public class BossRoomTrigger : MonoBehaviour
{
    public GateDoor entranceDoor;
    public BossController boss;

    bool triggered;
    Transform player;

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered || !other.CompareTag("Player")) return;
        triggered = true;

        entranceDoor.Close();
        GameManager.Instance.EnterBossRoom();
        boss.Wake();                  // 이미 깨어 있으면 아무 일도 안 함
    }

    void Update()
    {
        // 보스가 살아 있는데 입구 밖으로 나가 있으면 → 문을 열고 다시 들어올 수 있게
        if (triggered && boss.IsAlive && player.position.z > entranceDoor.transform.position.z)
        {
            entranceDoor.Open();
            triggered = false;
        }
    }
}
