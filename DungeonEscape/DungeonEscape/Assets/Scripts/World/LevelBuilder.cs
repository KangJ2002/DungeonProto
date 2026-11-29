using UnityEngine;
using Unity.AI.Navigation;
#if UNITY_EDITOR
using UnityEditor;
#endif

// 던전 전체(방 1 → 방 2 → 방 3 → 보스방 → 출구)를 KayKit 조각으로 자동 배치하는 "도구" 스크립트
// - 게임 중에는 아무 일도 하지 않는다. 에디터에서 한 번 실행해 조각을 놓는 용도.
// - 메뉴 Dungeon → E1 또는 컴포넌트 ⋮ 메뉴 → "1. 던전 만들기"
// - 다시 누르면 지우고 새로 만든다.
// - 이 오브젝트는 반드시 Position (0,0,0), Rotation (0,0,0), Scale (1,1,1)에 둔다.
//
// 좌표 규칙 (앞 = -Z, Z가 작을수록 더 깊이 들어감)
//   - 방은 "안쪽 면" 기준: 가로 -halfW ~ +halfW, 세로 zTop ~ zTop - length
//   - 방과 방 사이는 12m (벽 두께 2 + 복도 10). 복도 폭 5, 천장 5
//   - KayKit 타일·벽 한 칸 = 5m (Scale Factor 1.25)
public class LevelBuilder : MonoBehaviour
{
    [Header("KayKit 조각")]
    public GameObject tile;       // tileBrickB_medium
    public GameObject wall;       // wall
    public GameObject wallDoor;   // wall_door
    public GameObject pillar;     // pillar
    public GameObject torch;      // Prefabs/Torch (횃불 프리팹)
    public GameObject stairs;     // stairs_wide (방 3 단상 계단)

    [Header("보이는 천장 색")]
    public Material ceilingMaterial;   // M_Ceiling

    // ── 방 배치표 (spec_expansion.md) ──
    // 이름, 반폭, 위쪽 안쪽 면 Z, 길이, 천장 높이 → 가운데 Z = zTop - length/2
    // (E7: 방 길이를 약 3배로. 30m씩 "구역"으로 나눠 구역마다 몬스터 한 무리)
    public static readonly RoomInfo Room1 = new RoomInfo("Room1", 10f, 15f, 90f, 5f);
    public static readonly RoomInfo Room2 = new RoomInfo("Room2", 15f, -87f, 90f, 5f);
    public static readonly RoomInfo Room3 = new RoomInfo("Room3", 15f, -189f, 120f, 8f);
    public static readonly RoomInfo Boss  = new RoomInfo("BossRoom", 15f, -321f, 30f, 8f);

    public const float ZoneLen = 30f;                                   // 구역 하나의 길이
    public static int ZoneCount(RoomInfo r) => Mathf.RoundToInt(r.length / ZoneLen);
    public static float ZoneZ(RoomInfo r, int i) => r.zTop - ZoneLen * (i + 0.5f);   // i번째 구역 가운데 Z
    public const float ExitLength = 6f;   // 보스방 뒤 막다른 출구 복도 길이

    public class RoomInfo
    {
        public string name;
        public float halfW, zTop, length, ceiling;
        public float ZBottom => zTop - length;
        public float CenterZ => zTop - length / 2f;
        public RoomInfo(string n, float hw, float zt, float len, float ceil)
        { name = n; halfW = hw; zTop = zt; length = len; ceiling = ceil; }
    }

    const float T = 0.9375f;     // 벽 조각 두께(1.875)의 절반: 벽 안쪽 면 → 벽 가운데까지
    const float TorchY = 2.2f;   // 횃불 높이 (불꽃 3.2m)
    const float DoorW = 2.5f;    // 문 구멍 폭
    const float DoorH = 3.2f;    // 문 구멍 높이

    Transform visual;      // 지금 만드는 구역의 "보이는 조각" 묶음
    Transform collision;   // 지금 만드는 구역의 "충돌 상자" 묶음

