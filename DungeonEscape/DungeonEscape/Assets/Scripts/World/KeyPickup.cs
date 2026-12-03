using UnityEngine;

// 열쇠: 빙글빙글 돌고 위아래로 둥둥 뜬다.
// 플레이어가 Trigger 구(반지름 1.2) 안에 들어오면 줍는다.
public class KeyPickup : MonoBehaviour
{
    public float spinSpeed = 90f;     // 1초에 90도 회전
    public float bobHeight = 0.15f;   // 위아래 폭
    public float bobSpeed = 2f;       // 위아래 빠르기

    public RoomManager room;          // 이 열쇠가 속한 방

    Vector3 startPos;

    // 켜지는 순간의 위치를 기준으로 둥둥
    void OnEnable()
    {
        startPos = transform.position;
    }

    void Update()
    {
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    // Is Trigger 콜라이더에 무언가 들어오면 Unity가 자동으로 부름
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;   // 플레이어만

        room.PickUpKey();
        AudioManager.Play2D(SoundId.KeyPickup);
        gameObject.SetActive(false);               // 열쇠 사라짐
    }
}