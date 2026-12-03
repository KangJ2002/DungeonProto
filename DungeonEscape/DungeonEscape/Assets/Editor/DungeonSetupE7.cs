using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// E7 자동 설정: 메뉴 Dungeon → E7 방 늘리기·몬스터 재배치
// 방 길이를 약 3배로 늘린 뒤 모든 것을 새 크기에 맞게 다시 놓는다.
// 1) E1: 던전 다시 만들기 (방 3 단상 포함) + 보스방 쪽 옮기기 + NavMesh 굽기
// 2) E2: 방마다 열쇠·문·물약·입장 트리거·시작 위치
// 3) E4: 방 2 가시 (구역 1·2)
// 4) 아래 표대로 구역마다 몬스터 한 무리씩 (방 1: 9, 방 2: 12, 방 3: 16)
// 5) 보스가 함께 소환할 빠른 해골 연결 → 씬 저장
public static class DungeonSetupE7
{
    enum Kind { Ranged, Fast, Shield, Wisp }

    // 몬스터 한 마리: 종류, 구역 번호, 구역 가운데 기준 위치 (x, 높이, z)
    struct Spawn
    {
        public Kind kind; public int zone; public Vector3 offset;
        public Spawn(Kind k, int z, float x, float y, float dz) { kind = k; zone = z; offset = new Vector3(x, y, dz); }
    }

    const float P = LevelBuilder.PlatformH;   // 단상 높이 2.5
    const float FlyY = 4f;                    // 도깨비불 시작 높이

    // 방 1 (연습): 원거리 해골·도깨비불만. 구역 0 → 2로 갈수록 많아짐 (2 → 3 → 4)
    static readonly Spawn[] Room1 =
    {
        new Spawn(Kind.Ranged, 0, -5f, 0f, -8f), new Spawn(Kind.Ranged, 0, 5f, 0f, -8f),
        new Spawn(Kind.Ranged, 1, -6f, 0f, -3f), new Spawn(Kind.Ranged, 1, 6f, 0f, -3f), new Spawn(Kind.Wisp, 1, 0f, FlyY, 0f),
        new Spawn(Kind.Ranged, 2, -6f, 0f, 0f), new Spawn(Kind.Ranged, 2, 6f, 0f, 0f), new Spawn(Kind.Ranged, 2, 0f, 0f, -8f),
        new Spawn(Kind.Wisp, 2, 0f, FlyY, 4f),
    };

    // 방 2: 빠른 해골 첫 등장 → 가시 구역(1·2)에서 원거리와 섞임 (3 → 4 → 5)
    static readonly Spawn[] Room2 =
    {
        new Spawn(Kind.Fast, 0, -6f, 0f, 2f), new Spawn(Kind.Fast, 0, 6f, 0f, 2f), new Spawn(Kind.Fast, 0, 0f, 0f, -6f),
        new Spawn(Kind.Fast, 1, -8f, 0f, -6f), new Spawn(Kind.Fast, 1, 8f, 0f, -6f),
        new Spawn(Kind.Ranged, 1, -10f, 0f, -10f), new Spawn(Kind.Ranged, 1, 10f, 0f, -10f),
        new Spawn(Kind.Fast, 2, -8f, 0f, 0f), new Spawn(Kind.Fast, 2, 8f, 0f, 0f), new Spawn(Kind.Fast, 2, 0f, 0f, -8f),
        new Spawn(Kind.Ranged, 2, -10f, 0f, -10f), new Spawn(Kind.Ranged, 2, 10f, 0f, -10f),
    };

