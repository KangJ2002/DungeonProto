using System.Collections.Generic;
using UnityEngine;

// 강화 종류 8가지
public enum UpgradeId { Spread, Pierce, Burn, Explode, FireField, Chain, MultiShot, Homing }

// 보상 강화 (무리를 다 잡으면 나오는 마법서 → 카드 3장 중 1장)
// - 연발·갈래·연쇄 번개·화상은 같은 카드를 또 고르면 단계가 올라감 (최대 3단계). 나머지는 한 번만
// - 고른 강화는 static이라 체크포인트로 다시 시작해도 남는다. 시작 화면으로 돌아가면 지운다 (GameManager)
// - 강화 수치는 모두 여기에 모아 둠 (바꾸기 쉽게)
public static class Upgrades
{
    // ── 수치 ──
    public const int MaxStack = 3;              // 겹치는 강화의 최대 단계
    public const float MultiShotGap = 0.12f;    // 연발: 발 사이 간격
    public const float MultiShotDamage = 0.7f;  //       두 번째 발부터 피해 비율
    public const float SpreadAngle = 10f;       // 갈래: 옆으로 벌어지는 각도 (한 칸)
    public const float SpreadDamage = 0.5f;     //       옆 파이어볼 피해 비율
    public const int PierceCount = 2;           // 관통: 뚫고 더 맞히는 몬스터 수
    public const float BurnTime = 3f;           // 화상: 타는 시간
    public const float BurnTick = 0.5f;         //       피해 간격
    public const float ExplodeRadius = 2.5f;    // 터짐: 폭발 반지름
    public const float ExplodeDamage = 0.5f;    //       피해 비율 (파이어볼 피해 × 0.5)
    public const float FieldTime = 3f;          // 불바다: 남는 시간
    public const float FieldTick = 0.5f;        //         피해 간격
    public const int FieldDamage = 5;           //         한 번 피해
    public const float ChainRange = 6f;         // 연쇄 번개: 튀는 거리
    public const float ChainDamage = 0.4f;      //            피해 비율 (파이어볼 피해 × 0.4)
    public const float HomingAngle = 30f;       // 유도: 앞쪽 이 각도 안의 몬스터만 따라감
    public const float HomingRange = 20f;       //       찾는 거리
    public const float HomingTurn = 90f;        //       1초에 꺾이는 각도 (약하게)

    // ── 단계에 따라 바뀌는 값 ──
    public static int ExtraShots => Level(UpgradeId.MultiShot);              // 연발: 더 나가는 발 수 (1단계 = 2연발)
    public static int SpreadBalls => Level(UpgradeId.Spread) + 1;            // 갈래: 한 번에 나가는 수 (1단계 = 2갈래)
    public static int ChainTargets => Level(UpgradeId.Chain) + 1;            // 번개: 튀는 몬스터 수 (1단계 = 2마리)
    public static int BurnDamage => BurnDamageAt(Level(UpgradeId.Burn));     // 화상: 한 번 피해 (3 / 5 / 7)
    static int BurnDamageAt(int level) => 1 + 2 * level;

    static readonly Dictionary<UpgradeId, int> levels = new Dictionary<UpgradeId, int>();   // 강화 → 단계
    static readonly List<UpgradeId> order = new List<UpgradeId>();                          // 얻은 순서 (목록 표시용)
    static readonly HashSet<int> claimed = new HashSet<int>();                              // 보상을 받은 무리 번호

    public static event System.Action Changed;   // 강화를 얻거나 지우면 알림 (HUD 목록이 다시 씀)

    public static IEnumerable<UpgradeId> Owned => order;
    public static int Level(UpgradeId id) => levels.TryGetValue(id, out int l) ? l : 0;
    public static bool Has(UpgradeId id) => Level(id) > 0;
    public static bool Stacks(UpgradeId id) =>
        id == UpgradeId.MultiShot || id == UpgradeId.Spread || id == UpgradeId.Chain || id == UpgradeId.Burn;
    public static int MaxLevel(UpgradeId id) => Stacks(id) ? MaxStack : 1;

