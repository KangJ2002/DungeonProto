using System.Collections.Generic;
using UnityEngine;

// 강화 종류 6가지
public enum UpgradeId { Spread, Pierce, Burn, Explode, FireField, Chain }

// 구역 보상 강화 (구역을 다 잡으면 나오는 마법서 → 카드 3장 중 1장)
// - 고른 강화는 static이라 체크포인트로 다시 시작해도 남는다. 처음부터 새로 시작하면 지운다 (GameManager)
// - 강화 수치는 모두 여기에 모아 둠 (바꾸기 쉽게)
public static class Upgrades
{
    // ── 수치 ──
    public const int SpreadCount = 2;          // 갈래: 양옆에 더 나가는 파이어볼 수
    public const float SpreadAngle = 10f;      //       옆으로 벌어지는 각도
    public const float SpreadDamage = 0.5f;    //       옆 파이어볼 피해 비율
    public const int PierceCount = 2;          // 관통: 뚫고 더 맞히는 몬스터 수
    public const float BurnTime = 3f;          // 화상: 타는 시간
    public const float BurnTick = 0.5f;        //       피해 간격
    public const int BurnDamage = 3;           //       한 번 피해
    public const float ExplodeRadius = 2.5f;   // 터짐: 폭발 반지름
    public const float ExplodeDamage = 0.5f;   //       피해 비율 (파이어볼 피해 × 0.5)
    public const float FieldTime = 3f;         // 불바다: 남는 시간
    public const float FieldTick = 0.5f;       //         피해 간격
    public const int FieldDamage = 5;          //         한 번 피해
    public const float ChainRange = 6f;        // 연쇄 번개: 튀는 거리
    public const int ChainTargets = 2;         //            튀는 몬스터 수
    public const float ChainDamage = 0.4f;     //            피해 비율 (파이어볼 피해 × 0.4)

    static readonly HashSet<UpgradeId> owned = new HashSet<UpgradeId>();   // 가진 강화
    static readonly HashSet<int> claimedRooms = new HashSet<int>();        // 보상을 받은 구역 번호

    public static event System.Action Changed;   // 강화를 얻거나 지우면 알림 (HUD 목록이 다시 씀)

    public static IEnumerable<UpgradeId> Owned => owned;
    public static bool Has(UpgradeId id) => owned.Contains(id);
    public static bool Claimed(int room) => claimedRooms.Contains(room);

    // 마법서에서 하나 골랐을 때
    public static void Claim(int room, UpgradeId id)
    {
        claimedRooms.Add(room);
        owned.Add(id);
        Changed?.Invoke();
    }

    // 처음부터 새로 시작할 때 (GameManager)
    public static void ResetRun()
    {
        owned.Clear();
        claimedRooms.Clear();
        Changed?.Invoke();
    }

    // 에디터에서 Play를 누를 때마다 비움 (Domain Reload를 꺼 둔 경우 대비)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ClearOnPlay()
    {
        owned.Clear();
        claimedRooms.Clear();
        Changed = null;
    }

    // 아직 안 가진 강화 중 무작위 n개 (카드 3장)
    public static List<UpgradeId> RandomChoices(int n)
    {
        var list = new List<UpgradeId>();
        foreach (UpgradeId id in System.Enum.GetValues(typeof(UpgradeId)))
            if (!owned.Contains(id)) list.Add(id);

        // 섞기: 뒤에서부터 하나씩, 앞쪽 무작위 자리와 바꿈
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        if (list.Count > n) list.RemoveRange(n, list.Count - n);
        return list;
    }

    // ── 카드에 쓰는 이름·설명·색 (Loc.T = 지금 언어로) ──
    public static string Name(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.Spread:    return Loc.T("갈래 파이어볼");
            case UpgradeId.Pierce:    return Loc.T("관통 파이어볼");
            case UpgradeId.Burn:      return Loc.T("화상");
            case UpgradeId.Explode:   return Loc.T("터지는 파이어볼");
            case UpgradeId.FireField: return Loc.T("불바다");
            default:                  return Loc.T("연쇄 번개");
        }
    }

    public static string Description(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.Spread:    return Loc.T("양옆으로 작은 파이어볼 2발이 함께 나간다 (피해 50%)");
            case UpgradeId.Pierce:    return Loc.T("몬스터를 뚫고 뒤의 몬스터를 2마리까지 더 맞힌다");
            case UpgradeId.Burn:      return Loc.T("파이어볼에 맞은 몬스터가 3초 동안 불에 탄다 (0.5초마다 3)");
            case UpgradeId.Explode:   return Loc.T("파이어볼이 맞은 곳이 작게 터져 주변 몬스터도 맞힌다 (피해 50%)");
            case UpgradeId.FireField: return Loc.T("범위 폭발 자리에 3초 동안 불이 남는다 (0.5초마다 5)");
            default:                  return Loc.T("파이어볼이 맞으면 근처 몬스터 2마리에게 번개가 튄다 (피해 40%)");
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
