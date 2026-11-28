using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using ComponentUtility = UnityEditorInternal.ComponentUtility;
using UnityEngine;

// E3 자동 설정: 메뉴 Dungeon → E3 빠른 해골
// 1) 새 모델·애니 가져오기 설정 (Skeleton_Minion·Rogue·무기 0.8배, CombatMelee 애니 + MeleeHit 이벤트)
// 2) 근접 해골 Animator (Locomotion 1D: 대기↔달리기, Attack: 내려치기, 속도는 코드가 AttackSpeed로)
// 3) MeleeEnemy 프리팹: GroundEnemy 프리팹을 복사해서 모델만 Minion으로 바꾸고 래그돌을 뼈 이름으로 옮겨 붙임
// 4) 빠른 해골 데이터(체력 60) 만들고 방 2에 3마리, 방 3에 2마리 배치 → 씬 저장
public static class DungeonSetupE3
{
    public const string Chars = "Assets/Models/KayKit/Characters/";
    public const string Anims = "Assets/Models/KayKit/Animations/";
    public const string ControllerPath = "Assets/Animations/MeleeSkeletonAnimator.controller";
    const string PrefabPath = "Assets/Prefabs/MeleeEnemy.prefab";
    const string DataPath = "Assets/Data/FastSkeletonData.asset";

    [MenuItem("Dungeon/E3 빠른 해골")]
    static void Run()
    {
        SetupImports();
        AnimatorController ctrl = MakeController();
        MeleeEnemyData data = MakeData(DataPath, d => { d.maxHealth = 60; d.moveSpeed = 4.5f; d.turnSpeed = 540f; });
        GameObject prefab = MakeMeleePrefab(PrefabPath, "Skeleton_Minion", "Skeleton_Blade", null, ctrl, data,
                                            typeof(MeleeEnemy));

        // 배치 (방 2: 3마리, 방 3: 2마리)
        Place(prefab, "Enemies_Room2", "FastSkeleton", new[] {
            new Vector3(-6f, 0f, -36f), new Vector3(6f, 0f, -36f), new Vector3(0f, 0f, -50f) });
        Place(prefab, "Enemies_Room3", "FastSkeleton", new[] {
            new Vector3(-4f, 0f, -82f), new Vector3(4f, 0f, -82f) });

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("E3 완료: 빠른 해골 프리팹을 만들고 방 2에 3마리, 방 3에 2마리를 놓고 씬을 저장했습니다.");
    }