    [ContextMenu("1. 던전 만들기")]
    public void Build()
    {
        Clear();

        // 방 1: 연습 방 (위쪽 벽은 막힘, 아래쪽에 문). 구역마다 기둥 4개
        BuildRoom(Room1, false, true,
            ZonePillars(Room1, z => new[] { new Vector2(-4f, z - 6f), new Vector2(4f, z - 6f), new Vector2(-4f, z + 6f), new Vector2(4f, z + 6f) }),
            ZoneTorches(Room1));
        BuildCorridor("CorridorA", Room1.ZBottom, Room2.zTop);

        // 방 2: 빠른 해골 + 가시. 구역마다 대각선 기둥 4개
        BuildRoom(Room2, true, true, ZonePillars(Room2, DiagonalPillars), ZoneTorches(Room2));
        BuildCorridor("CorridorB", Room2.ZBottom, Room3.zTop);

        // 방 3: 단상 + 전부 섞임. 구역 0·2 = 대각선 기둥, 구역 1·3 = 양쪽 단상 + 가운데 기둥 2개
        BuildRoom(Room3, true, true,
            ZonePillars(Room3, (z, i) => i % 2 == 0 ? DiagonalPillars(z) : new[] { new Vector2(0f, z - 6f), new Vector2(0f, z + 6f) }),
            ZoneTorches(Room3, true));
        BuildRoom3Platforms(ZoneZ(Room3, 1));
        BuildRoom3Platforms(ZoneZ(Room3, 3));
        BuildCorridor("CorridorC", Room3.ZBottom, Boss.zTop);

        // 보스방
        BuildRoom(Boss, true, true, ZonePillars(Boss, DiagonalPillars), SideAndDoorTorches(Boss, 0f));
        BuildExitCorridor(Boss.ZBottom);

        Debug.Log("던전을 만들었습니다.");
    }

    [ContextMenu("2. 만든 것 모두 지우기")]
    public void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
#if UNITY_EDITOR
            Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);
#else
            DestroyImmediate(transform.GetChild(i).gameObject);
