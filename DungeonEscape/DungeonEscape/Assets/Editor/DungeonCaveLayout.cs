using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using L = LevelBuilder;

// 동굴 던전의 몬스터 배치표 (DungeonCaveSetup이 부름)
// 칸(40m)마다 한 무리 3~4마리가 칸 가운데에 3m 간격으로 뭉쳐 있다.
// 무리 안에서는 표에 적은 순서대로 앞줄(입구 쪽) → 뒷줄. 근접·방패병을 앞에, 원거리·도깨비불을 뒤에 적는다
// → 휘어진 동굴의 실제 위치로 바꿔서 놓는다 (LevelBuilder.ZonePoint)
public static class DungeonCaveLayout
{
    // Bomber = 자폭 해골, Sniper = 저격 해골, Necro = 강령술사 해골
    enum Kind { Ranged, Fast, Shield, Wisp, Bomber, Sniper, Necro }

    struct Spawn
    {
        public Kind kind; public int zone; public Vector3 offset;
        public Spawn(Kind k, int z, float x, float y, float dz) { kind = k; zone = z; offset = new Vector3(x, y, dz); }
    }

    const float FlyY = 4f;    // 도깨비불 시작 높이
    const float Gap = 3f;     // 무리 안 몬스터 사이 거리

    // 무리 자리 (칸 가운데 기준 옆, 앞뒤): 앞줄 = 절반(올림), 뒷줄 = 나머지. 줄마다 3m 간격으로 가운데 맞춤
    // 예) 5마리 = 앞 3 + 뒤 2, 6마리 = 앞 3 + 뒤 3
    static Vector2 Slot(int index, int count)
    {
        int front = (count + 1) / 2;
        bool isFront = index < front;
        int inRow = isFront ? index : index - front;
        int rowCount = isFront ? front : count - front;
        float x = (inRow - (rowCount - 1) / 2f) * Gap;
        return new Vector2(x, isFront ? Gap / 2f : -Gap / 2f);
    }

    // 한 칸의 무리: 종류를 앞줄부터 적으면 자리를 채워 줌
    static IEnumerable<Spawn> Group(int zone, params Kind[] kinds)
    {
        for (int i = 0; i < kinds.Length; i++)
        {
            Vector2 s = Slot(i, kinds.Length);
            yield return new Spawn(kinds[i], zone, s.x, kinds[i] == Kind.Wisp ? FlyY : 0f, s.y);
        }
    }

    // 구역 1 (연습): 원거리 해골·도깨비불 + 자폭 해골 (5 / 5 / 5 = 15). 맨 처음 무리는 원거리 해골만 (도깨비불 없음)
    static readonly Spawn[] Room1 = Group(0, Kind.Ranged, Kind.Ranged, Kind.Ranged, Kind.Ranged, Kind.Ranged)
        .Concat(Group(1, Kind.Bomber, Kind.Ranged, Kind.Ranged, Kind.Ranged, Kind.Wisp))
        .Concat(Group(2, Kind.Bomber, Kind.Bomber, Kind.Ranged, Kind.Ranged, Kind.Wisp)).ToArray();

    // 구역 2: 빠른 해골 → 저격 해골 → 강령술사 (5 / 6 / 6 = 17)
    static readonly Spawn[] Room2 = Group(0, Kind.Fast, Kind.Fast, Kind.Fast, Kind.Fast, Kind.Fast)
        .Concat(Group(1, Kind.Fast, Kind.Fast, Kind.Fast, Kind.Sniper, Kind.Ranged, Kind.Ranged))
        .Concat(Group(2, Kind.Bomber, Kind.Fast, Kind.Fast, Kind.Ranged, Kind.Necro, Kind.Sniper)).ToArray();

    // 구역 3: 전부 섞임 (6 / 6 / 6 / 6 = 24). 앞줄 3 = 근접, 뒷줄 3 = 원거리
    static readonly Spawn[] Room3 = Group(0, Kind.Shield, Kind.Shield, Kind.Fast, Kind.Fast, Kind.Ranged, Kind.Ranged)
        .Concat(Group(1, Kind.Fast, Kind.Bomber, Kind.Fast, Kind.Ranged, Kind.Sniper, Kind.Ranged))
        .Concat(Group(2, Kind.Shield, Kind.Fast, Kind.Bomber, Kind.Necro, Kind.Wisp, Kind.Ranged))
        .Concat(Group(3, Kind.Shield, Kind.Shield, Kind.Bomber, Kind.Sniper, Kind.Necro, Kind.Ranged)).ToArray();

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
            { Kind.Bomber, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BomberEnemy.prefab") },
            { Kind.Sniper, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/SniperEnemy.prefab") },
            { Kind.Necro,  AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/NecromancerEnemy.prefab") },
        };

        // 도깨비불이 날 수 있는 상자 = 이 구역 전체 (벽은 도깨비불이 스스로 피함)
        DungeonCaveSetup.RoomXRange(r, out float minX, out float maxX);

        var count = new Dictionary<Kind, int>();
        foreach (Spawn s in table)
        {
            count[s.kind] = count.TryGetValue(s.kind, out int n) ? n + 1 : 1;
            var e = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[s.kind], parent.transform);
            e.name = s.kind + "_" + count[s.kind] + "_칸" + s.zone;

            Vector3 pos = L.ZonePoint(r, s.zone, s.offset.x, s.offset.y, s.offset.z, 1.8f);
            Quaternion look = Quaternion.LookRotation(-L.Forward(pos.z));        // 입구 쪽을 봄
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
