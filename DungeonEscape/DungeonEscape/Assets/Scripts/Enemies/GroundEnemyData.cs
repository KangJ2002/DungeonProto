using UnityEngine;

// 지상 몬스터 수치 데이터 파일의 틀
[CreateAssetMenu(menuName = "Dungeon/Ground Enemy Data", fileName = "GroundEnemyData")]
public class GroundEnemyData : ScriptableObject
{
    [Header("몸")]
    public int maxHealth = 60;
    public float moveSpeed = 3f;
    public float strafeSpeedRatio = 0.5f;

    [Header("거리")]
    public float detectRange = 15f;
    public float keepMin = 7f;
    public float keepMax = 12f;

    [Header("공격")]
    public float attackInterval = 2f;
    public float losReactionTime = 0.5f;

    [Header("죽음 (★ 18: 래그돌)")]
    public float ragdollForce = 8f;     // 맞은 방향으로 미는 힘
    public float corpseTime = 3f;       // 쓰러진 뒤 사라질 때까지
}