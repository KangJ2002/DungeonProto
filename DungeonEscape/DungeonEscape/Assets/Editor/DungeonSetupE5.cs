using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// E5 자동 설정: 메뉴 Dungeon → E5 방패병
// - 방패병 Animator: 기본 레이어(대기↔걷기, 내려찍기) + 상체 레이어 Shield(방패 든 자세, 막을 때 흔들림)
// - 방패병 프리팹: Skeleton_Rogue + 오른손 도끼 + 왼손 방패 (빠른 해골과 같은 방법으로 만듦)
// - 방패병 데이터(체력 140, 이동 2.5, 1초에 90° 돌기, 예고 0.8초, 피해 20) → 방 3에 2마리
public static class DungeonSetupE5
{
    const string ControllerPath = "Assets/Animations/ShieldSkeletonAnimator.controller";
    const string PrefabPath = "Assets/Prefabs/ShieldEnemy.prefab";
    const string DataPath = "Assets/Data/ShieldSkeletonData.asset";

    [MenuItem("Dungeon/E5 방패병")]
    static void Run()
    {
        DungeonSetupE3.SetupImports();
        AnimatorController ctrl = MakeController();
        MeleeEnemyData data = DungeonSetupE3.MakeData(DataPath, d =>
        {
            d.maxHealth = 140; d.moveSpeed = 2.5f; d.turnSpeed = 90f;
            d.attackRange = 2.2f; d.windup = 0.8f; d.afterStrike = 0.5f; d.restTime = 1.5f; d.damage = 20;
        });
        GameObject prefab = DungeonSetupE3.MakeMeleePrefab(PrefabPath, "Skeleton_Rogue", "Skeleton_Axe",
                                                           "Skeleton_Shield_Large_A", ctrl, data, typeof(ShieldEnemy));

        DungeonSetupE3.Place(prefab, "Enemies_Room3", "ShieldSkeleton", new[] {
            new Vector3(-3f, 0f, -92f), new Vector3(3f, 0f, -92f) });

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("E5 완료: 방패병 프리팹을 만들고 방 3에 2마리를 놓고 씬을 저장했습니다.");
    }

    static AnimatorController MakeController()
    {
        AssetDatabase.DeleteAsset(ControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("AttackSpeed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
        ctrl.AddParameter("BlockHit", AnimatorControllerParameterType.Trigger);

        // ── 기본 레이어: 대기(0) ↔ 해골 걷기(1, 1.25배 속도), 내려찍기
        var sm = ctrl.layers[0].stateMachine;
        AnimatorState loco = ctrl.CreateBlendTreeInController("Locomotion", out BlendTree tree, 0);
        tree.blendType = BlendTreeType.Simple1D;
        tree.blendParameter = "Speed";
        tree.useAutomaticThresholds = false;
        tree.AddChild(DungeonSetupE3.Clip("Rig_Medium_Special", "Skeletons_Idle"), 0f);
        tree.AddChild(DungeonSetupE3.Clip("Rig_Medium_Special", "Skeletons_Walking"), 1f);
        var children = tree.children;
        children[1].timeScale = 1.25f;
        tree.children = children;
        sm.defaultState = loco;

        AnimatorState atk = sm.AddState("Attack");
        atk.motion = DungeonSetupE3.Clip("Rig_Medium_CombatMelee", "Melee_1H_Attack_Chop");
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

        // ── 상체 레이어 Shield: 방패 든 자세(반복), 막으면 흔들리는 동작 후 다시 자세
        ctrl.AddLayer("Shield");
        var layers = ctrl.layers;
        layers[1].defaultWeight = 1f;
        layers[1].avatarMask = AssetDatabase.LoadAssetAtPath<AvatarMask>("Assets/Animations/UpperBody.mask");
        layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
        ctrl.layers = layers;

        var ssm = ctrl.layers[1].stateMachine;
        AnimatorState guard = ssm.AddState("Blocking");
        guard.motion = DungeonSetupE3.Clip("Rig_Medium_CombatMelee", "Melee_Blocking");
        ssm.defaultState = guard;
        AnimatorState hit = ssm.AddState("BlockHit");
        hit.motion = DungeonSetupE3.Clip("Rig_Medium_CombatMelee", "Melee_Block_Hit");
        hit.speed = 1.5f;
        var toHit = ssm.AddAnyStateTransition(hit);
        toHit.AddCondition(AnimatorConditionMode.If, 0f, "BlockHit");
        toHit.hasExitTime = false;
        toHit.duration = 0.05f;
        toHit.canTransitionToSelf = true;
        var hitBack = hit.AddTransition(guard);
        hitBack.hasExitTime = true;
        hitBack.exitTime = 0.9f;
        hitBack.duration = 0.1f;

        AssetDatabase.SaveAssets();
        return ctrl;
    }
}
