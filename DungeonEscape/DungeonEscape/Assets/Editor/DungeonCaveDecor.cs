using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using L = LevelBuilder;

// 동굴 구역별 장식 (DungeonCaveSetup이 부름) — "동굴 안에 자리 잡은 해골들의 거처"
//   구역 1 서재(책장·탁자·통) / 구역 2 창고(통·상자·자루·항아리) / 구역 3 무기고(무기걸이·통·상자)
// - 칸(30m)마다 양쪽 벽가에 2~3개. 앞면이 동굴 가운데를 보게 세우고, 실제 크기를 재서 벽에서 조금 띄움
// - 방 3의 단상 칸은 벽 쪽이 단상이라 놓지 않음. 횃불 바로 옆, 이미 놓인 바위·종유석·수정과 겹치는 자리도 피함
// - 바닥 장식은 보이지 않는 충돌 상자(Environment)를 붙여 막히게 (NavMesh는 DungeonCaveSetup이 나중에 굽는다)
public static class DungeonCaveDecor
{
    const string Fbx = "Assets/Models/fbx/";

    public static int Run(Transform root, List<Vector3> torchSpots)
    {
        int n = 0;
        n += Room(root, L.Room1, 11, new[] { "bookcaseFilled", "bookcaseWideFilled", "bookcase_broken", "tableMedium", "barrel" }, torchSpots, false);
        n += Room(root, L.Room2, 22, new[] { "barrel", "barrelDark", "crate", "crateDark", "lootSackA", "pots", "bucket" }, torchSpots, false);
        n += Room(root, L.Room3, 33, new[] { "weaponRack", "weaponRack", "barrel", "crateDark", "barrelDark" }, torchSpots, true);
        return n;
    }

    static int Room(Transform parent, L.RoomInfo r, int seed, string[] theme, List<Vector3> torches, bool platformRoom)
    {
        var rnd = new System.Random(seed);
        Transform group = new GameObject(r.name).transform;
        group.SetParent(parent, false);
        int count = 0;
        float[] slots = { -12f, -6.5f, -1.5f, 4f, 9f };

        for (int zone = 0; zone < L.ZoneCount(r); zone++)
        {
            if (platformRoom && zone % 2 == 1) continue;
            foreach (int side in new[] { -1, 1 })
            {
                List<float> free = slots.ToList();
                int want = 2 + rnd.Next(2);
                for (int k = 0; k < want && free.Count > 0; k++)
                {
                    int pick = rnd.Next(free.Count);
                    float dz = free[pick];
                    free.RemoveAt(pick);
                    float z = L.ZoneZ(r, zone) + dz;
                    if (L.HalfWidth(z) < 8f) continue;                       // 좁은 곳은 길을 막으니 건너뜀

                    string name = theme[rnd.Next(theme.Length)];
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx + name + ".fbx");
                    if (prefab == null) { Debug.LogWarning("장식 모델 없음: " + name); continue; }

                    // 길 방향과 수직인, 동굴 가운데를 향한 방향
                    Vector3 fwd = L.Forward(z);
                    Vector3 inward = new Vector3(-fwd.z, 0f, fwd.x);
                    if (Vector3.Dot(inward, new Vector3(-side, 0f, 0f)) < 0f) inward = -inward;
                    bool tall = name.StartsWith("bookcase") || name == "weaponRack";
                    Quaternion rot = Quaternion.LookRotation(inward) * Quaternion.Euler(0f, tall ? 0f : (float)(rnd.NextDouble() * 30 - 15), 0f);

                    var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                    g.transform.SetPositionAndRotation(Vector3.zero, rot);
                    Bounds b = DungeonCaveSetup.WorldBounds(g);
                    float depth = Mathf.Max(b.size.x, b.size.z) / 2f;
                    // 벽 조각 밑동이 테두리에서 0.6m 나와 있으므로 그보다 안쪽에
                    float lateral = side * (L.HalfWidth(z) - 1.0f - depth);
                    Vector3 pos = new Vector3(L.CenterX(z) + lateral, 0f, z);
                    if (torches.Any(t => (t - pos).sqrMagnitude < 2.5f * 2.5f)) { Object.DestroyImmediate(g); continue; }

                    g.transform.position = pos;
                    b = DungeonCaveSetup.WorldBounds(g);
                    g.transform.position += new Vector3(pos.x - b.center.x, -b.min.y, pos.z - b.center.z);
                    // 종유석·바위·수정·다른 장식과 겹치면 놓지 않음
                    if (DungeonCaveSetup.Overlaps(g, 0.15f)) { Object.DestroyImmediate(g); continue; }
                    DungeonCaveSetup.AddObstacle(g);
                    DungeonCaveSetup.AddBoxCollider(g, 1f);
                    count++;
                }
            }
        }
        return count;
    }
}
