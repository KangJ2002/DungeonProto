using System.Collections.Generic;
using UnityEngine;

// 방 하나의 진행 관리 (방 1·2·3에 하나씩)
// - 들어오면(Enter): 입구 문 닫기 + "지금 이 방" 저장(체크포인트)
// - 들어온 뒤 이 방 몬스터를 다 잡으면: 열쇠 + 물약 등장
// - 열쇠를 주우면 HasKey → 출구 문(Door)이 열린다
// - 체크포인트로 더 뒤 방에서 시작하면, 앞 방들은 SkipAsCleared()로 "이미 깬 방" 처리
// - 다 잡으면 마법서(강화 고르기)도 나옴. 고르지 않고 지나갔다가 뒤 구역에서 다시 시작해도 다시 나옴
public class RoomManager : MonoBehaviour
{
    // 씬에 있는 모든 방 (방 번호로 찾기용)
    static readonly List<RoomManager> all = new List<RoomManager>();
    public static IReadOnlyList<RoomManager> All => all;
    public static RoomManager Get(int number) => all.Find(r => r.roomNumber == number);

    [Header("방")]
    public int roomNumber = 1;

    [Header("연결")]
    public Transform enemiesParent;    // 이 방 몬스터들의 부모
    public GameObject key;             // 이 방 열쇠 (처음엔 꺼 둠)
    public GameObject potion;          // 방을 깨면 나오는 물약 (없어도 됨)
    public GateDoor entranceDoor;      // 들어오면 닫히는 입구 문 (방 1은 없음)
    public Transform spawnPoint;       // 이 방부터 다시 시작할 때 서는 곳 (방 1은 없음 = 처음 자리)

    public bool Entered { get; private set; }     // 들어왔는지
    public bool Cleared { get; private set; }     // 다 잡았는지
    public bool KeySpawned { get; private set; }  // 열쇠가 나타났는지
    public bool HasKey { get; private set; }      // 열쇠를 주웠는지
    public int RemainingEnemies { get; private set; }

    EnemyBase[] enemies;
    Transform player;

    void Awake()
    {
        all.Add(this);
        enemies = enemiesParent != null ? enemiesParent.GetComponentsInChildren<EnemyBase>() : new EnemyBase[0];
        RemainingEnemies = enemies.Length;
        if (key != null) key.SetActive(false);
        if (potion != null) potion.SetActive(false);
        player = GameObject.FindWithTag("Player").transform;
    }

    void OnDestroy()
    {
        all.Remove(this);
    }

    // 플레이어가 방에 들어왔을 때 (RoomEntryTrigger가 부름. 방 1은 GameManager가 시작할 때 부름)
    public void Enter()
    {
        if (Entered) return;
        Entered = true;
        if (entranceDoor != null) entranceDoor.Close();
        GameManager.Instance.EnterRoom(roomNumber);
    }

    // 뒤 방부터 다시 시작할 때: 이 방은 이미 깬 것으로 (몬스터 끄기, 열쇠 보유 → 출구 문 열 수 있음)
    public void SkipAsCleared()
    {
        Entered = Cleared = KeySpawned = HasKey = true;
        RemainingEnemies = 0;
        if (enemiesParent != null) enemiesParent.gameObject.SetActive(false);
        SpawnBook();                                   // 아직 강화를 안 골랐으면 마법서를 다시 둠
    }

    // 물약 옆(없으면 이 오브젝트 자리)에 마법서. 이 구역 강화를 이미 골랐으면 안 나옴
    void SpawnBook()
    {
        if (Upgrades.Claimed(roomNumber)) return;
        Vector3 at = potion != null ? potion.transform.position - Vector3.right * 2.5f : transform.position;
        at.y = 0f;
        UpgradeBook.Create(at, roomNumber);
    }

    void Update()
    {
        if (Cleared) return;

        // 문이 닫히기 전에 입구 밖(복도)으로 되돌아 나갔으면 → 문을 다시 열고 "아직 안 들어옴"으로
        // (복도에 갇히거나, 방 안에 들어가지 못하는 일이 없게)
        if (Entered && entranceDoor != null && player.position.z > entranceDoor.transform.position.z)
        {
            entranceDoor.Open();
            Entered = false;
        }

        // 살아 있는 몬스터 세기 (죽고 사라진 것은 null)
        int alive = 0;
        foreach (EnemyBase e in enemies)
            if (e != null && e.IsAlive) alive++;
        RemainingEnemies = alive;

        // 들어온 뒤 다 잡았으면 → 열쇠 + 물약 (한 번만)
        if (Entered && alive == 0)
        {
            Cleared = KeySpawned = true;
            if (key != null) key.SetActive(true);
            if (potion != null) potion.SetActive(true);
            SpawnBook();
        }
    }

    // KeyPickup이 부름
    public void PickUpKey()
    {
        HasKey = true;
    }
}
