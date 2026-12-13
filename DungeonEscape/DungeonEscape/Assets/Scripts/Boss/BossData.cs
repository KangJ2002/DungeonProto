using UnityEngine;

// 보스(감옥의 파수꾼) 수치 데이터 파일의 틀
[CreateAssetMenu(menuName = "Dungeon/Boss Data", fileName = "BossData")]
public class BossData : ScriptableObject
{
    [Header("기본")]
    public string bossName = "감옥의 파수꾼";
    public int maxHealth = 7000;
    public float moveSpeed = 2f;
    public float bodyRadius = 1.2f;
    public float stopDistance = 2f;

    [Header("시간 (뒤에 2가 붙은 것 = 2페이즈)")]
    public float wakeTime = 1.5f;
    public float attackInterval = 2f;
    public float attackInterval2 = 1.3f;
    public float telegraphTime = 1f;
    public float telegraphTime2 = 0.7f;
    public float roarTime = 1f;

    [Header("기준선 (체력 비율) — 75% 소환 → 50% 2페이즈 → 35% 소환")]
    public float summonRatio1 = 0.75f;
    public float phase2Ratio = 0.5f;
    public float summonRatio2 = 0.35f;

    [Header("소환 · 보호막")]
    public int summonCount = 3;
    public int summonCount2 = 4;
    public int summonMelee = 1;          // 75% 때 함께 소환하는 빠른 해골 수
    public int summonMelee2 = 2;         // 35% 때 (2페이즈)
    public float summonDistance = 3f;
    public float summonHeight = 4f;
    public float shieldBlastIntervalMult = 2f;

    [Header("장판")]
    public int blastCount = 3;
    public int blastCount2 = 5;
    public float blastRadius = 2.5f;
    public float blastWarn = 1.8f;
    public float blastWarn2 = 1.4f;
    public int blastDamage = 20;
    public float blastRandomRange = 6f;
    public float blastMinGap = 2f;

    [Header("탄막")]
    public int fanCount = 5;
    public int fanCount2 = 7;
    public float fanSpreadDeg = 60f;
    public float fanSpeed = 12f;
    public int fanDamage = 10;
    public float fanRange = 40f;
    public float fanRepeatDelay = 0.5f;

    [Header("돌진")]
    public float chargeTelegraph = 1.6f;     // 돌진 예고 시간 (1페이즈)
    public float chargeTelegraph2 = 1.2f;    //               (2페이즈)
    [Range(0f, 1f)] public float chargeTrackRatio = 0.6f;   // 예고 중 앞의 이만큼은 플레이어를 따라 방향을 바꿈, 그 뒤 고정
    public float chargeSpeed = 14f;          // 돌진 빠르기 (초당 m)
    public float chargeMaxDistance = 14f;    // 가장 멀리 달리는 거리 (이 안에 벽이 있으면 부딪힘)
    public float chargeLineWidth = 2.4f;     // 바닥 예고선 폭 (보스 몸 폭)
    public int chargeDamage = 25;
    public float chargeKnockback = 3f;       // 맞으면 밀려나는 거리 (m)

    [Header("약점 노출")]
    public float weakTime = 3f;
    public int weakDamageMult = 3;

    [Header("죽음 (래그돌)")]
    public float ragdollForce = 30f;     // 맞은 방향으로 미는 힘
    public float corpseTime = 4f;        // 무너진 뒤 사라질 때까지

    [Header("색")]
    public Color glowNormal = new Color(0.749f, 0.902f, 1f);
    public Color glowPhase2 = new Color(0.302f, 1f, 0.416f);
    public Color weakColor  = new Color(1f, 0.769f, 0f);
}