#endif
        }
    }

    // 구역 가운데(z)에서 대각선 9m 기둥 4개 (보스방과 같은 배치)
    static Vector2[] DiagonalPillars(float z)
    {
        return new[] { new Vector2(-6.4f, z - 6.4f), new Vector2(6.4f, z - 6.4f), new Vector2(-6.4f, z + 6.4f), new Vector2(6.4f, z + 6.4f) };
    }

    // 구역마다 기둥 무늬를 반복 (z = 방 가운데 기준 구역 가운데)
    static Vector2[] ZonePillars(RoomInfo r, System.Func<float, Vector2[]> pattern)
    {
        return ZonePillars(r, (z, i) => pattern(z));
    }
    static Vector2[] ZonePillars(RoomInfo r, System.Func<float, int, Vector2[]> pattern)
    {
        var list = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i < ZoneCount(r); i++)
            list.AddRange(pattern(ZoneZ(r, i) - r.CenterZ, i));
        return list.ToArray();
    }

    // 횃불: 구역마다 양쪽 벽에 하나씩 (왼쪽은 조금 앞, 오른쪽은 조금 뒤로 엇갈림) + 문 벽 양쪽
    // skipPlatformZones = 방 3처럼 단상이 있는 구역(1·3)은 바닥 높이 횃불을 빼고 단상 위에 따로 닮
    static Vector3[] ZoneTorches(RoomInfo r, bool skipPlatformZones = false)
    {
        var list = new System.Collections.Generic.List<Vector3>();
        for (int i = 0; i < ZoneCount(r); i++)
        {
            if (skipPlatformZones && i % 2 == 1) continue;
            float z = ZoneZ(r, i) - r.CenterZ;
            list.Add(new Vector3(-r.halfW, z + 5f, 90f));
            list.Add(new Vector3(r.halfW, z - 5f, -90f));
        }
        float top = r.length / 2f, bottom = -r.length / 2f;
        list.Add(new Vector3(-9f, bottom, 0f));
        list.Add(new Vector3(9f, bottom, 0f));
        if (r != Room1)
        {
            list.Add(new Vector3(-9f, top, 180f));
            list.Add(new Vector3(9f, top, 180f));
        }
        return list.ToArray();
    }

    // 횃불: 옆벽(주어진 Z 위치들) + 위·아래 문 벽 양쪽(x ±9)
    static Vector3[] SideAndDoorTorches(RoomInfo r, params float[] sideZ)
    {
        var list = new System.Collections.Generic.List<Vector3>();
        foreach (float z in sideZ)
        {
            list.Add(new Vector3(-r.halfW, z, 90f));
            list.Add(new Vector3(r.halfW, z, -90f));
        }
        float top = r.length / 2f, bottom = -r.length / 2f;
        list.Add(new Vector3(-9f, top, 180f));
        list.Add(new Vector3(9f, top, 180f));
        list.Add(new Vector3(-9f, bottom, 0f));
        list.Add(new Vector3(9f, bottom, 0f));
        return list.ToArray();
    }

    // ── 방 하나 ──
    // pillars: 방 가운데 기준 (x, z), torches: 방 가운데 기준 (x, z, 회전Y)
    void BuildRoom(RoomInfo r, bool doorTop, bool doorBottom, Vector2[] pillars, Vector3[] torches)
    {
        BeginGroup(r.name);
        float cz = r.CenterZ, zt = r.zTop, zb = r.ZBottom, hw = r.halfW;
        int rows = r.ceiling > 5f ? 2 : 1;          // 천장이 5보다 높으면 벽을 두 줄로 쌓음

        // 바닥 타일 (5m 칸)
        for (float x = -hw + 2.5f; x < hw; x += 5f)
            for (float z = zt - 2.5f; z > zb; z -= 5f)
                Piece(tile, x, -1.25f, z, 0f);

        for (int row = 0; row < rows; row++)
        {
            float y = row * 5f;
            // 옆벽
            for (float z = zt - 2.5f; z > zb; z -= 5f)
            {
                Piece(wall, -hw - T, y, z, 90f);
                Piece(wall,  hw + T, y, z, 90f);
            }
            // 네 모서리 기둥 (벽 이음새 가리기)
            foreach (float sx in new[] { -1f, 1f })
            {
                Piece(pillar, sx * (hw + T), y, zt + T, 0f);
                Piece(pillar, sx * (hw + T), y, zb - T, 0f);
            }
            // 방 안 기둥
            foreach (Vector2 p in pillars)
                Piece(pillar, p.x, y, cz + p.y, 0f);
            // 위·아래 벽 (문이 있으면 첫 줄만 문 조각)
            EndWall(zt + T, hw, row == 0 && doorTop, y);
            EndWall(zb - T, hw, row == 0 && doorBottom, y);
        }

        // 횃불
        foreach (Vector3 t in torches)
            Piece(torch, t.x, TorchY, cz + t.y, t.z);

        // 충돌 (벽 두께 2: 안쪽 면이 정확히 방 경계)
        float h = r.ceiling;
        Box("Col_Floor",  new Vector3(0f, -0.1f, cz), new Vector3(hw * 2f + 2f, 0.2f, r.length + 2f));
        Box("Col_Wall_L", new Vector3(-hw - 1f, h / 2f, cz), new Vector3(2f, h, r.length + 4f));
        Box("Col_Wall_R", new Vector3( hw + 1f, h / 2f, cz), new Vector3(2f, h, r.length + 4f));
        EndWallCollision("Top", zt + 1f, hw, h, doorTop);
        EndWallCollision("Bottom", zb - 1f, hw, h, doorBottom);
        foreach (Vector2 p in pillars)
            Box("Col_Pillar", new Vector3(p.x, h / 2f, cz + p.y), new Vector3(2f, h, 2f));
        Box("Ceiling", new Vector3(0f, h + 0.1f, cz), new Vector3(hw * 2f + 4f, 0.2f, r.length + 4f), true);
    }

    // ── 방 3 단상: 양쪽 벽에 붙은 높이 2.5 단상 2개 + 양 끝 계단 (E6) ──
    // 단상: 폭 5 (x = ±10 ~ ±15), 길이 20 (방 가운데 ±10), 바닥 타일 두 겹으로 쌓음
    // 계단: 단상 양 끝에 길이 5. 보이는 건 KayKit 계단(납작하게 줄임), 걷는 판정은 매끈한 경사로
    public const float PlatformH = 2.5f, PlatformLen = 20f, StairLen = 5f;
    void BuildRoom3Platforms(float cz)
    {
        float zN = cz + PlatformLen / 2f, zS = cz - PlatformLen / 2f;     // 단상 앞(북)·뒤(남) 끝
        float slope = Mathf.Atan2(PlatformH, StairLen) * Mathf.Rad2Deg; // 약 26.6°
        float rampLen = Mathf.Sqrt(PlatformH * PlatformH + StairLen * StairLen);
        const float Thick = 3f;                                          // 경사로 상자 두께 (아래를 꽉 채움)
        Vector3 nN = new Vector3(0f, StairLen, PlatformH).normalized;    // 북쪽 경사로 윗면의 수직 방향

        foreach (float sx in new[] { -1f, 1f })
        {
            float x = sx * (Room3.halfW - 2.5f);                         // ±12.5

            // 보이는 단상: 타일 두 겹 (윗면 1.25, 2.5)
            for (float z = zS + 2.5f; z < zN; z += 5f)
            {
                Piece(tile, x, 0f, z, 0f);
                Piece(tile, x, 1.25f, z, 0f);
            }
            // 보이는 계단: 높은 쪽이 모델의 -Z. 북쪽은 그대로, 남쪽은 180° 돌림
            Vector3 stairScale = new Vector3(5f / 5.75f, PlatformH / 5.875f, StairLen / 7.5f);
            PieceScaled(stairs, new Vector3(x, 0f, zN + StairLen / 2f), 0f, stairScale);
            PieceScaled(stairs, new Vector3(x, 0f, zS - StairLen / 2f), 180f, stairScale);

            // 단상 위 벽 횃불 (단상 높이만큼 위)
            Piece(torch, sx * Room3.halfW, PlatformH + TorchY, cz, sx < 0 ? 90f : -90f);

            // 충돌: 단상 상자 + 경사로 2개 (윗면이 바닥 끝 ↔ 단상 끝을 잇도록, 아래는 두께로 채움)
            Box("Col_Platform", new Vector3(x, PlatformH / 2f, cz), new Vector3(5f, PlatformH, PlatformLen));
            Vector3 midN = new Vector3(x, PlatformH / 2f, zN + StairLen / 2f);
            Vector3 midS = new Vector3(x, PlatformH / 2f, zS - StairLen / 2f);
            Vector3 nS = new Vector3(0f, nN.y, -nN.z);
            Box("Col_Ramp", midN - nN * (Thick / 2f), new Vector3(5f, Thick, rampLen), Quaternion.Euler(slope, 0f, 0f));
            Box("Col_Ramp", midS - nS * (Thick / 2f), new Vector3(5f, Thick, rampLen), Quaternion.Euler(-slope, 0f, 0f));
        }
    }

    // 위·아래 벽 한 줄. door = 가운데 문 조각(폭 7.5) + 남은 폭을 늘린 벽으로 채움
    void EndWall(float z, float hw, bool door, float y)
    {
        if (!door)
        {
            for (float x = -hw + 2.5f; x < hw; x += 5f)
                Piece(wall, x, y, z, 0f);
            return;
        }
        Piece(wallDoor, 0f, y, z, 0f);                // 폭 7.5 (가운데 구멍 2.5 × 3.2)
        float side = hw - 3.75f;                        // 문 조각 양옆에 남은 폭
        int n = Mathf.CeilToInt(side / 5f - 0.01f);     // 벽 몇 개로 채울지
        float w = side / n;                             // 벽 하나의 실제 폭
        for (int i = 0; i < n; i++)
        {
            float x = 3.75f + w * (i + 0.5f);
            Piece(wall, -x, y, z, 0f, w / 5f);
            Piece(wall,  x, y, z, 0f, w / 5f);
        }
    }

    // 위·아래 벽 충돌. door = 문 구멍(폭 2.5, 높이 3.2)만 비움
    void EndWallCollision(string name, float z, float hw, float h, bool door)
    {
        if (!door)
        {
            Box("Col_" + name, new Vector3(0f, h / 2f, z), new Vector3(hw * 2f + 4f, h, 2f));
            return;
        }
        float sideW = hw - 0.25f;                       // 옆벽 충돌과 살짝 겹치게
        float sideX = DoorW / 2f + sideW / 2f;
        Box("Col_" + name + "_L",   new Vector3(-sideX, h / 2f, z), new Vector3(sideW, h, 2f));
        Box("Col_" + name + "_R",   new Vector3( sideX, h / 2f, z), new Vector3(sideW, h, 2f));
        Box("Col_" + name + "_Top", new Vector3(0f, (DoorH + h) / 2f, z), new Vector3(DoorW, h - DoorH, 2f));
    }

    // ── 복도 (zFrom = 앞 방의 아래 안쪽 면, zTo = 다음 방의 위 안쪽 면) ──
    void BuildCorridor(string name, float zFrom, float zTo)
    {
        BeginGroup(name);
        float len = zFrom - zTo;                 // 12
        float mid = (zFrom + zTo) / 2f;

        // 바닥: 문 아래 틈을 메우는 타일(살짝 낮게) + 복도 타일
        Piece(tile, 0f, -1.26f, zFrom - 0.5f, 0f);
        Piece(tile, 0f, -1.26f, zTo + 0.5f, 0f);
        for (float z = zFrom - 3.5f; z > zTo + 1f; z -= 5f)
        {
            Piece(tile, 0f, -1.25f, z, 0f);
            Piece(wall, -2.5f - T, 0f, z, 90f);
            Piece(wall,  2.5f + T, 0f, z, 90f);
        }
        // 횃불 2개 (왼쪽 앞, 오른쪽 뒤)
        Piece(torch, -2.5f, TorchY, zFrom - 3.5f,  90f);
        Piece(torch,  2.5f, TorchY, zTo + 3.5f, -90f);

        Box("Col_Floor",  new Vector3( 0f, -0.1f, mid), new Vector3(7f, 0.2f, len));
        Box("Col_Wall_L", new Vector3(-3f,  2.5f, mid), new Vector3(1f, 5f, len));
        Box("Col_Wall_R", new Vector3( 3f,  2.5f, mid), new Vector3(1f, 5f, len));
        Box("Ceiling",    new Vector3( 0f,  5.1f, mid), new Vector3(7f, 0.2f, len), true);
        NoMonsterZone(new Vector3(0f, 2f, mid), new Vector3(7f, 6f, len));
    }

    // ── 보스방 뒤 막다른 출구 복도 (여기 들어오면 EscapeTrigger가 "탈출 성공!") ──
    void BuildExitCorridor(float zFrom)
    {
        BeginGroup("ExitCorridor");
        float zEnd = zFrom - ExitLength;
        float mid = (zFrom + zEnd) / 2f;

        Piece(tile, 0f, -1.26f, zFrom - 0.5f, 0f);
        Piece(tile, 0f, -1.25f, zFrom - 3.5f, 0f);
        Piece(wall, -2.5f - T, 0f, zFrom - 3.5f, 90f);
        Piece(wall,  2.5f + T, 0f, zFrom - 3.5f, 90f);
        Piece(wall, 0f, 0f, zEnd - T, 0f);              // 막다른 벽
        Piece(torch, 0f, TorchY, zEnd, 0f);             // 끝 벽 횃불

        Box("Col_Floor",  new Vector3( 0f, -0.1f, mid), new Vector3(7f, 0.2f, ExitLength));
        Box("Col_Wall_L", new Vector3(-3f,  2.5f, mid), new Vector3(1f, 5f, ExitLength));
        Box("Col_Wall_R", new Vector3( 3f,  2.5f, mid), new Vector3(1f, 5f, ExitLength));
        Box("Col_End",    new Vector3( 0f,  2.5f, zEnd - 0.5f), new Vector3(7f, 5f, 1f));
        Box("Ceiling",    new Vector3( 0f,  5.1f, mid), new Vector3(7f, 0.2f, ExitLength), true);
        NoMonsterZone(new Vector3(0f, 2f, mid), new Vector3(7f, 6f, ExitLength));
    }

    // 몬스터 길찾기 금지 구역: 이 상자 안은 NavMesh를 굽지 않음 ("Not Walkable")
    // → 몬스터(해골·보스)는 복도로 나올 수 없고 자기 방 안에만 머문다. 플레이어는 상관없음.
    void NoMonsterZone(Vector3 center, Vector3 size)
    {
        Transform t = NewEmpty("NoMonsterZone", collision.parent);
        t.gameObject.layer = LayerMask.NameToLayer("Environment");   // 길찾기 굽기는 Environment 레이어만 봄
        var v = t.gameObject.AddComponent<NavMeshModifierVolume>();
        v.center = center;
        v.size = size;
        v.area = 1;          // 1 = Not Walkable
    }

    // ───── 도우미 함수 ─────

    void BeginGroup(string name)
    {
        Transform group = NewEmpty(name, transform);
        visual = NewEmpty("Visual", group);
        collision = NewEmpty("Collision", group);
    }

    Transform NewEmpty(string name, Transform parent)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Register(go);
        return go.transform;
    }

    // KayKit 조각 하나 놓기 (Visual 아래). scaleX = 가로로 늘리는 배율
    void Piece(GameObject prefab, float x, float y, float z, float rotY, float scaleX = 1f)
    {
        if (prefab == null)
        {
            Debug.LogError("LevelBuilder: 비어 있는 조각 칸이 있습니다. 인스펙터를 확인하세요.");
            return;
        }
        GameObject go;
#if UNITY_EDITOR
        go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);
