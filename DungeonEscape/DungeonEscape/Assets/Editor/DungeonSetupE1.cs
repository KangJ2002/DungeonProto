using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

// E1 자동 설정: 메뉴 Dungeon → E1 던전 다시 만들기
// 1) LevelBuilder로 방 1·2·3·보스방·복도를 모두 새로 만든다
// 2) 손으로 만든 옛 방 1(Room1)을 지운다 (문은 남김)
// 3) 보스방이 뒤로 옮겨졌으니 보스·문·트리거·시작 위치·탈출 지점을 옮긴다
// 4) NavMesh 두 개(일반 = 해골, Boss = 보스)를 다시 굽고 씬을 저장한다
public static class DungeonSetupE1
{
    const string ScenePath = "Assets/Scenes/Dungeon.unity";
    const string NavDir = "Assets/Scenes/Dungeon";

    [MenuItem("Dungeon/E1 던전 다시 만들기")]
    public static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("E1", "Dungeon 씬을 연 상태에서 실행해 주세요.", "확인");
            return;
        }

        // ── 1) 레벨 오브젝트 준비 (옛 Level_Room4를 이름만 바꿔 재사용: 조각 연결이 그대로 남아 있음)
        GameObject level = FindRoot("Level");
        if (level == null) level = FindRoot("Level_Room4");
        if (level == null) { Debug.LogError("E1: Level_Room4(LevelBuilder)를 찾을 수 없습니다."); return; }
        level.name = "Level";
        level.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        level.transform.localScale = Vector3.one;

        LevelBuilder builder = level.GetComponent<LevelBuilder>();
        FillIfEmpty(ref builder.tile, "Assets/Models/fbx/tileBrickB_medium.fbx");
        FillIfEmpty(ref builder.wall, "Assets/Models/fbx/wall.fbx");
        FillIfEmpty(ref builder.wallDoor, "Assets/Models/fbx/wall_door.fbx");
        FillIfEmpty(ref builder.pillar, "Assets/Models/fbx/pillar.fbx");
        FillIfEmpty(ref builder.torch, "Assets/Prefabs/Torch.prefab");
        FillIfEmpty(ref builder.stairs, "Assets/Models/fbx/stairs_wide.fbx");
        if (builder.ceilingMaterial == null)
            builder.ceilingMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_Ceiling.mat");
        builder.Build();

        // ── 2) 옛 방 1 지우기 (문은 밖으로 꺼내서 남김)
        GameObject room1 = FindRoot("Room1");
        if (room1 != null)
        {
            Transform door = room1.transform.Find("Door");
            if (door != null) door.SetParent(null, true);
            Object.DestroyImmediate(room1);
        }

        // 방 1 출구 문: 닫혀 있는 동안 길찾기가 문을 지나가지 못하게
        GameObject room1Door = FindRoot("Door");
        if (room1Door != null) AddDoorObstacle(room1Door);

        // ── 3) 보스방 쪽 오브젝트 옮기기 (보스방 안쪽 면: 위 zTop, 아래 zBottom)
        var b = LevelBuilder.Boss;
        Move("EntranceDoor",    new Vector3(0f, 0f, b.zTop + 0.94f));
        Move("ExitDoor",        new Vector3(0f, 0f, b.ZBottom - 0.94f));
        Move("BossRoomTrigger", new Vector3(0f, 4f, b.zTop - 16.5f));   // 입구에서 3m 안쪽부터 방 끝까지
        Move("Room4Spawn",      new Vector3(0f, 0f, b.zTop + 4f));      // 보스방 입구 4m 앞 (복도 C)
        Move("EscapeTrigger",   new Vector3(0f, 2f, b.ZBottom - 3.5f)); // 출구 복도 가운데
        GameObject boss = Move("Boss", new Vector3(0f, 0f, b.CenterZ));
        if (boss != null)
        {
            var so = new SerializedObject(boss.GetComponent<BossController>());
            so.FindProperty("roomCenter").vector3Value = new Vector3(0f, 0f, b.CenterZ);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ── 4) NavMesh 다시 굽기
        BakeAll(level);

        // 옛 NavMesh 파일 정리
        AssetDatabase.DeleteAsset(NavDir + "/NavMesh-Room1.asset");
        AssetDatabase.DeleteAsset(NavDir + "/NavMesh-Level_Room4.asset");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("E1 완료: 던전을 다시 만들고 NavMesh를 굽고 씬을 저장했습니다.");
    }

    // ───── 도우미 ─────

    static GameObject FindRoot(string name)
    {
        return EditorSceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == name);
    }

    static GameObject Move(string name, Vector3 pos)
    {
        GameObject go = FindRoot(name);
        if (go == null) { Debug.LogWarning("E1: " + name + "을(를) 찾지 못해 옮기지 못했습니다."); return null; }
        go.transform.position = pos;
        return go;
    }

    static void FillIfEmpty(ref GameObject field, string path)
    {
        if (field == null) field = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (field == null) Debug.LogError("E1: 조각을 찾을 수 없습니다: " + path);
    }

    static void AddDoorObstacle(GameObject door)
    {
        // 주의: Unity 컴포넌트는 "?? " 로 없는지 검사하면 안 된다 (Unity의 가짜 null) → if 로 검사
        var obs = door.GetComponent<NavMeshObstacle>();
        if (obs == null) obs = door.AddComponent<NavMeshObstacle>();
        obs.shape = NavMeshObstacleShape.Box;
        obs.center = new Vector3(0f, 1.6f, 0f);
        obs.size = new Vector3(2.5f, 3.2f, 1f);
        obs.carving = true;
    }

    // NavMesh 두 개(일반 = 해골, Boss = 보스) 굽기 (E8 장식 배치에서도 씀)
    public static void BakeAll(GameObject level)
    {
        BakeSurface(level, 0, "Humanoid");
        int bossAgent = FindAgentType("Boss");
        if (bossAgent != int.MinValue) BakeSurface(level, bossAgent, "Boss");
        else Debug.LogWarning("Navigation에 'Boss' 에이전트가 없어 보스용 NavMesh를 굽지 못했습니다.");
    }

    static int FindAgentType(string name)
    {
        for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
        {
            int id = NavMesh.GetSettingsByIndex(i).agentTypeID;
            if (NavMesh.GetSettingsNameFromID(id) == name) return id;
        }
        return int.MinValue;
    }

    // 레벨 오브젝트의 NavMeshSurface(에이전트 종류별 하나)를 설정하고 굽고 파일로 저장
    static void BakeSurface(GameObject level, int agentTypeID, string label)
    {
        NavMeshSurface s = level.GetComponents<NavMeshSurface>().FirstOrDefault(x => x.agentTypeID == agentTypeID);
        if (s == null) s = level.AddComponent<NavMeshSurface>();
        s.agentTypeID = agentTypeID;
        s.collectObjects = CollectObjects.Children;
        s.layerMask = 1 << LayerMask.NameToLayer("Environment");
        s.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        s.BuildNavMesh();

        string path = NavDir + "/NavMesh-Level-" + label + ".asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(s.navMeshData, path);
        s.navMeshData = AssetDatabase.LoadAssetAtPath<NavMeshData>(path);
        EditorUtility.SetDirty(s);
    }
}
