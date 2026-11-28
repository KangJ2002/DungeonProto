using UnityEngine;

// 도깨비불(비행 몬스터) 수치 데이터 파일의 틀
[CreateAssetMenu(menuName = "Dungeon/Flying Enemy Data", fileName = "FlyingEnemyData")]
public class FlyingEnemyData : ScriptableObject
{
    [Header("몸")]
    public int maxHealth = 30;
    public float radius = 0.4f;           // 몸 반지름 (지름 0.8)

    [Header("날기")]
    public float detectRange = 15f;       // 이 안에 플레이어가 오면 발견
    public float orbitRadius = 8f;        // 플레이어 주변을 도는 원의 반지름
    public float flySpeed = 4f;           // 나는 속도
    public float minHeight = 3f;          // 둥둥 떠다니는 높이 범위
    public float maxHeight = 5f;
    public float bobSpeed = 1.2f;         // 위아래로 오르내리는 빠르기

    [Header("공격")]
    public float attackInterval = 3f;     // 3초마다 쏨
    public float losReactionTime = 0.5f;  // 안 보이다가 다시 보이면 최소 0.5초 뒤에 쏨
}