    // 무리 번호 = 구역 × 10 + 칸 (구역 2의 칸 1 = 21)
    public static int GroupKey(int room, int zone) => room * 10 + zone;
    public static bool Claimed(int key) => claimed.Contains(key);

    // 마법서에서 하나 골랐을 때
    public static void Claim(int key, UpgradeId id)
    {
        claimed.Add(key);
        if (!levels.ContainsKey(id)) order.Add(id);
        levels[id] = Level(id) + 1;
        Changed?.Invoke();
    }

    // 처음부터 새로 시작할 때
    public static void ResetRun()
    {
        levels.Clear();
        order.Clear();
        claimed.Clear();
        Changed?.Invoke();
    }

    // 에디터에서 Play를 누를 때마다 비움 (Domain Reload를 꺼 둔 경우 대비)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOnPlay()
    {
        levels.Clear();
        order.Clear();
        claimed.Clear();
        Changed = null;
    }

    // 아직 더 올릴 수 있는 강화 중 무작위 n개 (카드 3장)
    public static List<UpgradeId> RandomChoices(int n)
    {
        var list = new List<UpgradeId>();
        foreach (UpgradeId id in System.Enum.GetValues(typeof(UpgradeId)))
            if (Level(id) < MaxLevel(id)) list.Add(id);

        // 섞기: 뒤에서부터 하나씩, 앞쪽 무작위 자리와 바꿈
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        if (list.Count > n) list.RemoveRange(n, list.Count - n);
        return list;
    }

    // ── 이름·설명 (level = 그 단계일 때. 카드는 "고르면 될 단계", 목록은 "지금 단계") ──
    public static string Name(UpgradeId id, int level)
    {
        switch (id)
        {
            case UpgradeId.MultiShot: return Loc.F("{0}연발 파이어볼", level + 1);
            case UpgradeId.Spread:    return Loc.F("{0}갈래 파이어볼", level + 1);
            case UpgradeId.Chain:     return level <= 1 ? Loc.T("연쇄 번개") : Loc.F("연쇄 번개 {0}단계", level);
            case UpgradeId.Burn:      return level <= 1 ? Loc.T("화상") : Loc.F("화상 {0}단계", level);
            case UpgradeId.Pierce:    return Loc.T("관통 파이어볼");
            case UpgradeId.Explode:   return Loc.T("터지는 파이어볼");
            case UpgradeId.FireField: return Loc.T("불바다");
            default:                  return Loc.T("유도 파이어볼");
        }
    }

    public static string Description(UpgradeId id, int level)
    {
        switch (id)
        {
            case UpgradeId.MultiShot: return Loc.F("한 번에 파이어볼 {0}발이 연달아 나간다 (두 번째부터 피해 70%)", level + 1);
            case UpgradeId.Spread:    return Loc.F("파이어볼이 {0}갈래로 나간다 (옆 파이어볼 피해 50%)", level + 1);
            case UpgradeId.Chain:     return Loc.F("파이어볼이 맞으면 근처 몬스터 {0}마리에게 번개가 튄다 (피해 40%)", level + 1);
            case UpgradeId.Burn:      return Loc.F("파이어볼에 맞은 몬스터가 3초 동안 불에 탄다 (0.5초마다 {0})", BurnDamageAt(level));
            case UpgradeId.Pierce:    return Loc.T("몬스터를 뚫고 뒤의 몬스터를 2마리까지 더 맞힌다");
            case UpgradeId.Explode:   return Loc.T("파이어볼이 맞은 곳이 작게 터져 주변 몬스터도 맞힌다 (피해 50%)");
            case UpgradeId.FireField: return Loc.T("범위 폭발 자리에 3초 동안 불이 남는다 (0.5초마다 5)");
            default:                  return Loc.T("파이어볼이 조준선 근처 몬스터 쪽으로 살짝 휘어 날아간다");
        }
    }

    public static Color Tint(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.Chain:     return new Color(1f, 0.95f, 0.55f);   // 번개 = 밝은 노랑
            case UpgradeId.FireField:
            case UpgradeId.Burn:      return new Color(1f, 0.42f, 0.15f);   // 불 = 진한 주황
            default:                  return new Color(1f, 0.62f, 0.2f);    // 파이어볼 = 주황
        }
    }
}