#else
        go = Instantiate(prefab, visual);
#endif
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = new Vector3(scaleX, 1f, 1f);
        Register(go);
    }

    // 크기를 세 방향으로 따로 줄여서 놓기 (계단)
    void PieceScaled(GameObject prefab, Vector3 pos, float rotY, Vector3 scale)
    {
        Piece(prefab, pos.x, pos.y, pos.z, rotY);
        if (prefab != null) visual.GetChild(visual.childCount - 1).localScale = scale;
    }

    // 기울어진 충돌 상자 (경사로)
    void Box(string name, Vector3 center, Vector3 size, Quaternion rot)
    {
        Box(name, center, size);
        collision.GetChild(collision.childCount - 1).localRotation = rot;
    }

    // 충돌 상자 하나 놓기 (Collision 아래, Environment 레이어). visible = 천장처럼 보이게 둘지
    void Box(string name, Vector3 center, Vector3 size, bool visible = false)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(collision, false);
        go.transform.localPosition = center;
        go.transform.localScale = size;
        go.layer = LayerMask.NameToLayer("Environment");

        MeshRenderer r = go.GetComponent<MeshRenderer>();
        if (visible && ceilingMaterial != null) r.sharedMaterial = ceilingMaterial;
        else r.enabled = false;
        Register(go);
    }

    void Register(GameObject go)
    {
#if UNITY_EDITOR
        Undo.RegisterCreatedObjectUndo(go, "Build Level");
#endif
    }
}