    // ── 1) 가져오기 설정 ──
    public static void SetupImports()
    {
        foreach (string n in new[] { "Skeleton_Minion", "Skeleton_Rogue" })
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(Chars + n + ".fbx");
            if (mi.globalScale == 0.8f && mi.animationType == ModelImporterAnimationType.Generic) continue;
            mi.globalScale = 0.8f;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.SaveAndReimport();
        }
        foreach (string n in new[] { "Skeleton_Blade", "Skeleton_Axe", "Skeleton_Shield_Large_A" })
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(Chars + n + ".fbx");
            if (mi.globalScale == 0.8f) continue;
            mi.globalScale = 0.8f;
            mi.SaveAndReimport();
        }

        // 근접 애니: 마법사 아바타를 빌려 씀 (같은 Rig_Medium 뼈), 내려치기 클립에 MeleeHit 이벤트
        var am = (ModelImporter)AssetImporter.GetAtPath(Anims + "Rig_Medium_CombatMelee.fbx");
        Avatar mageAvatar = AssetDatabase.LoadAllAssetsAtPath(Chars + "Mage.fbx").OfType<Avatar>().First();
        am.globalScale = 0.8f;
        am.animationType = ModelImporterAnimationType.Generic;
        am.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
        am.sourceAvatar = mageAvatar;
        var clips = am.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.loopTime = c.name.Contains("Idle") || c.name.Contains("Blocking");   // 대기·막기 자세는 반복
            if (c.name == "Melee_1H_Attack_Chop")
                c.events = new[] { new AnimationEvent { functionName = "MeleeHit", time = 0.58f } };   // 0.62초 / 1.067초
        }
        am.clipAnimations = clips;
        am.SaveAndReimport();
    }

    public static AnimationClip Clip(string fbx, string name)
    {
        var clip = AssetDatabase.LoadAllAssetsAtPath(Anims + fbx + ".fbx").OfType<AnimationClip>()
                                .FirstOrDefault(c => c.name == name);
        if (clip == null) Debug.LogError("클립을 찾을 수 없습니다: " + fbx + " / " + name);
        return clip;
    }

    // ── 2) Animator ──
    static AnimatorController MakeController()
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("AttackSpeed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;

        // 대기(0) ↔ 달리기(1)
        AnimatorState loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(Clip("Rig_Medium_Special", "Skeletons_Idle"), 0f);
        tree.AddChild(Clip("Rig_Medium_MovementBasic", "Running_A"), 1f);
        sm.defaultState = loco;

        // 내려치기: 재생 속도 = AttackSpeed 파라미터 (코드가 예고 시간에 맞춰 넣음)
        AnimatorState atk = sm.AddState("Attack");
        atk.motion = Clip("Rig_Medium_CombatMelee", "Melee_1H_Attack_Chop");
        atk.speedParameterActive = true;
        atk.speedParameter = "AttackSpeed";

        var toAtk = sm.AddAnyStateTransition(atk);
        toAtk.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
        toAtk.hasExitTime = false;
        toAtk.duration = 0.05f;
        toAtk.canTransitionToSelf = false;

        var back = atk.AddTransition(loco);
        back.hasExitTime = true;
        back.exitTime = 0.95f;
        back.duration = 0.1f;

        AssetDatabase.SaveAssets();
        return ctrl;
    }

    public static MeleeEnemyData MakeData(string path, System.Action<MeleeEnemyData> init)
    {
        var data = AssetDatabase.LoadAssetAtPath<MeleeEnemyData>(path);
        if (data != null) return data;                 // 이미 있으면 (사용자가 바꾼 값 유지)
        data = ScriptableObject.CreateInstance<MeleeEnemyData>();
        init(data);
        AssetDatabase.CreateAsset(data, path);
        return data;
    }

    // ── 3) 프리팹: GroundEnemy를 복사해 모델만 바꿈 ──
    public static GameObject MakeMeleePrefab(string path, string modelName, string weaponR, string weaponL,
                                             RuntimeAnimatorController ctrl, MeleeEnemyData data, System.Type enemyType)
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CopyAsset("Assets/Prefabs/GroundEnemy.prefab", path);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        root.name = System.IO.Path.GetFileNameWithoutExtension(path);

        Transform oldModel = root.transform.Find("Skeleton_Mage");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(Chars + modelName + ".fbx"), root.transform);
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;

        // 래그돌: 옛 모델 뼈에 붙은 Rigidbody·Collider·CharacterJoint를 같은 이름의 새 뼈로 복사
        CopyRagdoll(oldModel, model.transform);
        SetLayerRecursive(model, LayerMask.NameToLayer("Ragdoll"));

        // 무기
        Attach(model.transform, "handslot.r", weaponR);
        Attach(model.transform, "handslot.l", weaponL);

        // Animator
        Animator anim = model.GetComponent<Animator>();
        if (anim == null) anim = model.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        Object.DestroyImmediate(oldModel.gameObject);
        Object.DestroyImmediate(root.GetComponent<GroundEnemy>());

        var enemy = (MeleeEnemy)root.AddComponent(enemyType);
        enemy.data = data;
        enemy.animator = anim;
        enemy.ragdoll = root.GetComponent<RagdollController>();
        enemy.ragdoll.animator = anim;
        model.AddComponent<MeleeAnimEventRelay>().enemy = enemy;
        root.GetComponentInChildren<EnemyHealthBar>(true).enemy = enemy;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        return prefab;
    }

    static void CopyRagdoll(Transform from, Transform to)
    {
        foreach (Rigidbody rb in from.GetComponentsInChildren<Rigidbody>(true))
        {
            Transform dst = FindDeep(to, rb.name);
            if (dst == null) { Debug.LogWarning("래그돌 뼈를 찾지 못함: " + rb.name); continue; }
            ComponentUtility.CopyComponent(rb);
            ComponentUtility.PasteComponentAsNew(dst.gameObject);
            foreach (Collider c in rb.GetComponents<Collider>())
            {
                ComponentUtility.CopyComponent(c);
                ComponentUtility.PasteComponentAsNew(dst.gameObject);
            }
        }
        // 관절은 연결 대상(connectedBody)을 새 모델의 같은 이름 뼈로 바꿔 줌
        foreach (CharacterJoint j in from.GetComponentsInChildren<CharacterJoint>(true))
        {
            Transform dst = FindDeep(to, j.name);
            if (dst == null) continue;
            ComponentUtility.CopyComponent(j);
            ComponentUtility.PasteComponentAsNew(dst.gameObject);
            var nj = dst.GetComponents<CharacterJoint>().Last();
            nj.connectedBody = j.connectedBody != null ? FindDeep(to, j.connectedBody.name).GetComponent<Rigidbody>() : null;
        }
    }

    static void Attach(Transform model, string slot, string weapon)
    {
        if (string.IsNullOrEmpty(weapon)) return;
        Transform s = FindDeep(model, slot);
        var w = (GameObject)PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>(Chars + weapon + ".fbx"), s);
        w.transform.localPosition = Vector3.zero;
        w.transform.localRotation = Quaternion.identity;
        w.transform.localScale = Vector3.one;
    }

    public static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t)
        {
            Transform r = FindDeep(c, name);
            if (r != null) return r;
        }
        return null;
    }

    static void SetLayerRecursive(GameObject g, int layer)
    {
        g.layer = layer;
        foreach (Transform c in g.transform) SetLayerRecursive(c.gameObject, layer);
    }

    // ── 4) 배치: 방의 몬스터 묶음 아래에 (같은 이름 접두어로 놓았던 것은 먼저 지움)
    public static void Place(GameObject prefab, string parentName, string prefix, Vector3[] positions)
    {
        GameObject parent = EditorSceneManager.GetActiveScene().GetRootGameObjects().First(g => g.name == parentName);
        foreach (Transform c in parent.transform.Cast<Transform>().ToArray())
            if (c.name.StartsWith(prefix)) Object.DestroyImmediate(c.gameObject);
        int i = 0;
        foreach (Vector3 p in positions)
        {
            var e = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
            e.name = prefix + "_" + (++i);
            e.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 180f, 0f));
        }
    }
}
