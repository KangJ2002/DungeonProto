using UnityEngine;

// 보스방 문: 코드에서 Open() / Close()로 여닫는다.
// - 입구 문: 처음엔 열림(Start Open 체크) → 보스방에 들어가면 닫힘
// - 출구 문: 처음엔 닫힘 → 보스가 죽으면 열림 (GameManager.OnBossDefeated)
// 씬에는 "닫힌 위치"에 놓아 둔다. 열림 = 그 위치에서 위로 Open Height만큼.
public class GateDoor : MonoBehaviour
{
    public bool startOpen = false;   // 처음에 열려 있을지
    public float moveSpeed = 3f;     // 1초에 3m (약 1초 만에 열리고 닫힘)
    public float openHeight = 3.3f;  // 열릴 때 올라가는 높이

    Vector3 closedPos;
    Vector3 openPos;
    bool isOpen;

    void Awake()
    {
        closedPos = transform.position;
        openPos = closedPos + Vector3.up * openHeight;
        isOpen = startOpen;
        if (startOpen) transform.position = openPos;   // 처음부터 열린 자리에
    }

    void Update()
    {
        Vector3 target = isOpen ? openPos : closedPos;
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
    }

    // 상태가 바뀔 때만 소리 (이미 열려 있는데 또 열기 → 소리 없음)
    public void Open()
    {
        if (!isOpen) AudioManager.Play(SoundId.DoorOpen, transform.position);
        isOpen = true;
    }

    public void Close()
    {
        if (isOpen) AudioManager.Play(SoundId.DoorClose, transform.position);
        isOpen = false;
    }
}