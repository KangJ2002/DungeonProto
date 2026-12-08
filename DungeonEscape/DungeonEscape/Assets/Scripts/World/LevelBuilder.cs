using UnityEngine;

// 동굴 던전의 "모양"을 정하는 곳 (수치와 계산만. 실제로 조각을 놓는 일은 Editor/DungeonCaveSetup.cs가 한다)
// 게임 중에는 아무 일도 하지 않는다. 씬의 Level 오브젝트에 붙어 있는 표시용 컴포넌트.
//
// 동굴 모양 규칙 (앞 = -Z, Z가 작을수록 더 깊이 들어감)
//   - 어떤 깊이 z에서든 동굴은 "가운데 x(CenterX)"에서 좌우로 "반폭(HalfWidth)"만큼 열려 있다.
//     → 안에 있는지: |x - CenterX(z)| < HalfWidth(z)
//   - 구역 1·2·3은 반타원처럼 한쪽으로 불룩하게 휘었다가 끝에서 다시 가운데(x = 0)로 돌아온다.
//     구역 1은 왼쪽, 2는 오른쪽, 3은 왼쪽 (번갈아)
//   - 40m 칸마다 가운데는 넓은 동굴 방(몬스터 한 무리), 칸과 칸 사이는 좁은 목
//   - 구역과 구역 사이는 곧은 좁은 통로 (x = 0)
//   - 맨 끝은 둥근 보스 동굴, 그 뒤 짧은 출구 통로
public class LevelBuilder : MonoBehaviour
{
    // ── 구역 배치표 ──
    // 이름, 넓은 곳 반폭, 시작 Z(입구 쪽), 길이, 천장 높이(가운데), 휘는 방향(-1 왼쪽, +1 오른쪽), 휘는 정도(m)
    // 시작 Z = 앞 구역 끝 - 통로 12m (구역 1: 15 → -105, 구역 2: -117 → -237, 구역 3: -249 → -409)
    public static readonly RoomInfo Room1 = new RoomInfo("Room1", 16.5f, 15f, 120f, 7.5f, -1f, 18f);
    public static readonly RoomInfo Room2 = new RoomInfo("Room2", 19.5f, -117f, 120f, 7.5f, 1f, 21f);
    public static readonly RoomInfo Room3 = new RoomInfo("Room3", 21f, -249f, 160f, 9f, -1f, 24f);
    // 보스 동굴: 반지름 21의 원 (가운데 Z = -442). 휘지 않음
    public static readonly RoomInfo Boss = new RoomInfo("BossRoom", 21f, -421f, 42f, 10f, 0f, 0f);
    static readonly RoomInfo[] Rooms = { Room1, Room2, Room3 };

    public const float ZoneLen = 40f;                                   // 구역 안의 "칸" 하나 길이
    public static int ZoneCount(RoomInfo r) => Mathf.RoundToInt(r.length / ZoneLen);
    public static float ZoneZ(RoomInfo r, int i) => r.zTop - ZoneLen * (i + 0.5f);   // i번째 칸 가운데 Z

    public const float NeckHalf = 4.5f;      // 좁은 목·통로의 반폭 (폭 9m)
    public const float DoorHalf = 2.8f;      // 보스 동굴 바위 문 자리의 반폭 (바위가 딱 막도록)
    public const float CorridorCeiling = 5.5f;
    public const float EdgeY = 4.9f;         // 벽과 만나는 천장 가장자리 높이 (벽 조각 높이보다 조금 낮게 → 틈이 안 보임)
    public const float ExitLength = 8f;      // 보스 동굴 뒤 출구 통로 길이

    public static float StartZ => Room1.zTop;                           // 동굴 맨 앞 (막힌 벽)
    public static float EndZ => Boss.ZBottom - ExitLength;              // 동굴 맨 끝 (막힌 벽)
    public static float EntranceDoorZ => Boss.zTop + 1f;                // 보스 동굴 입구 바위 문
    public static float ExitDoorZ => Boss.ZBottom - 1f;                 // 보스 동굴 출구 바위 문

    public class RoomInfo
    {
        public string name;
        public float halfW, zTop, length, ceiling, side, bend;
        public float ZBottom => zTop - length;
        public float CenterZ => zTop - length / 2f;
        public RoomInfo(string n, float hw, float zt, float len, float ceil, float sd, float bd)
        { name = n; halfW = hw; zTop = zt; length = len; ceiling = ceil; side = sd; bend = bd; }
        public bool Contains(float z) => z <= zTop && z >= ZBottom;
    }

