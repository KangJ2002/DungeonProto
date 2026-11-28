using UnityEngine;

// 방 입구에서 3m 안쪽부터 방 끝까지 덮는 Trigger 상자.
// 플레이어가 처음 들어오면 그 방의 RoomManager.Enter() → 입구 문 닫힘 + 체크포인트
public class RoomEntryTrigger : MonoBehaviour
{
    public RoomManager room;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) room.Enter();
    }
}
