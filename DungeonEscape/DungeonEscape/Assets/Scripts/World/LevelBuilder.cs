using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// 복도 + 보스방(30×30) + 출구 복도를 KayKit 조각으로 자동 배치하는 "도구" 스크립트
// - 게임 중에는 아무 일도 하지 않는다. 에디터에서 한 번 실행해 조각을 놓는 용도.
// - 컴포넌트 이름 오른쪽 ⋮ 메뉴 → "1. 복도·보스방 만들기"
// - 다시 누르면 지우고 새로 만든다. Ctrl+Z로 되돌릴 수 있다.
// - 이 오브젝트는 반드시 Position (0,0,0), Rotation (0,0,0), Scale (1,1,1)에 둔다.
//
// 좌표 (Z가 작을수록 더 깊이 들어감)
//   복도:      z = -16 ~ -26 (폭 5, 천장 5)
//   보스방:    z = -27 ~ -57 (30 × 30, 가운데 z = -42, 천장 8)
//   출구 복도: z = -58 ~ -63 (폭 5, 막다른 길)
public class LevelBuilder : MonoBehaviour
{
    [Header("KayKit 조각 (Project 창에서 끌어다 넣기)")]
    public GameObject tile;       // tileBrickB_medium
    public GameObject wall;       // wall
    public GameObject wallDoor;   // wall_door
    public GameObject pillar;     // pillar
    public GameObject torch;      // Prefabs/Torch (1단계에서 만든 횃불 프리팹)

    [Header("보이는 천장 색")]
    public Material ceilingMaterial;   // M_Ceiling

    const float T = 0.9375f;     // 벽 조각 두께(1.875)의 절반: 벽 안쪽 면 → 벽 가운데까지
    const float CZ = -42f;       // 보스방 가운데 Z
    const float TorchY = 2.2f;   // 횃불 높이 (방 1과 같음 → 불꽃 3.2m)
    static readonly float[] Grid6 = { -12.5f, -7.5f, -2.5f, 2.5f, 7.5f, 12.5f };  // 5m 칸 6개의 가운데

    Transform visual;      // 지금 만드는 구역의 "보이는 조각" 묶음
    Transform collision;   // 지금 만드는 구역의 "충돌 큐브" 묶음

    [ContextMenu("1. 복도·보스방 만들기")]
    void Build()
    {
        Clear();
        BuildCorridor();
        BuildRoom4();
        BuildExitCorridor();
        Debug.Log("복도·보스방을 만들었습니다. Ctrl+S로 씬을 저장하세요.");
    }

    [ContextMenu("2. 만든 것 모두 지우기")]
    void Clear()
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

    // ── 복도 (방 1 → 보스방) ──
    void BuildCorridor()
    {
        BeginGroup("Corridor");

        // 바닥 2장 (z -16 ~ -26)
        Piece(tile, 0f, -1.25f, -18.5f, 0f);
        Piece(tile, 0f, -1.25f, -23.5f, 0f);

        // 옆벽: 안쪽 면이 x = ±2.5
        foreach (float z in new[] { -18.5f, -23.5f })
        {
            Piece(wall, -2.5f - T, 0f, z, 90f);
            Piece(wall,  2.5f + T, 0f, z, 90f);
        }

        // 횃불 2개 (왼쪽 앞, 오른쪽 뒤)
        Piece(torch, -2.5f, TorchY, -18.5f,  90f);
        Piece(torch,  2.5f, TorchY, -23.5f, -90f);

        // 충돌
        Box("Col_Floor",  new Vector3( 0f, -0.1f, -21f), new Vector3(7f, 0.2f, 10f));
        Box("Col_Wall_L", new Vector3(-3f,  2.5f, -21f), new Vector3(1f, 5f, 10f));
        Box("Col_Wall_R", new Vector3( 3f,  2.5f, -21f), new Vector3(1f, 5f, 10f));
        // 방 1 앞벽의 "보이는 조각"이 충돌 큐브보다 복도 쪽으로 두꺼워서 그만큼 더 막음 (문 구멍만 비움)
        Box("Col_Room1Back_L",   new Vector3(-1.875f, 2.5f, -16.5f), new Vector3(1.25f, 5f, 1f));
        Box("Col_Room1Back_R",   new Vector3( 1.875f, 2.5f, -16.5f), new Vector3(1.25f, 5f, 1f));
        Box("Col_Room1Back_Top", new Vector3( 0f,     4.1f, -16.5f), new Vector3(2.5f, 1.8f, 1f));
        // 보이는 천장 (높이 5)
        Box("Ceiling", new Vector3(0f, 5.1f, -21f), new Vector3(7f, 0.2f, 10f), true);
    }

