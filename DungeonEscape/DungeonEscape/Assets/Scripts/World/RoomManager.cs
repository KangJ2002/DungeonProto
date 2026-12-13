using System.Collections.Generic;
using UnityEngine;

// 방 하나의 진행 관리 (방 1·2·3에 하나씩)
// - 들어오면(Enter): 입구 문 닫기 + "지금 이 방" 저장(체크포인트)
// - 들어온 뒤 이 방 몬스터를 다 잡으면: 열쇠 + 물약 등장
// - 열쇠를 주우면 HasKey → 출구 문(Door)이 열린다
// - 체크포인트로 더 뒤 방에서 시작하면, 앞 방들은 SkipAsCleared()로 "이미 깬 방" 처리
// - 칸(무리)마다: 그 무리를 다 잡으면 마지막으로 쓰러진 자리에 마법서(강화 고르기)
//   고르지 않고 지나갔다가 뒤 구역에서 다시 시작해도 그 칸 가운데에 다시 나옴. 이미 고른 무리는 다시 안 나옴
public class RoomManager : MonoBehaviour
{
    // 씬에 있는 모든 방 (방 번호로 찾기용)
    static readonly List<RoomManager> all = new List<RoomManager>();
    public static IReadOnlyList<RoomManager> All => all;
    public static RoomManager Get(int number) => all.Find(r => r.roomNumber == number);

    [Header("방")]
    public int roomNumber = 1;

    // 구역마다 몬스터 체력 배율 (난이도 배율과 곱함). [0]은 안 씀, 구역 1·2·3
    static readonly float[] AreaHealth = { 1f, 1f, 1.5f, 2f };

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

    // 칸(무리)별 정보 — 몬스터가 처음 놓인 깊이(z)로 몇 번째 칸인지 정함
    LevelBuilder.RoomInfo info;
    int[] zoneOf;             // 몬스터마다 칸 번호
    int[] zoneTotal;          // 칸마다 몬스터 수
    int[] zoneAlive;          // 칸마다 살아 있는 수 (매 프레임 다시 셈)
    bool[] zoneDone;          // 칸을 다 잡았는지
    Vector3[] lastPos;        // 몬스터마다 살아 있을 때 마지막 위치
    bool[] wasAlive;
    Vector3[] lastDeath;      // 칸마다 마지막으로 쓰러진 자리 (마법서 자리)

    void Awake()
    {
        all.Add(this);
        enemies = enemiesParent != null ? enemiesParent.GetComponentsInChildren<EnemyBase>() : new EnemyBase[0];
        RemainingEnemies = enemies.Length;
        float areaMult = AreaHealth[Mathf.Clamp(roomNumber, 0, AreaHealth.Length - 1)];
        foreach (EnemyBase e in enemies) e.SetAreaHealth(areaMult);
        if (key != null) key.SetActive(false);
        if (potion != null) potion.SetActive(false);
        player = GameObject.FindWithTag("Player").transform;
        SetupZones();
    }

    void SetupZones()
    {
        info = roomNumber == 1 ? LevelBuilder.Room1 : roomNumber == 2 ? LevelBuilder.Room2 : LevelBuilder.Room3;
        int zones = LevelBuilder.ZoneCount(info);
        zoneOf = new int[enemies.Length];
        zoneTotal = new int[zones];
        zoneAlive = new int[zones];
        zoneDone = new bool[zones];
        lastDeath = new Vector3[zones];
        lastPos = new Vector3[enemies.Length];
        wasAlive = new bool[enemies.Length];
        for (int i = 0; i < enemies.Length; i++)
        {
            Vector3 p = enemies[i].transform.position;
            zoneOf[i] = Mathf.Clamp(Mathf.FloorToInt((info.zTop - p.z) / LevelBuilder.ZoneLen), 0, zones - 1);
            zoneTotal[zoneOf[i]]++;
            lastPos[i] = p;
            wasAlive[i] = true;
        }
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

        // 아직 강화를 안 고른 무리는 그 칸 가운데에 마법서를 다시 둠
        for (int z = 0; z < zoneTotal.Length; z++)
        {
            zoneDone[z] = true;
            if (zoneTotal[z] > 0) SpawnBook(z, LevelBuilder.ZonePoint(info, z, 0f, 0f, 0f));
        }
    }

    // 마법서 (이 무리 강화를 이미 골랐으면 안 나옴)
    void SpawnBook(int zone, Vector3 at)
    {
        int key = Upgrades.GroupKey(roomNumber, zone);
        if (Upgrades.Claimed(key)) return;
        UpgradeBook.Create(FloorUnder(at), key);
    }

    // 쓰러진 자리 바로 아래의 바닥 (단상·다리 위면 그 위). 그 근처의 걸을 수 있는 곳으로 살짝 옮김
    static Vector3 FloorUnder(Vector3 p)
    {
        int env = LayerMask.GetMask("Environment");
        if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 20f, env, QueryTriggerInteraction.Ignore))
            p = hit.point;
        else
            p.y = 0f;
        if (UnityEngine.AI.NavMesh.SamplePosition(p, out UnityEngine.AI.NavMeshHit nav, 3f, UnityEngine.AI.NavMesh.AllAreas))
            p = nav.position;
        return p;
    }

    // 칸마다 살아 있는 수를 세고, 방금 다 잡힌 칸에는 마법서
    void UpdateZones()
    {
        System.Array.Clear(zoneAlive, 0, zoneAlive.Length);
        for (int i = 0; i < enemies.Length; i++)
        {
            EnemyBase e = enemies[i];
            bool alive = e != null && e.IsAlive;
            if (alive) { zoneAlive[zoneOf[i]]++; lastPos[i] = e.transform.position; }
            else if (wasAlive[i]) lastDeath[zoneOf[i]] = lastPos[i];   // 방금 쓰러짐 → 그 자리 기억
            wasAlive[i] = alive;
        }
        for (int z = 0; z < zoneTotal.Length; z++)
        {
            if (zoneDone[z] || zoneTotal[z] == 0 || zoneAlive[z] > 0) continue;
            zoneDone[z] = true;
            SpawnBook(z, lastDeath[z]);
        }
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

        UpdateZones();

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
        }
    }

    // KeyPickup이 부름
    public void PickUpKey()
    {
        HasKey = true;
    }
}
