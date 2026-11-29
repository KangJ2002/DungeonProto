using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.Cinemachine;

// 메뉴 Dungeon → 카메라 어깨 조정
// 위를 조준할 때 캐릭터가 화면 가운데를 가리지 않게:
// - 어깨 거리 0.6 → 1.0m (캐릭터를 화면 왼쪽으로 비켜 놓음)
// - 어깨 높이 +0.3m (카메라를 조금 위에서)
public static class DungeonCameraTweak
{
    public static readonly Vector3 Shoulder = new Vector3(1.0f, 0.3f, 0f);

    [MenuItem("Dungeon/카메라 어깨 조정")]
    static void Run()
    {
        var follow = Object.FindFirstObjectByType<CinemachineThirdPersonFollow>();
        if (follow == null) { Debug.LogError("카메라(CinemachineThirdPersonFollow)를 찾지 못했습니다."); return; }

        Undo.RecordObject(follow, "카메라 어깨 조정");
        follow.ShoulderOffset = Shoulder;
        EditorUtility.SetDirty(follow);

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"카메라 어깨를 {Shoulder}로 바꾸고 씬을 저장했습니다.");
    }
}
