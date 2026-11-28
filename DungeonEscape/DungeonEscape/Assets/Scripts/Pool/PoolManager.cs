using UnityEngine;

// 모든 풀을 한곳에 모아 두는 관리자.
public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance;

    [Header("투사체")]
    public SimplePool fireball;
    public SimplePool enemyOrb;
    public SimplePool bossOrb;

    [Header("보스")]
    public SimplePool floorBlast;
    public SimplePool wisp;

    [Header("효과")]
    public SimplePool fireballHit;
    public SimplePool enemyOrbHit;
    public SimplePool teleportFlash;
    public SimplePool aoeBlast;
    public SimplePool floorBlastBoom;
    public SimplePool weakSpark;
    public SimplePool shieldBreak;
    public SimplePool boneDust;      // ★ 18: 해골이 사라질 때 뼛가루

    void Awake()
    {
        Instance = this;
    }
}