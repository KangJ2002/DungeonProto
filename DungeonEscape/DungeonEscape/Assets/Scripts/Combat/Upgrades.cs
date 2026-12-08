using System.Collections.Generic;
using UnityEngine;

// 강화 종류 10가지 (Power = 마력 강화, Haste = 빠른 손)
public enum UpgradeId { Spread, Pierce, Burn, Explode, FireField, Chain, MultiShot, Homing, Power, Haste }

// 보상 강화 (무리를 다 잡으면 나오는 마법서 → 카드 3장 중 1장)
// - 모든 강화는 같은 카드를 또 고르면 단계가 올라감 (최대 5단계)
// - 고른 강화는 static이라 체크포인트로 다시 시작해도 남는다. 시작 화면으로 돌아가면 지운다 (GameManager)
// - 강화 수치는 모두 여기에 모아 둠 (바꾸기 쉽게). L = 지금 단계 (없으면 0)
public static class Upgrades
{
    public const int MaxStack = 5;              // 최대 단계

    // ── 단계마다 바뀌는 수치 ──
    // 연발: 2 → 3 → 4 → 5 → 6연발. 두 번째 발부터 피해 60%. 다 쏘는 데 0.3초 안 (빠른 손과 겹쳐도 다음 공격 전에 끝나게)
    public static int ExtraShots => Level(UpgradeId.MultiShot);
    public const float MultiShotDamage = 0.6f;
    public static float MultiShotGap => Mathf.Min(0.12f, 0.3f / Mathf.Max(1, ExtraShots));

    // 갈래: 2 → 3 → 4 → 5 → 6갈래. 옆 파이어볼 피해 45%
    public static int SpreadBalls => Level(UpgradeId.Spread) + 1;
    public const float SpreadHalfAngle = 55f;   // 옆 파이어볼이 펴지는 한쪽 끝 각도 (양쪽 합쳐 110°, 갈래 수와 상관없음)
    public const float SpreadDamage = 0.45f;

    // 관통: 뚫고 더 맞히는 몬스터 2 → 3 → 4 → 5 → 6마리 (없으면 0)
    public static int PierceCount => Has(UpgradeId.Pierce) ? Level(UpgradeId.Pierce) + 1 : 0;

    // 화상: 3초 동안 0.5초마다 3 / 6 / 9 / 12 / 15
    public const float BurnTime = 3f;
    public const float BurnTick = 0.5f;
    public static int BurnDamage => BurnDamageAt(Level(UpgradeId.Burn));
    static int BurnDamageAt(int level) => 3 * level;

    // 터짐: 반지름 2.5 → 4.1m, 피해 50 → 90%
    public static float ExplodeRadius => ExplodeRadiusAt(Level(UpgradeId.Explode));
    public static float ExplodeDamage => ExplodeDamageAt(Level(UpgradeId.Explode));
    static float ExplodeRadiusAt(int level) => 2.5f + 0.4f * Step(level);
    static float ExplodeDamageAt(int level) => 0.5f + 0.1f * Step(level);

    // 불바다: 3 → 5초, 0.5초마다 5 → 17
    public const float FieldTick = 0.5f;
    public static float FieldTime => FieldTimeAt(Level(UpgradeId.FireField));
    public static int FieldDamage => FieldDamageAt(Level(UpgradeId.FireField));
    static float FieldTimeAt(int level) => 3f + 0.5f * Step(level);
    static int FieldDamageAt(int level) => 5 + 3 * Step(level);

    // 연쇄 번개: 2 → 6마리, 6m 안, 피해 40%
    public static int ChainTargets => Level(UpgradeId.Chain) + 1;
    public const float ChainRange = 6f;
    public const float ChainDamage = 0.4f;

    // 유도 (약하게): 20m 안, 앞쪽 20 → 30° 안의 몬스터 쪽으로 1초에 40 → 80° 꺾임
    // → 조준이 거의 맞으면 휘어서 맞고, 많이 빗나가면 휘긴 해도 못 맞힐 수 있음
    //   (빠르기 20 기준: 1단계로 10m 앞 몬스터는 약 10° 빗나간 것까지 맞음, 20m 앞은 약 20°)
    public const float HomingRange = 20f;
    public static float HomingAngle => 20f + 2.5f * Step(Level(UpgradeId.Homing));
    public static float HomingTurn => HomingTurnAt(Level(UpgradeId.Homing));
    static float HomingTurnAt(int level) => 40f + 10f * Step(level);

    // 마력 강화: 파이어볼·범위 폭발 피해 +15% / 단계
    public static float DamageMult => 1f + 0.15f * Level(UpgradeId.Power);
    static int PowerPercent(int level) => 15 * level;

    // 빠른 손: 파이어볼 쿨타임 ÷ (1 + 0.12 × 단계)  (5단계 = 0.55초 → 0.34초)
    public static float CooldownMult => CooldownMultAt(Level(UpgradeId.Haste));
    static float CooldownMultAt(int level) => 1f / (1f + 0.12f * level);

