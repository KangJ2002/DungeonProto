using UnityEngine;

// 방패병 (근접 해골을 물려받음)
// - 앞쪽 ±60° 에서 날아온 파이어볼은 방패로 막음 (피해 20%만, 방패로 받아내는 동작)
// - 옆·뒤에서 온 파이어볼, 범위 폭발은 그대로 들어감
// - 느리게 돎 (데이터의 turnSpeed, 1초에 90°) → 순간이동으로 뒤를 잡을 수 있음
// - 평소엔 상체 레이어(Shield)가 방패를 든 자세, 공격할 때만 내림
public class ShieldEnemy : MeleeEnemy
{
    [Header("방패")]
    public float blockHalfAngle = 60f;     // 앞쪽 이 각도 안에서 온 파이어볼은 막음
    [Range(0f, 1f)] public float blockDamageRatio = 0.2f;   // 막았을 때 받는 피해 비율 (25 → 5)

    const int ShieldLayer = 1;             // Animator의 두 번째 레이어 (방패 든 상체)

    // 마지막으로 방패에 막힌 프레임 번호 → 파이어볼이 "지금 막혔는지" 보고 맞는 소리를 작게 냄
    public static int BlockedFrame = -1;

    protected override int ModifyDamage(DamageInfo info)
    {
        if (!info.isFireball || state == EnemyState.Dead) return info.amount;

        // 파이어볼이 온 쪽 = 날아온 방향의 반대. 그쪽이 내 앞쪽 각도 안이면 막음
        Vector3 from = -info.direction;
        from.y = 0f;
        if (from.sqrMagnitude < 0.001f) return info.amount;
        if (Vector3.Angle(transform.forward, from) > blockHalfAngle) return info.amount;

        animator.SetTrigger("BlockHit");   // 방패로 받아내는 동작
        BlockedFrame = Time.frameCount;
        AudioManager.Play(SoundId.ShieldBlock, transform.position + Vector3.up * 1.2f);
        return Mathf.Max(1, Mathf.RoundToInt(info.amount * blockDamageRatio));   // 최소 1
    }

    protected override void OnAttackStarted()
    {
        animator.SetLayerWeight(ShieldLayer, 0f);   // 도끼를 휘두를 땐 방패 자세 끄기
    }

    protected override void OnAttackEnded()
    {
        animator.SetLayerWeight(ShieldLayer, 1f);
    }

    protected override void OnDeath(DamageInfo info)
    {
        animator.SetLayerWeight(ShieldLayer, 0f);
        base.OnDeath(info);
    }
}
