using UnityEngine;

// 방 1 관리자
// - Enemies 아래 몬스터들이 모두 죽었는지 매 프레임 센다
// - 다 죽으면 꺼 두었던 열쇠를 켠다
// - 열쇠를 주웠는지 기억한다 (문이 물어봄)
public class Room1Manager : MonoBehaviour
{
    public static Room1Manager Instance;   // 어디서든 Room1Manager.Instance로 찾기

    [Header("연결")]
    public Transform enemiesParent;        // 씬의 Enemies (방 1 몬스터들의 부모)
    public GameObject key;                 // 열쇠 (처음엔 꺼 둠)

    public int RemainingEnemies { get; private set; }   // 남은 몬스터 수 (HUD가 읽음)
    public bool KeySpawned { get; private set; }        // 열쇠가 나타났는지
    public bool HasKey { get; private set; }            // 열쇠를 주웠는지

    EnemyBase[] enemies;

    void Awake()
    {
        Instance = this;
        // 시작할 때 Enemies 아래의 몬스터를 모두 모아 둠
        // (보스가 소환하는 도깨비불은 Pools 아래에서 나오므로 여기에 안 들어감)
        enemies = enemiesParent.GetComponentsInChildren<EnemyBase>();
        RemainingEnemies = enemies.Length;
        key.SetActive(false);
    }

    void Update()
    {
        // 살아 있는 몬스터 세기 (죽고 Destroy된 것은 null이 됨)
        int alive = 0;
        foreach (EnemyBase e in enemies)
            if (e != null && e.IsAlive) alive++;
        RemainingEnemies = alive;

        // 다 잡았으면 열쇠 등장 (한 번만)
        if (alive == 0 && !KeySpawned)
        {
            KeySpawned = true;
            key.SetActive(true);
        }
    }

    // 열쇠가 주워졌을 때 KeyPickup이 부름
    public void PickUpKey()
    {
        HasKey = true;
    }
}