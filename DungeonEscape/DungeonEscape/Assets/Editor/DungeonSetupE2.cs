using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// E2 자동 설정: 메뉴 Dungeon → E2 방 관리·체크포인트·물약
// - 방 1·2·3에 RoomManager (몬스터 묶음, 열쇠, 물약, 입구 문, 출구 문, 입장 트리거, 시작 위치)
// - 방 2·3: 기존 문·열쇠를 복사해서 배치, 임시 몬스터(기존 종류) 배치 → E3·E5에서 근접 해골 추가
// - 물약 프리팹을 만들고 방마다 + 복도 C에 1개
// 여러 번 눌러도 같은 결과가 되도록, 만들기 전에 같은 이름의 것을 지운다.
public static class DungeonSetupE2
{
    const string PotionPrefabPath = "Assets/Prefabs/HealthPotion.prefab";

    [MenuItem("Dungeon/E2 방 관리·체크포인트·물약")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        GameObject potionPrefab = MakePotionPrefab();

        // ── 방 1: 기존 것 정리해서 RoomManager로
        GameObject rm1 = RootAny("RoomManager_1", "Room1Manager");
        rm1.name = "RoomManager_1";
        rm1.transform.position = Vector3.zero;
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(rm1);     // 지운 Room1Manager 자리
        GameObject enemies1 = RootAny("Enemies_Room1", "Enemies");
        enemies1.name = "Enemies_Room1";
        GameObject key1 = Root("Key");
        GameObject door1 = Root("Door");
        // 방 1 열쇠·출구 문·물약을 방 1 아래쪽 끝으로 (방 길이가 바뀌어도 맞게)
        float z1 = LevelBuilder.Room1.ZBottom;
        key1.transform.position = new Vector3(0f, 1f, z1 + 2.5f);
        door1.transform.position = new Vector3(0f, 0f, z1 - 0.94f);
        GameObject potion1 = Recreate("Potion_Room1", potionPrefab, new Vector3(2f, 0.6f, z1 + 2.5f));
        RoomManager room1 = Setup(rm1, 1, enemies1.transform, key1, potion1, null, null);
        key1.GetComponent<KeyPickup>().room = room1;
        door1.GetComponent<Door>().room = room1;

        // 복사해 쓸 원본: 방 1 열쇠·출구 문, 보스방 입구 문(위로 열린 채 시작하는 문)
        GameObject gateTemplate = Root("EntranceDoor");

        // ── 방 2, 방 3
        // 몬스터는 E7(DungeonLayout)에서 구역별로 놓으므로 여기서는 빈 묶음만
        BuildRoom(2, LevelBuilder.Room2, key1, door1, gateTemplate, potionPrefab, new Vector3[0], null);
        BuildRoom(3, LevelBuilder.Room3, key1, door1, gateTemplate, potionPrefab, new Vector3[0], null);

        // ── 복도 C 물약 (처음부터 놓여 있음)
        Recreate("Potion_CorridorC", potionPrefab, new Vector3(0f, 0.6f, LevelBuilder.Boss.zTop + 6f));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("E2 완료: 방 1·2·3 관리, 체크포인트, 열쇠·문, 물약을 배치하고 씬을 저장했습니다.");
    }

