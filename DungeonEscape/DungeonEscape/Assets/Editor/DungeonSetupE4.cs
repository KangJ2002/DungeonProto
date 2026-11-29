using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// E4 자동 설정: 메뉴 Dungeon → E4 바닥 가시
// - 가시 데이터, 가시 프리팹(가시 묶음 + 경고 바닥)을 만들고
// - 방 2 가운데 2×2 칸에 4개를 체크무늬로 놓음 (대각선끼리 같은 때 솟고, 두 무리가 번갈아)
public static class DungeonSetupE4
{
    const string DataPath = "Assets/Data/SpikeTrapData.asset";
    const string PrefabPath = "Assets/Prefabs/SpikeTrap.prefab";

    [MenuItem("Dungeon/E4 바닥 가시")]
    static void Run()
    {
        PlaceSpikes();
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("E4 완료: 방 2에 바닥 가시를 놓고 씬을 저장했습니다.");
    }

    // 방 2의 구역 1·2 가운데에 2×2 칸씩 (대각선끼리 같은 무리, 두 무리가 번갈아)
    public static void PlaceSpikes()
    {
        var data = AssetDatabase.LoadAssetAtPath<SpikeTrapData>(DataPath);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<SpikeTrapData>();
            AssetDatabase.CreateAsset(data, DataPath);
        }
        GameObject prefab = MakePrefab(data);

        var r = LevelBuilder.Room2;
        var scene = EditorSceneManager.GetActiveScene();
        GameObject old = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Traps_Room2");
        if (old != null) Object.DestroyImmediate(old);
        var parent = new GameObject("Traps_Room2");
        int i = 0;
        foreach (int zone in new[] { 1, 2 })
        {
            float cz = LevelBuilder.ZoneZ(r, zone);
            var spots = new (Vector3 pos, float phase)[]
            {
                (new Vector3(-2.5f, 0f, cz + 2.5f), 0f),
                (new Vector3( 2.5f, 0f, cz - 2.5f), 0f),
                (new Vector3( 2.5f, 0f, cz + 2.5f), 0.5f),
                (new Vector3(-2.5f, 0f, cz - 2.5f), 0.5f),
            };
            foreach (var s in spots)
            {
                var t = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
                t.name = "SpikeTrap_" + (++i);
                t.transform.position = s.pos;
                t.GetComponent<SpikeTrap>().phase = s.phase;
            }
        }
    }

    static GameObject MakePrefab(SpikeTrapData data)
    {
        AssetDatabase.DeleteAsset(PrefabPath);
        var root = new GameObject("SpikeTrap");
        var trap = root.AddComponent<SpikeTrap>();
        trap.data = data;

        // 가시 묶음 (직접 만든 Spikes 모델, 열쇠와 같은 색상표 금속 재질)
        var spikes = new GameObject("Spikes");
        spikes.transform.SetParent(root.transform, false);
        spikes.transform.localPosition = new Vector3(0f, -1.1f, 0f);
        Mesh mesh = AssetDatabase.LoadAllAssetsAtPath("Assets/Models/Custom/Spikes.obj").OfType<Mesh>().First();
        spikes.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = spikes.AddComponent<MeshRenderer>();
        mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_KeyPalette.mat");
        trap.spikes = spikes.transform;

        // 경고 바닥: 아주 얇은 상자 (범위 폭발 원과 같은 반투명 머티리얼, 색은 코드가 빨강으로)
        var warn = GameObject.CreatePrimitive(PrimitiveType.Cube);
        warn.name = "Warn";
        Object.DestroyImmediate(warn.GetComponent<Collider>());
        warn.transform.SetParent(root.transform, false);
        warn.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        warn.transform.localScale = new Vector3(data.size - 0.2f, 0.01f, data.size - 0.2f);
        var wr = warn.GetComponent<MeshRenderer>();
        wr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_AoeFill.mat");
        wr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trap.warnRenderer = wr;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
