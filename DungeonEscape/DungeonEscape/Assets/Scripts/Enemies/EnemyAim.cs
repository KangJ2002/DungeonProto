using UnityEngine;

// 몬스터 마법구 조준 (원거리 해골·강령술사·도깨비불이 함께 씀)
// 쏠 때마다 세 가지 중 하나를 확률로 고른다
//   - 앞을 내다보기 40% : 내가 움직이는 방향으로 마법구가 도착할 때쯤 있을 곳을 노림 → 쭉 걸으면 맞음
//   - 흩뿌리기     25% : 나를 기준으로 옆으로 3~8° 비껴서 쏨 → 내 주변을 덮음
//   - 직선         35% : 쏘는 순간의 내 가슴으로 곧장 → 멈춰 있으면 맞음
// → 멈춰도, 쭉 걸어도 맞을 수 있어서 "방향을 바꾸며" 피해야 함
public static class EnemyAim
{
    public const float PredictChance = 0.40f;   // 앞을 내다보기 확률
    public const float ScatterChance = 0.25f;   // 흩뿌리기 확률 (나머지는 직선)
    public const float ScatterMin = 3f;         // 흩뿌리기 각도 (최소~최대, 왼쪽 또는 오른쪽)
    public const float ScatterMax = 8f;
    public const float MaxLead = 1.2f;          // 앞을 내다보는 시간 최대 (너무 멀리 앞을 노리지 않게)

    static PlayerController playerMove;          // 플레이어 움직임 (빠르기를 읽음)

    // from에서 플레이어를 향해 speed로 날아갈 마법구의 방향
    public static Vector3 Direction(Vector3 from, Transform player, float speed)
    {
        Vector3 target = player.position + Vector3.up * 0.9f;   // 가슴
        float roll = Random.value;

        if (roll < PredictChance)
        {
            if (playerMove == null) playerMove = player.GetComponent<PlayerController>();
            if (playerMove != null)
            {
                // 마법구가 지금 자리까지 가는 시간만큼, 지금 빠르기로 움직인 곳을 노림
                float time = Mathf.Min(Vector3.Distance(from, target) / Mathf.Max(speed, 0.1f), MaxLead);
                target += playerMove.HorizontalVelocity * time;
            }
            return (target - from).normalized;
        }

        Vector3 dir = (target - from).normalized;
        if (roll < PredictChance + ScatterChance)
        {
            float angle = Random.Range(ScatterMin, ScatterMax) * (Random.value < 0.5f ? -1f : 1f);
            dir = Quaternion.AngleAxis(angle, Vector3.up) * dir;
        }
        return dir;
    }
}
