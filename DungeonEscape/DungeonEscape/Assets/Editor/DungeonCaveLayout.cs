using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using L = LevelBuilder;

// 동굴 던전의 몬스터 배치표 (DungeonCaveSetup이 부름)
// 칸(30m)마다 한 무리. 위치는 "칸 가운데 기준": 옆(+오른쪽), 높이, 앞뒤(+입구 쪽)
// → 휘어진 동굴의 실제 위치로 바꿔서 놓는다 (LevelBuilder.ZonePoint). 벽에 너무 붙으면 안쪽으로 당김
public static class DungeonCaveLayout
{
    enum Kind { Ranged, Fast, Shield, Wisp }

    struct Spawn
    {
        public Kind kind; public int zone; public Vector3 offset;
        public Spawn(Kind k, int z, float x, float y, float dz) { kind = k; zone = z; offset = new Vector3(x, y, dz); }
    }

    const float P = -1f;      // 높이 칸에 P = "방 3 단상 위" (옆이 -면 왼쪽 단상, +면 오른쪽 단상)
    const float FlyY = 4f;    // 도깨비불 시작 높이

    // 구역 1 (연습): 원거리 해골·도깨비불만 (2 → 3 → 4)
    static readonly Spawn[] Room1 =
    {
        new Spawn(Kind.Ranged, 0, -5f, 0f, -8f), new Spawn(Kind.Ranged, 0, 5f, 0f, -8f),
        new Spawn(Kind.Ranged, 1, -6f, 0f, -3f), new Spawn(Kind.Ranged, 1, 6f, 0f, -3f), new Spawn(Kind.Wisp, 1, 0f, FlyY, 0f),
        new Spawn(Kind.Ranged, 2, -6f, 0f, 0f), new Spawn(Kind.Ranged, 2, 6f, 0f, 0f), new Spawn(Kind.Ranged, 2, 0f, 0f, -8f),
        new Spawn(Kind.Wisp, 2, 0f, FlyY, 4f),
    };

    // 구역 2: 빠른 해골 첫 등장 → 가시 칸(1·2)에서 원거리와 섞임 (3 → 4 → 5)
    static readonly Spawn[] Room2 =
    {
        new Spawn(Kind.Fast, 0, -6f, 0f, 2f), new Spawn(Kind.Fast, 0, 6f, 0f, 2f), new Spawn(Kind.Fast, 0, 0f, 0f, -6f),
        new Spawn(Kind.Fast, 1, -8f, 0f, -6f), new Spawn(Kind.Fast, 1, 8f, 0f, -6f),
        new Spawn(Kind.Ranged, 1, -10f, 0f, -9f), new Spawn(Kind.Ranged, 1, 10f, 0f, -9f),
        new Spawn(Kind.Fast, 2, -8f, 0f, 0f), new Spawn(Kind.Fast, 2, 8f, 0f, 0f), new Spawn(Kind.Fast, 2, 0f, 0f, -8f),
        new Spawn(Kind.Ranged, 2, -10f, 0f, -9f), new Spawn(Kind.Ranged, 2, 10f, 0f, -9f),
    };

    // 구역 3: 전부 섞임. 칸 1·3은 양쪽 바위 단상 위에 원거리 해골 (4 → 4 → 4 → 4)
    static readonly Spawn[] Room3 =
    {
        new Spawn(Kind.Shield, 0, -3f, 0f, -4f), new Spawn(Kind.Shield, 0, 3f, 0f, -4f),
        new Spawn(Kind.Fast, 0, -7f, 0f, -8f), new Spawn(Kind.Fast, 0, 7f, 0f, -8f),
        new Spawn(Kind.Ranged, 1, -1f, P, -2f), new Spawn(Kind.Ranged, 1, 1f, P, 2f),
        new Spawn(Kind.Fast, 1, -5f, 0f, 0f), new Spawn(Kind.Fast, 1, 5f, 0f, 0f),
        new Spawn(Kind.Shield, 2, 0f, 0f, -4f), new Spawn(Kind.Ranged, 2, -8f, 0f, -8f),
        new Spawn(Kind.Wisp, 2, 0f, FlyY, 0f), new Spawn(Kind.Fast, 2, 8f, 0f, -8f),
        new Spawn(Kind.Ranged, 3, -1f, P, 0f), new Spawn(Kind.Ranged, 3, 1f, P, 0f),
        new Spawn(Kind.Shield, 3, -3f, 0f, -6f), new Spawn(Kind.Shield, 3, 3f, 0f, -6f),
    };

    public static void PlaceAll()
    {
        PlaceRoom("Enemies_Room1", L.Room1, Room1);
        PlaceRoom("Enemies_Room2", L.Room2, Room2);
        PlaceRoom("Enemies_Room3", L.Room3, Room3);
    }

    static void PlaceRoom(string parentName, L.RoomInfo r, Spawn[] table)
    {
        GameObject parent = EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == parentName);
        if (parent == null) parent = new GameObject(parentName);
        parent.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (Transform c in parent.transform.Cast<Transform>().ToArray())
            Object.DestroyImmediate(c.gameObject);

        var prefabs = new Dictionary<Kind, GameObject>
        {
            { Kind.Ranged, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GroundEnemy.prefab") },
            { Kind.Fast,   AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MeleeEnemy.prefab") },
            { Kind.Shield, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ShieldEnemy.prefab") },
            { Kind.Wisp,   AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FlyingEnemy.prefab") },
        };

        // 도깨비불이 날 수 있는 상자 = 이 구역 전체 (벽은 도깨비불이 스스로 피함)
        DungeonCaveSetup.RoomXRange(r, out float minX, out float maxX);

        var count = new Dictionary<Kind, int>();
        foreach (Spawn s in table)
        {
            count[s.kind] = count.TryGetValue(s.kind, out int n) ? n + 1 : 1;
            var e = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[s.kind], parent.transform);
            e.name = s.kind + "_" + count[s.kind] + "_칸" + s.zone;

            Vector3 pos;
            Quaternion look;
            if (s.offset.y == P)
            {
                // 단상 위: 단상 가운데에서 단상 방향으로 앞뒤 dz
                int side = s.offset.x < 0f ? -1 : 1;
                Quaternion q = DungeonCaveSetup.PlatformRotation(s.zone);
                pos = DungeonCaveSetup.PlatformCenter(s.zone, side) + q * new Vector3(0f, L.PlatformH, s.offset.z);
                look = q * Quaternion.Euler(0f, side < 0 ? 90f : -90f, 0f);     // 동굴 가운데를 봄
            }
            else
            {
                pos = L.ZonePoint(r, s.zone, s.offset.x, s.offset.y, s.offset.z, 1.8f);
                look = Quaternion.LookRotation(-L.Forward(pos.z));               // 입구 쪽을 봄
            }
            e.transform.SetPositionAndRotation(pos, look);

            if (s.kind == Kind.Wisp)
            {
                var f = e.GetComponent<FlyingEnemy>();
                f.roomCenter = new Vector3((minX + maxX) / 2f, 0f, r.CenterZ);
                f.roomHalfSize = new Vector2((maxX - minX) / 2f - 1f, r.length / 2f - 1f);
                f.maxY = (r == L.Room3 ? 6f : 4.6f);
                EditorUtility.SetDirty(f);
            }
        }
    }
}
