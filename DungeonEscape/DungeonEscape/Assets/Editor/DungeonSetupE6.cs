using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// E6 자동 설정: 메뉴 Dungeon → E6 방 3 단상·계단
// - 던전을 다시 만들면서 방 3에 단상 2개 + 계단 4개를 넣고 NavMesh를 다시 굽는다 (E1과 같은 과정)
// - 방 3 원거리 해골 2마리를 양쪽 단상 위로 올린다
public static class DungeonSetupE6
{
    [MenuItem("Dungeon/E6 방 3 단상·계단")]
    static void Run()
    {
        DungeonSetupE1.Run();   // 던전 다시 만들기 + NavMesh + 저장 (단상이 새로 들어감)

        var scene = EditorSceneManager.GetActiveScene();
        GameObject enemies = scene.GetRootGameObjects().First(g => g.name == "Enemies_Room3");
        float cz = LevelBuilder.Room3.CenterZ;
        float x = LevelBuilder.Room3.halfW - 2.5f;
        var spots = new[] { new Vector3(-x, LevelBuilder.PlatformH, cz - 3f), new Vector3(x, LevelBuilder.PlatformH, cz + 3f) };
        int i = 0;
        foreach (GroundEnemy g in enemies.GetComponentsInChildren<GroundEnemy>(true))
        {
            if (i >= spots.Length) break;
            g.transform.position = spots[i++];
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("E6 완료: 방 3에 단상·계단을 만들고 원거리 해골을 단상 위로 올리고 씬을 저장했습니다.");
    }
}
