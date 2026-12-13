using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 메뉴 Dungeon → 소리 연결
// 1) Assets/Audio 아래의 소리 파일을 이름으로 찾아 소리 목록(SoundLibrary)을 만든다
//    - 파일 이름 = SoundId 이름 (변형은 이름_1, 이름_2 ...). 음악은 Music_Dungeon, Music_Boss
//    - Assets/Audio/Custom 에 같은 이름의 파일이 있으면 그것을 먼저 씀 (나중에 진짜 소리로 바꿀 때)
// 2) 씬에 AudioManager를 만들고 목록을 연결
// 3) 투사체 프리팹에 맞는 소리, 횃불 프리팹에 타닥 소리
// 4) 일시정지 메뉴를 다시 만들어 설정창에 효과음·음악 크기 슬라이더 추가 → 씬 저장
public static class DungeonSoundSetup
{
    const string LibraryPath = "Assets/Data/SoundLibrary.asset";
    static readonly string[] Folders = { "Assets/Audio/Custom", "Assets/Audio/Generated" };   // 앞쪽이 우선

    // 소리마다: 크기, 2D인지(어디서나 같은 크기), 들리는 최대 거리 (제안 값)
    static readonly Dictionary<SoundId, (float vol, bool is2D, float dist)> Table = new Dictionary<SoundId, (float, bool, float)>
    {
        { SoundId.FireballCast, (0.6f, false, 30f) }, { SoundId.FireballHit, (1f, false, 60f) },
        { SoundId.AoeBlast, (1f, false, 45f) },       { SoundId.Teleport, (0.7f, false, 30f) },
        { SoundId.Jump, (0.4f, false, 15f) },         { SoundId.Land, (0.5f, false, 15f) },
        { SoundId.Footstep, (0.25f, false, 10f) },    { SoundId.PlayerHurt, (0.8f, true, 0f) },
        { SoundId.PlayerDeath, (1f, true, 0f) },
        { SoundId.EnemyCast, (0.6f, false, 30f) },    { SoundId.EnemyOrbHit, (0.6f, false, 30f) },
        { SoundId.MeleeWindup, (0.5f, false, 20f) },  { SoundId.MeleeSwing, (0.7f, false, 20f) },
        { SoundId.ShieldBlock, (1f, false, 50f) },  { SoundId.EnemyHurt, (0.6f, false, 30f) },
        { SoundId.BoneDeath, (0.8f, false, 35f) },    { SoundId.WispDeath, (0.7f, false, 30f) },
        { SoundId.BossWake, (1f, false, 50f) },       { SoundId.BossBlastWarn, (0.8f, false, 50f) },
        { SoundId.BossBlastBoom, (0.9f, false, 50f) },{ SoundId.BossFan, (0.8f, false, 50f) },
        { SoundId.BossSummon, (0.9f, false, 50f) },   { SoundId.ShieldUp, (0.7f, false, 50f) },
        { SoundId.ShieldHit, (0.5f, false, 40f) },    { SoundId.ShieldBreak, (1f, false, 50f) },
        { SoundId.WeakHit, (0.9f, false, 50f) },      { SoundId.BossRoar, (1f, true, 0f) },
        { SoundId.BossDeath, (1f, true, 0f) },
        { SoundId.DoorOpen, (0.7f, false, 30f) },     { SoundId.DoorClose, (0.8f, false, 35f) },
        { SoundId.KeyPickup, (0.8f, true, 0f) },      { SoundId.PotionPickup, (0.8f, true, 0f) },
        { SoundId.SpikeWarn, (0.4f, false, 15f) },    { SoundId.SpikeUp, (0.6f, false, 18f) },
        { SoundId.UIClick, (0.6f, true, 0f) },        { SoundId.GameOver, (0.9f, true, 0f) },
        { SoundId.Escape, (0.9f, true, 0f) },         { SoundId.TorchLoop, (0.35f, false, 8f) },
        { SoundId.SniperAim, (0.7f, false, 40f) },    { SoundId.SniperShot, (0.8f, false, 45f) },
        { SoundId.BomberFuse, (0.9f, false, 30f) },   { SoundId.BomberBoom, (0.7f, false, 45f) },
        { SoundId.NecroHeal, (0.8f, false, 35f) },    { SoundId.ChainZap, (0.5f, false, 30f) },
        { SoundId.BossChargeHit, (1f, false, 60f) },  { SoundId.BookPickup, (0.8f, true, 0f) },
    };

    [MenuItem("Dungeon/소리 연결")]
    static void Run()
    {
        SoundLibrary lib = BuildLibrary();

        // 씬에 AudioManager
        var scene = EditorSceneManager.GetActiveScene();
        GameObject am = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "AudioManager");
        if (am == null) am = new GameObject("AudioManager");
        var mgr = am.GetComponent<AudioManager>();
        if (mgr == null) mgr = am.AddComponent<AudioManager>();
        mgr.library = lib;
        EditorUtility.SetDirty(mgr);

