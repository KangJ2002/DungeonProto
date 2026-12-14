using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using L = LevelBuilder;

// 발표 자료용 사진 자동 촬영 (에디터 전용)
// 메뉴 Dungeon → 발표 사진 찍기 를 누르면 Play가 시작되고, 이 스크립트가 정해 둔 장면으로
// 플레이어를 옮기며 사진을 찍은 뒤 Play를 끝낸다. 사진은 C:\DungeonProto\submission\shots\ 에 저장
//   key_*   : 대표 이미지 (동굴 속 마법사)
//   cave_*  : 구역마다 다른 색의 동굴
//   fight_* : 몬스터 무리와 싸우는 장면
//   boss_*  : 보스전
//   cards   : 강화 카드 3장 화면
// 찍는 동안에는 플레이어가 피해를 받지 않고(PlayerHealth), 마우스가 풀려도 게임이 멈추지 않는다(GameManager)
[DefaultExecutionOrder(30000)]
public class PresentationShots : MonoBehaviour
{
    public const string PrefKey = "DungeonEscape.PresentationShots";
    public static bool Running { get; private set; }
    public static bool OnlyAction = false;   // true = 싸움·보스·카드만 다시 찍기

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Running = false; }

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!UnityEditor.EditorPrefs.GetBool(PrefKey, false)) return;
        UnityEditor.EditorPrefs.SetBool(PrefKey, false);
        var go = new GameObject("PresentationShots");
        DontDestroyOnLoad(go);
        go.AddComponent<PresentationShots>();
    }

    string outDir;
    Transform player;
    PlayerLook look;
    PlayerAttack attack;
    CharacterController cc;
    float savedBrightness;

    IEnumerator Start()
    {
        Running = true;
        outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../submission/shots"));
        Directory.CreateDirectory(outDir);
        Debug.Log("[발표 사진] 시작 → " + outDir);

        // 시작 화면 없이 구역 1부터
        yield return Reload(1);

        // 발표 화면(빔프로젝터)용으로 조금 밝게 (끝나면 원래 설정으로)
        savedBrightness = GameSettings.Brightness;
        GameSettings.SetBrightness(savedBrightness + 0.9f);

        // 파이어볼이 화려해 보이게 강화 몇 개 (갈래 3, 연발, 연쇄 번개, 화상)
        Upgrades.Claim(9001, UpgradeId.Spread);
        Upgrades.Claim(9002, UpgradeId.Spread);
        Upgrades.Claim(9003, UpgradeId.MultiShot);
        Upgrades.Claim(9004, UpgradeId.Chain);
        Upgrades.Claim(9005, UpgradeId.Burn);

        if (!OnlyAction) {
        // ── 대표 이미지: 구역 1 첫 넓은 방 입구에서 앞을 봄 (그냥 / 파이어볼 쏘는 순간)
        yield return LookAlongCave(L.Room1, 0, 13f, 0f, 2f);
        yield return Shot("key_1");
        attack.PressAttack();
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Shot("key_2");
        yield return new WaitForSecondsRealtime(0.25f);
        yield return Shot("key_3");

        // ── 구역마다 다른 색의 동굴
        yield return LookAlongCave(L.Room1, 2, 14f, -3f, 1.5f);
        yield return Shot("cave_orange");
        yield return LookAlongCave(L.Room2, 2, 14f, 3f, 1.5f);
        yield return Shot("cave_blue");
        yield return LookAlongCave(L.Room3, 0, 14f, -3f, 1.5f);
        yield return Shot("cave_purple");

        }
        // ── 몬스터 무리와 싸우기: 구역 2의 두 번째 무리 (빠른 해골·저격·원거리)
        yield return Fight(L.Room2, 1);

        // ── 보스전 (보스 동굴 앞에서 다시 시작)
        yield return Reload(4);
        yield return Boss();

        // ── 강화 카드 화면 (화면 글자도 같이 찍음)
        UpgradeScreen.Open(-1);
        yield return new WaitForSecondsRealtime(0.8f);
        yield return Shot("cards", true);

        Debug.Log("[발표 사진] 끝");
        GameSettings.SetBrightness(savedBrightness);
        Running = false;
        UnityEditor.EditorApplication.isPlaying = false;
    }

    // 그 구역 입구부터 다시 불러오고 플레이어 다시 찾기
    IEnumerator Reload(int room)
    {
        yield return new WaitForSecondsRealtime(0.5f);
        while (GameManager.Instance == null || ScreenFader.IsBusy) yield return null;
        GameManager.Instance.GotoRoom(room);
        yield return new WaitForSecondsRealtime(0.3f);
        while (ScreenFader.IsBusy) yield return null;
        yield return new WaitForSecondsRealtime(1.2f);
        GameObject p = GameObject.FindWithTag("Player");
        player = p.transform;
        look = p.GetComponent<PlayerLook>();
        attack = p.GetComponent<PlayerAttack>();
        cc = p.GetComponent<CharacterController>();
    }

    void Teleport(Vector3 pos)
    {
        cc.enabled = false;
        player.position = pos;
        cc.enabled = true;
    }

    void Face(Vector3 dir, float pitch)
    {
        dir.y = 0f;
        float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
        look.SetView(yaw, pitch);
        player.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    // 칸 가운데에서 입구 쪽으로 back(m) 물러난 곳, 길 가운데에서 옆으로 side(m), 길 방향을 봄
    IEnumerator LookAlongCave(L.RoomInfo r, int zone, float back, float side, float wait)
    {
        float z = L.ZoneZ(r, zone) + back;
        Vector3 fwd = L.Forward(z);
        Vector3 right = new Vector3(-fwd.z, 0f, fwd.x);
        Teleport(new Vector3(L.CenterX(z), 0.1f, z) + right * side);
        Face(fwd, 2f);
        yield return new WaitForSecondsRealtime(wait);
        Face(fwd, 2f);
    }

    IEnumerator Fight(L.RoomInfo r, int zone)
    {
        // 그 칸의 몬스터 무리 가운데
        float zTop = r.zTop - L.ZoneLen * zone, zBottom = zTop - L.ZoneLen;
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            float z = e.transform.position.z;
            if (z <= zTop && z >= zBottom) { sum += e.transform.position; n++; }
        }
        Vector3 center = n > 0 ? sum / n : new Vector3(L.CenterX(L.ZoneZ(r, zone)), 0f, L.ZoneZ(r, zone));
        float pz = center.z + 10f;
        Teleport(new Vector3(L.CenterX(pz), 0.1f, pz));
        Face(center - player.position, 3f);

        // 다가오는 무리에 0.7초마다 쏘고, 쏜 직후에 몇 장
        int shot = 0;
        for (int i = 0; i < 12; i++)
        {
            EnemyBase target = Nearest();
            if (target != null) Face(target.transform.position - player.position, 3f);
            yield return null;
            attack.PressAttack();
            yield return new WaitForSecondsRealtime(0.3f);
            if (i >= 4 && i % 2 == 1) yield return Shot("fight_" + (++shot));
            yield return new WaitForSecondsRealtime(0.4f);
        }
    }

    EnemyBase Nearest()
    {
        EnemyBase best = null;
        float bestD = 30f;
        foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            if (e.State == EnemyState.Dead) continue;
            float d = Vector3.Distance(e.transform.position, player.position);
            if (d < bestD) { bestD = d; best = e; }
        }
        return best;
    }

    IEnumerator Boss()
    {
        var boss = FindAnyObjectByType<BossController>();
        // 보스 동굴 안 (보스를 바라보는 자리)
        Teleport(new Vector3(3f, 0.1f, L.Boss.CenterZ + 9f));
        Face(boss.transform.position - player.position, -8f);
        yield return new WaitForSecondsRealtime(0.6f);
        if (boss.State == BossState.Sleep) boss.Wake();

        // 깨어나는 모습 1장
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Shot("boss_wake");

        // 예고·공격 순간마다 1장씩 (최대 4장, 40초까지). 너무 가까우면 뒤로 물러나며 쏨
        int count = 0;
        float t = 0f, fireTimer = 0f;
        BossState last = boss.State;
        while (count < 6 && t < 50f && boss.State != BossState.Dead)
        {
            Vector3 toBoss = boss.transform.position - player.position;
            toBoss.y = 0f;
            if (toBoss.magnitude < 7f)
            {
                Vector3 away = -toBoss.normalized;
                Vector3 next = player.position + away * 6f * Time.deltaTime;
                if (L.Inside(next.x, next.z, 2.5f)) cc.Move(away * 6f * Time.deltaTime);
                else cc.Move(Vector3.Cross(Vector3.up, toBoss.normalized) * 6f * Time.deltaTime);   // 벽이면 옆으로
            }
            Face(toBoss, -8f);

            fireTimer += Time.deltaTime;
            if (fireTimer > 0.8f) { fireTimer = 0f; attack.PressAttack(); }

            BossState s = boss.State;
            bool moment = (s == BossState.Telegraph || s == BossState.Attack || s == BossState.Weak) && s != last;
            last = s;
            if (moment)
            {
                yield return new WaitForSeconds(0.5f);          // 상태가 바뀌고 0.5초 뒤 (경고 원·예고선이 보일 때)
                yield return Shot("boss_" + (++count));
            }
            t += Time.deltaTime;
            yield return null;
        }
    }

    // ── 사진 한 장 ──
    // 게임 창(Game 뷰)을 찍지 않고 카메라를 3200×1600 그림에 직접 그린다
    //   → Unity 창이 뒤에 있어도 찍히고, 화면 위 HUD는 안 나옴 (몬스터 머리 위 체력바는 나옴)
    // withUI = 화면 위 UI도 같이 (강화 카드 화면): 잠깐 UI를 카메라 앞에 그리는 방식으로 바꿔서 찍음
    const int ShotW = 3200, ShotH = 1600;
    string pendingName;
    bool pending, done;

    IEnumerator Shot(string name, bool withUI = false)
    {
        var changed = new List<Canvas>();
        if (withUI)
        {
            Camera cam = Camera.main;
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                if (c.enabled && c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.GetComponent<ScreenFader>() == null)
                {
                    c.renderMode = RenderMode.ScreenSpaceCamera;
                    c.worldCamera = cam;
                    c.planeDistance = 0.4f;
                    changed.Add(c);
                }
            yield return null;
            yield return null;
        }
        pendingName = name;
        done = false;
        pending = true;
        while (!done) yield return null;
        foreach (Canvas c in changed)
            if (c != null) c.renderMode = RenderMode.ScreenSpaceOverlay;
    }

    // 모든 LateUpdate(카메라 움직임) 뒤에 그리도록 순서를 맨 뒤로
    void LateUpdate()
    {
        if (!pending) return;
        pending = false;
        Camera cam = Camera.main;
        var rt = new RenderTexture(ShotW, ShotH, 24, RenderTextureFormat.ARGB32);
        var req = new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest { destination = rt };
        if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req))
            UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
        else
        {
            RenderTexture prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
        }
        RenderTexture.active = rt;
        var tex = new Texture2D(ShotW, ShotH, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, ShotW, ShotH), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        string path = Path.Combine(outDir, pendingName + ".png");
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Debug.Log($"[발표 사진] {pendingName}.png");
        Destroy(tex);
        rt.Release();
        Destroy(rt);
        done = true;
    }

    void OnDestroy()
    {
        if (Running) GameSettings.SetBrightness(savedBrightness);
        Running = false;
    }
#endif
}
