using UnityEngine;

// 바닥 가시 함정 수치
[CreateAssetMenu(menuName = "Dungeon/Spike Trap Data", fileName = "SpikeTrapData")]
public class SpikeTrapData : ScriptableObject
{
    public float downTime = 3.5f;    // 내려가 있는 시간
    public float warnTime = 2.5f;    // 솟기 전 경고 (바닥이 빨갛게 깜빡). 맵 패턴이라 넉넉히
    public float warnBlinkPerSecond = 1.5f;   // 경고 깜빡임 빠르기 (1초에 몇 번)
    public float upTime = 2f;        // 솟아 있는 시간
    public int damage = 15;          // 솟아 있을 때 위에 있으면 (한 번 솟을 때 한 번만)
    public float size = 5f;          // 함정 칸 크기 (바닥 타일 한 칸)

    public float Period => downTime + warnTime + upTime;   // 한 바퀴 시간
}
