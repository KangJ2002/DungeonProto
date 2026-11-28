using UnityEngine;

// 근접 해골 수치 데이터 (빠른 해골 / 방패병이 각자 파일 하나씩)
[CreateAssetMenu(menuName = "Dungeon/Melee Enemy Data", fileName = "MeleeEnemyData")]
public class MeleeEnemyData : ScriptableObject
{
    [Header("몸")]
    public int maxHealth = 60;
    public float moveSpeed = 4.5f;
    public float turnSpeed = 540f;        // 1초에 몇 도 돌 수 있는지 (방패병은 느리게)
    public float detectRange = 15f;

    [Header("공격")]
    public float attackRange = 2f;        // 이 거리 안이면 공격 시작
    public float attackArc = 90f;         // 앞쪽 이 각도 안에 있어야 맞음 (좌우 45°씩)
    public float windup = 0.5f;           // 예고 시간 (칼을 들어 올리는 동안) → 끝나면 내려침
    public float afterStrike = 0.4f;      // 내려친 뒤 동작이 끝날 때까지
    public float restTime = 1f;           // 공격 뒤 쉬는 시간
    public int damage = 15;

    [Header("애니메이션")]
    public float clipImpactTime = 0.62f;  // 공격 클립에서 내려치는 순간 (초) → 예고 시간에 맞춰 재생 속도를 정함

    [Header("죽음")]
    public float ragdollForce = 8f;
    public float corpseTime = 3f;
}
