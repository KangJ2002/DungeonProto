using UnityEngine;

// 방 출구 문: 그 방 열쇠를 가진 플레이어가 3m 안에 오면 위로 올라가 열린다.
// 문 오브젝트 전체(충돌 상자 포함)가 같이 올라가므로 지나갈 수 있게 된다.
public class Door : MonoBehaviour
{
    public float openDistance = 3f;   // 이만큼 가까우면 열림
    public float openSpeed = 1.5f;    // 1초에 1.5m 올라감
    public float openHeight = 3.3f;   // 이만큼 올라가면 멈춤 (문 구멍 높이 3.2보다 조금 더)
    public GameObject lockVisual;     // 자물쇠 (열릴 때 숨김)
    public RoomManager room;          // 어느 방의 열쇠가 필요한지

    Transform player;
    Vector3 closedPos;
    bool opening;

    void Start()
    {
        player = GameObject.FindWithTag("Player").transform;
        closedPos = transform.position;
    }

    void Update()
    {
        // 아직 안 열렸고, 열쇠가 있고, 가까우면 → 열기 시작
        if (!opening && room.HasKey &&
            Vector3.Distance(player.position, transform.position) < openDistance)
        {
            opening = true;
            AudioManager.Play(SoundId.DoorOpen, transform.position);
            if (lockVisual != null) lockVisual.SetActive(false);
        }

        // 여는 중이면 목표 높이까지 조금씩 올라감
        if (opening)
        {
            Vector3 openPos = closedPos + Vector3.up * openHeight;
            transform.position = Vector3.MoveTowards(transform.position, openPos, openSpeed * Time.deltaTime);
        }
    }
}