    // z 깊이에서 동굴 길의 가운데 x
    // 구역 안에서는 사인 곡선 반 바퀴(0 → 최대 → 0)라서 처음과 끝은 언제나 x = 0
    public static float CenterX(float z)
    {
        foreach (RoomInfo r in Rooms)
            if (r.Contains(z))
            {
                float t = (r.zTop - z) / r.length;                       // 0(입구) → 1(출구)
                return r.side * r.bend * Mathf.Sin(Mathf.PI * t);
            }
        return 0f;
    }

    // z 깊이에서 동굴의 반폭 (가운데에서 벽까지)
    public static float HalfWidth(float z)
    {
        float hw = NeckHalf;

        // 구역 1·2·3: 칸 가운데는 넓고, 칸 경계 쪽 2m는 좁은 목, 그 사이 6m 동안 넓어짐
        foreach (RoomInfo r in Rooms)
            if (r.Contains(z))
            {
                float u = (r.zTop - z) % ZoneLen;                       // 칸 안에서 몇 m 들어왔는지
                float d = Mathf.Min(u, ZoneLen - u);                    // 가까운 칸 경계까지 거리
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2f, 8f, d));
                hw = Mathf.Lerp(NeckHalf, r.halfW, k);
            }

        // 보스 동굴: 원 (원이 좁은 곳은 통로 폭 유지)
        float dz = z - Boss.CenterZ;
        float rr = Boss.halfW;
        if (Mathf.Abs(dz) < rr) hw = Mathf.Max(hw, Mathf.Sqrt(rr * rr - dz * dz));

        // 바위 문 자리는 문 폭에 맞게 좁힘 (앞뒤 3m에 걸쳐 깔때기처럼 부드럽게)
        float dd = Mathf.Min(Mathf.Abs(z - EntranceDoorZ), Mathf.Abs(z - ExitDoorZ));
        if (dd < 4f)
            hw = Mathf.Min(hw, Mathf.Lerp(DoorHalf, NeckHalf, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 4f, dd))));
        return hw;
    }

    // z 깊이의 가운데 천장 높이 (구역마다 다르고, 경계에서는 6m에 걸쳐 부드럽게 바뀜)
    public static float CeilingAt(float z)
    {
        float sum = 0f;
        for (int i = -3; i <= 3; i++) sum += RawCeiling(z + i);
        return sum / 7f;
    }

    static float RawCeiling(float z)
    {
        foreach (RoomInfo r in Rooms)
            if (r.Contains(z)) return r.ceiling;
        if (Mathf.Abs(z - Boss.CenterZ) < Boss.halfW) return Boss.ceiling;
        return CorridorCeiling;
    }

    // 동굴 안에 있는지 (벽에서 margin만큼 더 안쪽이어야 true)
    public static bool Inside(float x, float z, float margin = 0f)
    {
        if (z > StartZ - margin || z < EndZ + margin) return false;
        return Mathf.Abs(x - CenterX(z)) < HalfWidth(z) - margin;
    }

    // 길이 나아가는 방향 (앞 = -Z 쪽). 장식·단상을 길에 맞춰 돌릴 때 씀
    public static Vector3 Forward(float z)
    {
        float dx = CenterX(z - 0.5f) - CenterX(z + 0.5f);
        return new Vector3(dx, 0f, -1f).normalized;
    }

    // 칸 가운데 기준 좌표 → 실제 위치
    // side: 길 가운데에서 옆으로 몇 m (+ 오른쪽), dz: 칸 가운데에서 앞뒤로 몇 m (+ 입구 쪽)
    // 벽에 너무 붙지 않게 옆 거리는 (반폭 - wallGap) 안으로 줄인다
    public static Vector3 ZonePoint(RoomInfo r, int zone, float side, float y, float dz, float wallGap = 1.5f)
    {
        float z = ZoneZ(r, zone) + dz;
        float lim = HalfWidth(z) - wallGap;
        return new Vector3(CenterX(z) + Mathf.Clamp(side, -lim, lim), y, z);
    }

    // 방 3 단상 (바위 언덕): 칸 1·3의 양쪽 벽 쪽. 높이 2.5, 길이 13, 양 끝에 길이 4 경사로
    public const float PlatformH = 2.5f, PlatformLen = 13f, StairLen = 4f, PlatformSide = 18f, PlatformW = 5f;
}
