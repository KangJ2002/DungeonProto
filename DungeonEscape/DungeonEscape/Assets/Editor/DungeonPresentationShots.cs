using UnityEditor;
using UnityEditor.SceneManagement;

// 메뉴 Dungeon → 발표 사진 찍기
// Dungeon 씬을 열고 Play를 시작한다. 그 뒤는 Scripts/Game/PresentationShots.cs가 알아서 장면을 옮기며 찍고 Play를 끝낸다.
// 사진: C:\DungeonProto\submission\shots\ (git에 안 올라감)
// 명령줄에서 -executeMethod DungeonPresentationShots.Run -quitAfterShots 로 켜면 다 찍은 뒤 Unity를 닫는다
[InitializeOnLoad]
public static class DungeonPresentationShots
{
    static DungeonPresentationShots()
    {
        EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.EnteredEditMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-quitAfterShots") >= 0)
                EditorApplication.Exit(0);
        };
    }

    const string ScenePath = "Assets/Scenes/Dungeon.unity";

    [MenuItem("Dungeon/발표 사진 찍기")]
    public static void Run()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("발표 사진", "Play를 끈 상태에서 눌러 주세요.", "확인");
            return;
        }
        if (EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
        }
        EditorPrefs.SetBool(PresentationShots.PrefKey, true);
        EditorApplication.isPlaying = true;
    }
}