    // 방 3: 전부 섞임. 구역 1·3은 양쪽 단상 위에 원거리 해골 (4 → 4 → 4 → 4)
    static readonly Spawn[] Room3 =
    {
        new Spawn(Kind.Shield, 0, -3f, 0f, -4f), new Spawn(Kind.Shield, 0, 3f, 0f, -4f),
        new Spawn(Kind.Fast, 0, -7f, 0f, -8f), new Spawn(Kind.Fast, 0, 7f, 0f, -8f),
        new Spawn(Kind.Ranged, 1, -12.5f, P, -3f), new Spawn(Kind.Ranged, 1, 12.5f, P, 3f),
        new Spawn(Kind.Fast, 1, -5f, 0f, 0f), new Spawn(Kind.Fast, 1, 5f, 0f, 0f),
        new Spawn(Kind.Shield, 2, 0f, 0f, -4f), new Spawn(Kind.Ranged, 2, -8f, 0f, -9f),
        new Spawn(Kind.Wisp, 2, 0f, FlyY, 0f), new Spawn(Kind.Fast, 2, 8f, 0f, -9f),
        new Spawn(Kind.Ranged, 3, -12.5f, P, 0f), new Spawn(Kind.Ranged, 3, 12.5f, P, 0f),
        new Spawn(Kind.Shield, 3, -3f, 0f, -6f), new Spawn(Kind.Shield, 3, 3f, 0f, -6f),
    };

    [MenuItem("Dungeon/E7 방 늘리기·몬스터 재배치")]
    static void Run()
    {
        DungeonSetupE1.Run();          // 던전 + NavMesh (저장 포함)
        DungeonSetupE2.Run();          // 방 관리·열쇠·문·물약 (저장 포함)
        DungeonSetupE4.PlaceSpikes();  // 방 2 가시

        PlaceRoom("Enemies_Room1", LevelBuilder.Room1, Room1);
        PlaceRoom("Enemies_Room2", LevelBuilder.Room2, Room2);
        PlaceRoom("Enemies_Room3", LevelBuilder.Room3, Room3);

        // 보스가 함께 소환할 빠른 해골
        GameObject boss = Root("Boss");
        if (boss != null)
        {
            var bc = boss.GetComponent<BossController>();
            bc.meleeSummonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MeleeEnemy.prefab");
            EditorUtility.SetDirty(bc);
        }

        DungeonSetupE8.Run();          // 던전을 다시 만들면 장식이 지워지므로 다시 놓기 (NavMesh도 다시 구움)

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("E7 완료: 방을 늘리고 몬스터를 구역별로 다시 놓고 씬을 저장했습니다. (방 1: 9, 방 2: 12, 방 3: 16)");
    }

    static void PlaceRoom(string parentName, LevelBuilder.RoomInfo r, Spawn[] table)
    {
        GameObject parent = Root(parentName);
        if (parent == null) { parent = new GameObject(parentName); }
        parent.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        foreach (Transform c in parent.transform.Cast<Transform>().ToArray())
            Object.DestroyImmediate(c.gameObject);

        var prefabs = new System.Collections.Generic.Dictionary<Kind, GameObject>
        {
            { Kind.Ranged, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GroundEnemy.prefab") },
            { Kind.Fast,   AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/MeleeEnemy.prefab") },
            { Kind.Shield, AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/ShieldEnemy.prefab") },
            { Kind.Wisp,   AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FlyingEnemy.prefab") },
        };

        var count = new System.Collections.Generic.Dictionary<Kind, int>();
        foreach (Spawn s in table)
        {
            count[s.kind] = count.TryGetValue(s.kind, out int n) ? n + 1 : 1;
            var e = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[s.kind], parent.transform);
            e.name = s.kind + "_" + count[s.kind] + "_구역" + s.zone;
            Vector3 pos = new Vector3(s.offset.x, s.offset.y, LevelBuilder.ZoneZ(r, s.zone) + s.offset.z);
            e.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));   // 입구(+Z) 쪽을 봄

            if (s.kind == Kind.Wisp)
            {
                var f = e.GetComponent<FlyingEnemy>();
                f.roomCenter = new Vector3(0f, 0f, r.CenterZ);                // 이 방 안에서만 날기
                f.roomHalfSize = new Vector2(r.halfW - 1f, r.length / 2f - 1f);
                f.maxY = r.ceiling - 0.45f;
            }
        }
    }

    static GameObject Root(string name)
    {
        return EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);
    }
}