    static int Step(int level) => Mathf.Max(1, level) - 1;   // 1단계 = 0, 2단계 = 1 ...
    static int Percent(float ratio) => Mathf.RoundToInt(ratio * 100f);

    static readonly Dictionary<UpgradeId, int> levels = new Dictionary<UpgradeId, int>();   // 강화 → 단계
    static readonly List<UpgradeId> order = new List<UpgradeId>();                          // 얻은 순서 (목록 표시용)
    static readonly HashSet<int> claimed = new HashSet<int>();                              // 보상을 받은 무리 번호

    public static event System.Action Changed;   // 강화를 얻거나 지우면 알림 (HUD 목록이 다시 씀)

    public static IEnumerable<UpgradeId> Owned => order;
    public static int Level(UpgradeId id) => levels.TryGetValue(id, out int l) ? l : 0;
    public static bool Has(UpgradeId id) => Level(id) > 0;
    public static int MaxLevel(UpgradeId id) => MaxStack;

    // 무리 번호 = 구역 × 10 + 칸 (구역 2의 칸 1 = 21)
    public static int GroupKey(int room, int zone) => room * 10 + zone;
    public static bool Claimed(int key) => claimed.Contains(key);

    // 마법서에서 하나 골랐을 때
    public static void Claim(int key, UpgradeId id)
    {
        claimed.Add(key);
        if (!levels.ContainsKey(id)) order.Add(id);
        levels[id] = Mathf.Min(MaxLevel(id), Level(id) + 1);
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
        }
        string name = Loc.T(BaseName(id));
        return level <= 1 ? name : Loc.F("{0} {1}단계", name, level);
    }

    static string BaseName(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.Chain:     return "연쇄 번개";
            case UpgradeId.Burn:      return "화상";
            case UpgradeId.Pierce:    return "관통 파이어볼";
            case UpgradeId.Explode:   return "터지는 파이어볼";
            case UpgradeId.FireField: return "불바다";
            case UpgradeId.Power:     return "마력 강화";
            case UpgradeId.Haste:     return "빠른 손";
            default:                  return "유도 파이어볼";
        }
    }

    public static string Description(UpgradeId id, int level)
    {
        switch (id)
        {
            case UpgradeId.MultiShot: return Loc.F("한 번에 파이어볼 {0}발이 연달아 나간다 (두 번째부터 피해 {1}%)", level + 1, Percent(MultiShotDamage));
            case UpgradeId.Spread:    return Loc.F("파이어볼이 {0}갈래로 나간다 (옆 파이어볼 피해 {1}%)", level + 1, Percent(SpreadDamage));
            case UpgradeId.Chain:     return Loc.F("파이어볼이 맞으면 근처 몬스터 {0}마리에게 번개가 튄다 (피해 {1}%)", level + 1, Percent(ChainDamage));
            case UpgradeId.Burn:      return Loc.F("파이어볼에 맞은 몬스터가 3초 동안 불에 탄다 (0.5초마다 {0})", BurnDamageAt(level));
            case UpgradeId.Pierce:    return Loc.F("몬스터를 뚫고 뒤의 몬스터를 {0}마리까지 더 맞힌다", level + 1);
            case UpgradeId.Explode:   return Loc.F("파이어볼이 맞은 곳이 터져 반지름 {0}m 안의 몬스터도 맞힌다 (피해 {1}%)",
                                                   ExplodeRadiusAt(level).ToString("0.#"), Percent(ExplodeDamageAt(level)));
            case UpgradeId.FireField: return Loc.F("범위 폭발 자리에 {0}초 동안 불이 남는다 (0.5초마다 {1})",
                                                   FieldTimeAt(level).ToString("0.#"), FieldDamageAt(level));
            case UpgradeId.Power:     return Loc.F("파이어볼·범위 폭발 피해 +{0}%", PowerPercent(level));
            case UpgradeId.Haste:     return Loc.F("파이어볼 쿨타임 -{0}%", Percent(1f - CooldownMultAt(level)));
            default:                  return Loc.F("파이어볼이 조준선 근처 몬스터 쪽으로 살짝 휘어 날아간다 (1초에 {0}° 꺾임)", Mathf.RoundToInt(HomingTurnAt(level)));
        }
    }

    public static Color Tint(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.Chain:     return new Color(1f, 0.95f, 0.55f);   // 번개 = 밝은 노랑
            case UpgradeId.FireField:
            case UpgradeId.Burn:      return new Color(1f, 0.42f, 0.15f);   // 불 = 진한 주황
            case UpgradeId.Power:     return new Color(1f, 0.35f, 0.3f);    // 힘 = 붉은빛
            case UpgradeId.Haste:     return new Color(0.55f, 0.9f, 1f);    // 빠르기 = 하늘색
            default:                  return new Color(1f, 0.62f, 0.2f);    // 파이어볼 = 주황
        }
    }
}
