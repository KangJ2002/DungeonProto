using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// E8 자동 설정: 메뉴 Dungeon → E8 장식 배치
// - 방마다 테마: 방 1 서재 / 방 2 창고 / 방 3 무기고 / 보스방 깃발만
// - 30m 구역마다 옆벽을 따라 4~6개 (가운데 싸움 공간은 비움, 횃불 바로 아래는 피함)
// - 모델마다 기준점이 달라서, 놓은 뒤 실제 크기(Renderer 경계)를 재서 벽·바닥에 딱 붙임
// - 바닥 장식은 보이지 않는 충돌 상자(Environment)를 붙여 막히게 하고, NavMesh를 다시 굽는다
// - 장식은 Level 아래 "Decorations"에 둔다 (NavMesh가 Level 아래만 모으기 때문)
//   → E1/E7로 던전을 다시 만들면 장식도 지워지므로, E7은 끝에 이 메뉴도 자동으로 부른다
public static class DungeonSetupE8
{
    const string Fbx = "Assets/Models/fbx/";

    [MenuItem("Dungeon/E8 장식 배치")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        GameObject level = scene.GetRootGameObjects().First(g => g.name == "Level");
        Transform old = level.transform.Find("Decorations");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Decorations").transform;
        root.SetParent(level.transform, false);

        int count = 0;
        count += DecorateRoom(root, LevelBuilder.Room1, 11, new[] { "bookcaseFilled", "bookcaseWideFilled", "bookcase_broken", "TABLE", "barrel" }, false);
        count += DecorateRoom(root, LevelBuilder.Room2, 22, new[] { "barrel", "barrelDark", "crate", "crateDark", "CRATESTACK", "lootSackA", "pots", "bucket" }, false);
        count += DecorateRoom(root, LevelBuilder.Room3, 33, new[] { "weaponRack", "weaponRack", "barrel", "crateDark", "CRATESTACK", "barrelDark" }, true);
        count += Banners(root, LevelBuilder.Boss, 44, 2);

        // 장식 충돌이 들어갔으니 길찾기 바닥 다시 굽기
        DungeonSetupE1.BakeAll(level);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"E8 완료: 장식 {count}개를 놓고 NavMesh를 다시 굽고 씬을 저장했습니다.");
    }

    // 방 하나: 구역마다 양쪽 벽에 2~3개씩 + 깃발 1개
    static int DecorateRoom(Transform parent, LevelBuilder.RoomInfo r, int seed, string[] theme, bool platformRoom)
    {
        var rnd = new System.Random(seed);                 // 늘 같은 배치가 나오게 (seed 고정)
        Transform group = new GameObject(r.name).transform;
        group.SetParent(parent, false);
        int n = 0;

        for (int zone = 0; zone < LevelBuilder.ZoneCount(r); zone++)
        {
            float zc = LevelBuilder.ZoneZ(r, zone);
            bool onPlatform = platformRoom && zone % 2 == 1;     // 방 3 구역 1·3: 옆벽은 단상·계단 → 단상 위에
            float floorY = onPlatform ? LevelBuilder.PlatformH : 0f;
            float[] slots = onPlatform ? new[] { -6f, 1f, 7f } : new[] { -12f, -7f, -1.5f, 3.5f, 9f, 13f };

            foreach (int side in new[] { -1, 1 })
            {
                // 이 쪽 벽의 횃불 자리 (LevelBuilder.ZoneTorches: 왼쪽 +5, 오른쪽 -5. 단상 구역은 가운데 위쪽)
                float torchZ = onPlatform ? zc : zc + (side < 0 ? 5f : -5f);
                List<float> free = slots.Select(s => zc + s).Where(z => Mathf.Abs(z - torchZ) > 2f).ToList();
                int want = onPlatform ? 1 : 2 + rnd.Next(2);       // 2~3개 (단상 위는 1개)
                for (int k = 0; k < want && free.Count > 0; k++)
                {
                    int pick = rnd.Next(free.Count);
                    float z = free[pick];
                    free.RemoveAt(pick);
                    n += PlaceFloorProp(group, theme[rnd.Next(theme.Length)], r, side, z, floorY, rnd);
                }
                // 깃발: 구역마다 한쪽 벽에만 (번갈아)
                if ((zone + (side > 0 ? 1 : 0)) % 2 == 0 && free.Count > 0)
                {
                    float bz = free[rnd.Next(free.Count)];
                    PlaceBanner(group, r, side, bz, floorY);
                    n++;
                }
            }
        }
        return n;
    }

    static int Banners(Transform parent, LevelBuilder.RoomInfo r, int seed, int perSide)
    {
        Transform group = new GameObject(r.name).transform;
        group.SetParent(parent, false);
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < perSide; i++)
                PlaceBanner(group, r, side, r.CenterZ + (i == 0 ? -7f : 7f), 0f);
        return perSide * 2;
    }

    // ── 바닥 장식 하나 (특별 이름: TABLE = 탁자 + 책 + 의자, CRATESTACK = 상자 2단)
    static int PlaceFloorProp(Transform parent, string name, LevelBuilder.RoomInfo r, int side, float z, float floorY, System.Random rnd)
    {
        float yaw = side < 0 ? 90f : -90f;                  // 앞(+Z)이 방 안쪽을 보게
        if (name == "TABLE")
        {
            GameObject table = Spawn(parent, "tableMedium", yaw, 0f);
            Vector3 top = SnapToWall(table, r, side, z, floorY);
            GameObject book = Spawn(parent, rnd.Next(2) == 0 ? "spellBook" : "bookOpenA", yaw + 20f, 0f);
            book.transform.position = top;
            Bounds bb = WorldBounds(book);
            book.transform.position += new Vector3(top.x - bb.center.x, top.y - bb.min.y, top.z - bb.center.z);   // 밑면을 탁자 윗면에
            GameObject chair = Spawn(parent, "chair", yaw + 180f, 0f);
            SnapToWall(chair, r, side, z + 1.6f, floorY, 1.3f);
            AddCollider(table);
            AddCollider(chair);
            return 3;
        }
        if (name == "CRATESTACK")
        {
            GameObject a = Spawn(parent, "crate", yaw + Jitter(rnd), 0f);
            Vector3 topA = SnapToWall(a, r, side, z, floorY);
            GameObject b = Spawn(parent, "crateDark", yaw + 25f + Jitter(rnd), 0f);
            SnapToWall(b, r, side, z, topA.y, 0.15f);
            AddCollider(a);
            AddCollider(b);
            return 2;
        }
        bool tall = name.StartsWith("bookcase");
        GameObject p = Spawn(parent, name, yaw + (tall ? 0f : Jitter(rnd)), 0f);
        SnapToWall(p, r, side, z, floorY);
        AddCollider(p);
        return 1;
    }

    // 깃발: 벽에 걸기 (위 끝이 바닥에서 4.3m, 충돌 없음)
    static void PlaceBanner(Transform parent, LevelBuilder.RoomInfo r, int side, float z, float floorY)
    {
        GameObject b = Spawn(parent, "banner", side < 0 ? 90f : -90f, 0f);
        Bounds bb = WorldBounds(b);
        float wallX = side * r.halfW;
        float dx = side < 0 ? (wallX + 0.02f) - bb.min.x : (wallX - 0.02f) - bb.max.x;   // 뒷면을 벽에
        float dy = (floorY + 4.3f) - bb.max.y;
        b.transform.position += new Vector3(dx, dy, z - bb.center.z);
    }

    static float Jitter(System.Random rnd) => (float)(rnd.NextDouble() * 24.0 - 12.0);   // ±12° 살짝 비뚤게

    static GameObject Spawn(Transform parent, string name, float yaw, float y)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx + name + ".fbx");
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        g.transform.SetPositionAndRotation(new Vector3(0f, y, 0f), Quaternion.Euler(0f, yaw, 0f));
        return g;
    }

    // 놓고 나서 실제 크기를 재서: 뒷면을 벽에(gap만큼 띄움), 밑면을 바닥(floorY)에, 가운데를 z에 맞춤
    // 돌려주는 값 = 윗면 가운데 (그 위에 다른 것을 올릴 때)
    static Vector3 SnapToWall(GameObject g, LevelBuilder.RoomInfo r, int side, float z, float floorY, float gap = 0.05f)
    {
        g.transform.position = new Vector3(side * (r.halfW - 2f), 0f, z);
        Bounds b = WorldBounds(g);
        float wallX = side * r.halfW;
        float dx = side < 0 ? (wallX + gap) - b.min.x : (wallX - gap) - b.max.x;
        g.transform.position += new Vector3(dx, floorY - b.min.y, z - b.center.z);
        Bounds nb = WorldBounds(g);
        return new Vector3(nb.center.x, nb.max.y, nb.center.z);
    }

    static Bounds WorldBounds(GameObject g)
    {
        Renderer[] rs = g.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds;
        foreach (Renderer x in rs) b.Encapsulate(x.bounds);
        return b;
    }

    // 보이지 않는 충돌 상자 (Environment): 실제 크기 그대로
    static void AddCollider(GameObject g)
    {
        Bounds b = WorldBounds(g);
        var col = GameObject.CreatePrimitive(PrimitiveType.Cube);
        col.name = "Col";
        col.layer = LayerMask.NameToLayer("Environment");
        col.GetComponent<MeshRenderer>().enabled = false;
        col.transform.SetParent(g.transform.parent, false);
        col.transform.position = b.center;
        col.transform.localScale = b.size;
    }
}
