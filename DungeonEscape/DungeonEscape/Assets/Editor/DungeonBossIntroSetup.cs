using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UI = DungeonPauseMenuSetup;

// 메뉴 Dungeon → 보스 등장 연출 만들기
// HUD 아래 BossIntro(보스 이름 + 부제목, 처음엔 투명)를 만들고 BossIntroUI에 보스를 연결 → 씬 저장
public static class DungeonBossIntroSetup
{
    [MenuItem("Dungeon/보스 등장 연출 만들기")]
    static void Run()
    {
        UI.InitResources();
        var scene = EditorSceneManager.GetActiveScene();
        GameObject hud = scene.GetRootGameObjects().First(g => g.name == "HUD");
        Transform old = hud.transform.Find("BossIntro");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        RectTransform holder = UI.NewRect("BossIntro", hud.transform);   // 항상 켜짐 (스크립트)
        UI.Stretch(holder);
        Transform title = hud.transform.Find("TitleScreen");
        if (title != null) holder.SetSiblingIndex(title.GetSiblingIndex());   // 시작 화면·일시정지보다 아래

        RectTransform card = UI.Place(UI.NewRect("Card", holder), new Vector2(0, 220), new Vector2(1000, 200));
        var group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        Text name = UI.Label("BossName", card, "감옥의 파수꾼", 72, new Vector2(0, 20), new Vector2(1000, 100), Color.white, true);
        name.fontStyle = FontStyle.Bold;
        var o = name.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(0.3f, 0.45f, 0.6f, 1f);            // 하얀 푸른빛 (보스 빛 색)
        o.effectDistance = new Vector2(3, -3);
        UI.Label("Subtitle", card, "— 감옥을 지키는 해골 전사 —", 28, new Vector2(0, -50), new Vector2(1000, 44),
                 new Color(0.75f, 0.9f, 1f), true);

        var intro = holder.gameObject.AddComponent<BossIntroUI>();
        intro.boss = scene.GetRootGameObjects().First(g => g.name == "Boss").GetComponent<BossController>();
        intro.group = group;
        intro.nameText = name;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("보스 등장 연출을 만들고 씬을 저장했습니다.");
    }
}