    // ── 보스방 (30 × 30, 천장 8) ──
    void BuildRoom4()
    {
        BeginGroup("Room4");

        // 바닥 6 × 6 = 36장
        foreach (float x in Grid6)
            foreach (float z in Grid6)
                Piece(tile, x, -1.25f, CZ + z, 0f);

        // 두 줄(높이 0, 5)로 쌓는 것들
        foreach (float y in new[] { 0f, 5f })
        {
            // 왼쪽·오른쪽 벽 (안쪽 면 x = ±15)
            foreach (float z in Grid6)
            {
                Piece(wall, -15f - T, y, CZ + z, 90f);
                Piece(wall,  15f + T, y, CZ + z, 90f);
            }
            // 네 모서리 기둥 (벽 이음새 가리기)
            foreach (float sx in new[] { -1f, 1f })
            {
                Piece(pillar, sx * (15f + T), y, -27f + T, 0f);
                Piece(pillar, sx * (15f + T), y, -57f - T, 0f);
            }
            // 방 안 기둥 4개 (가운데에서 대각선 9m ≈ (±6.4, ±6.4))
            foreach (float sx in new[] { -1f, 1f })
                foreach (float sz in new[] { -1f, 1f })
                    Piece(pillar, sx * 6.4f, y, CZ + sz * 6.4f, 0f);
        }

        // 입구 벽 (안쪽 면 z = -27), 출구 벽 (안쪽 면 z = -57)
        DoorWall(-27f + T);
        DoorWall(-57f - T);

        // 횃불 6개: 왼쪽·오른쪽 벽 가운데 + 입구 벽 양쪽 + 출구 벽 양쪽
        Piece(torch, -15f, TorchY, CZ,   90f);
        Piece(torch,  15f, TorchY, CZ,  -90f);
        Piece(torch,  -9f, TorchY, -27f, 180f);
        Piece(torch,   9f, TorchY, -27f, 180f);
        Piece(torch,  -9f, TorchY, -57f,   0f);
        Piece(torch,   9f, TorchY, -57f,   0f);

        // 충돌 (벽 두께 2: 안쪽 면은 정확히 ±15, -27, -57)
        Box("Col_Floor",  new Vector3(  0f, -0.1f, CZ), new Vector3(32f, 0.2f, 32f));
        Box("Col_Wall_L", new Vector3(-16f,  4f,   CZ), new Vector3(2f, 8f, 34f));
        Box("Col_Wall_R", new Vector3( 16f,  4f,   CZ), new Vector3(2f, 8f, 34f));
        DoorWallCollision("Entrance", -26f);
        DoorWallCollision("Exit", -58f);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Box("Col_Pillar", new Vector3(sx * 6.4f, 4f, CZ + sz * 6.4f), new Vector3(2f, 8f, 2f));
        // 보이는 천장 (높이 8)
        Box("Ceiling", new Vector3(0f, 8.1f, CZ), new Vector3(34f, 0.2f, 34f), true);
    }

    // 문이 있는 벽 한 면: 아랫줄 = 문 조각 + 양쪽에 조금 늘린 벽 2개씩, 윗줄 = 보통 벽 6개
    void DoorWall(float z)
    {
        Piece(wallDoor, 0f, 0f, z, 0f);                     // 폭 7.5 (가운데 구멍 2.5 × 3.2)
        foreach (float sx in new[] { -1f, 1f })
        {
            Piece(wall, sx * 6.5625f,  0f, z, 0f, 1.125f);  // 남은 11.25m를 5.625m 두 개로
            Piece(wall, sx * 12.1875f, 0f, z, 0f, 1.125f);
        }
        foreach (float x in Grid6)
            Piece(wall, x, 5f, z, 0f);
    }

    // 문이 있는 벽의 충돌: 문 구멍(폭 2.5, 높이 3.2)만 비우고 막음
    void DoorWallCollision(string name, float z)
    {
        Box("Col_" + name + "_L",   new Vector3(-8.625f, 4f,   z), new Vector3(14.75f, 8f,   2f));
        Box("Col_" + name + "_R",   new Vector3( 8.625f, 4f,   z), new Vector3(14.75f, 8f,   2f));
        Box("Col_" + name + "_Top", new Vector3( 0f,     5.6f, z), new Vector3(2.5f,   4.8f, 2f));
    }

    // ── 출구 뒤 막다른 복도 (16단계에서 여기 들어오면 "탈출 성공!") ──
    void BuildExitCorridor()
    {
        BeginGroup("ExitCorridor");

        Piece(tile, 0f, -1.25f, -60.5f, 0f);
        Piece(wall, -2.5f - T, 0f, -60.5f, 90f);
        Piece(wall,  2.5f + T, 0f, -60.5f, 90f);
        Piece(wall, 0f, 0f, -63f - T, 0f);          // 막다른 벽
        Piece(torch, 0f, TorchY, -63f, 0f);         // 끝 벽 횃불

        Box("Col_Floor",  new Vector3( 0f, -0.1f, -60.5f), new Vector3(7f, 0.2f, 5f));
        Box("Col_Wall_L", new Vector3(-3f,  2.5f, -60.5f), new Vector3(1f, 5f, 5f));
        Box("Col_Wall_R", new Vector3( 3f,  2.5f, -60.5f), new Vector3(1f, 5f, 5f));
        Box("Col_End",    new Vector3( 0f,  2.5f, -63.5f), new Vector3(7f, 5f, 1f));
        Box("Ceiling",    new Vector3( 0f,  5.1f, -60.5f), new Vector3(7f, 0.2f, 5f), true);
    }

    // ───── 도우미 함수 ─────

    // 구역 하나 시작: 구역 이름 아래에 Visual, Collision 묶음을 만든다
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
        go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual);   // 원본과 연결된 채로 놓기
#else
        go = Instantiate(prefab, visual);
#endif
        go.transform.localPosition = new Vector3(x, y, z);
        go.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = new Vector3(scaleX, 1f, 1f);
        Register(go);
    }

    // 충돌 큐브 하나 놓기 (Collision 아래, Environment 레이어). visible = 천장처럼 보이게 둘지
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
        else r.enabled = false;                 // 보이지 않는 벽
        Register(go);
    }

    // 에디터에서 Ctrl+Z로 되돌릴 수 있게 기록 (씬이 "바뀜"으로 표시되어 저장도 됨)
    void Register(GameObject go)
    {
#if UNITY_EDITOR
        Undo.RegisterCreatedObjectUndo(go, "Build Level");
#endif
    }
}