    // 방 2·3 한 개 만들기
    static void BuildRoom(int n, LevelBuilder.RoomInfo r, GameObject keyTemplate, GameObject doorTemplate,
                          GameObject gateTemplate, GameObject potionPrefab, Vector3[] groundEnemies, Vector3? flying)
    {
        string p = "Room" + n;

        // 몬스터 묶음 (지금은 기존 종류로 임시 배치)
        DestroyRoot("Enemies_" + p);
        GameObject enemies = new GameObject("Enemies_" + p);
        var ground = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/GroundEnemy.prefab");
        var fly = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/FlyingEnemy.prefab");
        int i = 0;
        foreach (Vector3 pos in groundEnemies)
        {
            var e = (GameObject)PrefabUtility.InstantiatePrefab(ground, enemies.transform);
            e.name = "GroundEnemy_" + (++i);
            e.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, 180f, 0f));
        }
        if (flying.HasValue)
        {
            var w = (GameObject)PrefabUtility.InstantiatePrefab(fly, enemies.transform);
            w.name = "FlyingEnemy_1";
            w.transform.position = flying.Value;
            var f = w.GetComponent<FlyingEnemy>();
            f.roomCenter = new Vector3(0f, 0f, r.CenterZ);                // 이 방 안에서만 날기
            f.roomHalfSize = new Vector2(r.halfW - 1f, r.length / 2f - 1f);
            f.maxY = r.ceiling - 1f;
        }

        // 열쇠·물약 (출구 문 앞 2.5m)
        float keyZ = r.ZBottom + 2.5f;
        GameObject key = Copy(keyTemplate, "Key_" + p, new Vector3(0f, 1f, keyZ));
        GameObject potion = Recreate("Potion_" + p, potionPrefab, new Vector3(2f, 0.6f, keyZ));

        // 입구 문 (처음엔 열려 있다가 들어오면 닫힘), 출구 문 (열쇠가 있어야 열림)
        GameObject gate = Copy(gateTemplate, p + "_EntranceDoor", new Vector3(0f, 0f, r.zTop + 0.94f));
        GameObject exit = Copy(doorTemplate, p + "_ExitDoor", new Vector3(0f, 0f, r.ZBottom - 0.94f));

        // 다시 시작할 때 서는 곳: 입구 4m 앞 복도, 안쪽(-Z)을 봄
        DestroyRoot(p + "_Spawn");
        GameObject spawn = new GameObject(p + "_Spawn");
        spawn.transform.SetPositionAndRotation(new Vector3(0f, 0f, r.zTop + 4f), Quaternion.Euler(0f, 180f, 0f));

        // 관리자
        DestroyRoot("RoomManager_" + n);
        GameObject rmGo = new GameObject("RoomManager_" + n);
        RoomManager room = Setup(rmGo, n, enemies.transform, key, potion, gate.GetComponent<GateDoor>(), spawn.transform);
        key.GetComponent<KeyPickup>().room = room;
        exit.GetComponent<Door>().room = room;

        // 입장 트리거: 입구에서 3m 안쪽부터 방 끝까지
        DestroyRoot(p + "_Trigger");
        GameObject trig = new GameObject(p + "_Trigger");
        float len = r.length - 3f;
        trig.transform.position = new Vector3(0f, 4f, r.zTop - 3f - len / 2f);
        var box = trig.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(r.halfW * 2f, 8f, len);
        trig.AddComponent<RoomEntryTrigger>().room = room;
    }

    static RoomManager Setup(GameObject go, int n, Transform enemies, GameObject key, GameObject potion,
                             GateDoor entrance, Transform spawn)
    {
        RoomManager rm = go.GetComponent<RoomManager>();
        if (rm == null) rm = go.AddComponent<RoomManager>();
        rm.roomNumber = n;
        rm.enemiesParent = enemies;
        rm.key = key;
        rm.potion = potion;
        rm.entranceDoor = entrance;
        rm.spawnPoint = spawn;
        EditorUtility.SetDirty(rm);
        return rm;
    }

    // 물약 프리팹: 루트(HealthPotion + Trigger 구 + 빨간 빛) + KayKit 물약 모델
    static GameObject MakePotionPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PotionPrefabPath);
        if (existing != null) return existing;

        GameObject root = new GameObject("HealthPotion");
        root.AddComponent<HealthPotion>();
        var col = root.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 1f;

        var model = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/fbx/potionMedium_red.fbx"), root.transform);
        model.transform.localPosition = new Vector3(0f, -0.3f, 0f);

        var lightGo = new GameObject("PotionLight");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
        var light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.25f, 0.25f);
        light.range = 3f;
        light.intensity = 2f;
        light.shadows = LightShadows.None;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PotionPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ───── 도우미 ─────

    static GameObject Root(string name)
    {
        return EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);
    }

    // 새 이름이 있으면 그것, 없으면 옛 이름 (두 번째 실행에도 되게)
    static GameObject RootAny(string newName, string oldName)
    {
        GameObject g = Root(newName);
        if (g == null) g = Root(oldName);
        if (g == null) Debug.LogError("E2: " + oldName + "을(를) 찾을 수 없습니다.");
        return g;
    }

    static void DestroyRoot(string name)
    {
        GameObject g = Root(name);
        if (g != null) Object.DestroyImmediate(g);
    }

    // 씬 오브젝트를 복사해서 새 이름·위치로 (같은 이름이 있으면 먼저 지움)
    static GameObject Copy(GameObject template, string name, Vector3 pos)
    {
        DestroyRoot(name);
        GameObject g = Object.Instantiate(template);
        g.name = name;
        g.transform.SetPositionAndRotation(pos, template.transform.rotation);
        return g;
    }

    // 프리팹을 새로 놓기 (같은 이름이 있으면 먼저 지움)
    static GameObject Recreate(string name, GameObject prefab, Vector3 pos)
    {
        DestroyRoot(name);
        var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        g.name = name;
        g.transform.position = pos;
        return g;
    }
}
