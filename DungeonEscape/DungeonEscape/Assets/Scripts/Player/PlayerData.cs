using UnityEngine;

// 플레이어 수치 데이터 파일의 "틀"
// MonoBehaviour(오브젝트에 붙이는 것)가 아니라 ScriptableObject(파일로 저장되는 것)다.
// 아래 줄 덕분에 Project 창 우클릭 → Create → Dungeon → Player Data 메뉴가 생긴다.
[CreateAssetMenu(menuName = "Dungeon/Player Data", fileName = "PlayerData")]
public class PlayerData : ScriptableObject
{
    [Header("체력")]
    public int maxHealth = 100;

    [Header("이동")]
    public float moveSpeed = 5f;         // 1초에 5m 걷기
    public float jumpHeight = 1.5f;      // 점프 높이 1.5m
    public float gravity = 25f;          // 중력 (클수록 빨리 떨어짐)

    [Header("순간이동")]
    public float teleportDistance = 5f;  // 최대 5m
    public float teleportCooldown = 3f;  // 한 번 쓰면 3초 기다림
}