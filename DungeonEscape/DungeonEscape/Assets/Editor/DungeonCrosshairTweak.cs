using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// 메뉴 Dungeon → 조준점 잘 보이게
// HUD의 Crosshair("+" 글자)를 흰색 + 검은 테두리, 조금 크고 굵게 → 어두운 곳·밝은 곳 모두 잘 보임
public static class DungeonCrosshairTweak
{
    [MenuItem("Dungeon/조준점 잘 보이게")]
    static void Run()
    {
        var scene = EditorSceneManager.GetActiveScene();
        GameObject hud = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "HUD");
        Transform ch = hud != null ? hud.transform.Find("Crosshair") : null;
        Text text = ch != null ? ch.GetComponent<Text>() : null;
        if (text == null) { Debug.LogError("HUD/Crosshair(Text)를 찾지 못했습니다."); return; }

        Undo.RecordObject(text, "조준점");
        text.color = Color.white;
        text.fontSize = 30;
        text.fontStyle = FontStyle.Bold;

        Outline outline = text.GetComponent<Outline>();
        if (outline == null) outline = Undo.AddComponent<Outline>(text.gameObject);
        outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        EditorUtility.SetDirty(text);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("조준점을 흰색 + 검은 테두리로 바꾸고 씬을 저장했습니다.");
    }
}