        // 투사체 맞는 소리
        SetHitSound("Assets/Prefabs/Fireball.prefab", SoundId.FireballHit);
        SetHitSound("Assets/Prefabs/EnemyOrb.prefab", SoundId.EnemyOrbHit);
        SetHitSound("Assets/Prefabs/BossOrb.prefab", SoundId.EnemyOrbHit);

        // 횃불: 타닥거리는 소리
        GameObject torch = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Torch.prefab");
        if (torch.GetComponent<AudioSource>() == null) torch.AddComponent<AudioSource>().playOnAwake = false;
        if (torch.GetComponent<LoopSound>() == null) torch.AddComponent<LoopSound>();
        PrefabUtility.SaveAsPrefabAsset(torch, "Assets/Prefabs/Torch.prefab");
        PrefabUtility.UnloadPrefabContents(torch);

        // 설정창에 음량 슬라이더가 생기도록 일시정지 메뉴 다시 만들기 (씬 저장 포함)
        DungeonPauseMenuSetup.Run();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        int count = lib.entries.Count(e => e.clips != null && e.clips.Length > 0);
        Debug.Log($"소리 연결 완료: 효과음 {count}종, 음악 {(lib.dungeonMusic ? 1 : 0) + (lib.bossMusic ? 1 : 0)}곡. 씬을 저장했습니다.");
    }

    static SoundLibrary BuildLibrary()
    {
        var lib = AssetDatabase.LoadAssetAtPath<SoundLibrary>(LibraryPath);
        if (lib == null)
        {
            lib = ScriptableObject.CreateInstance<SoundLibrary>();
            AssetDatabase.CreateAsset(lib, LibraryPath);
        }

        // 폴더의 모든 소리 파일 (이름 → 파일들)
        var byName = new Dictionary<string, List<AudioClip>>();
        foreach (string folder in Folders)
        {
            if (!AssetDatabase.IsValidFolder(folder)) continue;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                string key = StripNumber(name);
                // 앞 폴더(Custom)에서 이미 찾은 이름이면 뒤 폴더(Generated)는 무시
                if (byName.TryGetValue(key, out var list) && list.Count > 0 && list[0] != null &&
                    !AssetDatabase.GetAssetPath(list[0]).StartsWith(folder)) continue;
                if (!byName.ContainsKey(key)) byName[key] = new List<AudioClip>();
                byName[key].Add(AssetDatabase.LoadAssetAtPath<AudioClip>(path));
                SetImport(path, key.StartsWith("Music_"));
            }
        }

        lib.entries.Clear();
        foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
        {
            if (id == SoundId.None) continue;
            var t = Table.TryGetValue(id, out var v) ? v : (0.8f, false, 30f);
            lib.entries.Add(new SoundLibrary.Entry
            {
                id = id,
                clips = byName.TryGetValue(id.ToString(), out var clips) ? clips.ToArray() : new AudioClip[0],
                volume = t.Item1,
                is3D = !t.Item2,
                maxDistance = t.Item3 > 0f ? t.Item3 : 30f,
                pitchJitter = id == SoundId.UIClick || id == SoundId.GameOver || id == SoundId.Escape ? 0f : 0.06f,
            });
        }
        lib.dungeonMusic = byName.TryGetValue("Music_Dungeon", out var dm) ? dm[0] : null;
        lib.bossMusic = byName.TryGetValue("Music_Boss", out var bm) ? bm[0] : null;
        EditorUtility.SetDirty(lib);
        AssetDatabase.SaveAssets();
        return lib;
    }

    // "FireballHit_2" → "FireballHit"
    static string StripNumber(string name)
    {
        int i = name.LastIndexOf('_');
        return i > 0 && int.TryParse(name.Substring(i + 1), out _) ? name.Substring(0, i) : name;
    }

    // 음악은 길어서 조금씩 읽으며 재생(Streaming), 효과음은 미리 풀어 둠
    static void SetImport(string path, bool isMusic)
    {
        var ai = (AudioImporter)AssetImporter.GetAtPath(path);
        var s = ai.defaultSampleSettings;
        var want = isMusic ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        if (s.loadType == want && ai.forceToMono == !isMusic) return;
        s.loadType = want;
        s.compressionFormat = AudioCompressionFormat.Vorbis;
        s.quality = isMusic ? 0.6f : 0.8f;
        ai.defaultSampleSettings = s;
        ai.forceToMono = !isMusic;
        ai.SaveAndReimport();
    }

    static void SetHitSound(string prefabPath, SoundId id)
    {
        GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
        var p = root.GetComponent<Projectile>();
        if (p != null) p.hitSound = id;
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        PrefabUtility.UnloadPrefabContents(root);
    }
}
