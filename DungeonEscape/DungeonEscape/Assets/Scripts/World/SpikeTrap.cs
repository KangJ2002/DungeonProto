using UnityEngine;

// 바닥 가시 함정 (바닥 5m 칸 하나)
// 한 바퀴: 내려감(downTime) → 경고(warnTime, 바닥이 빨갛게 깜빡) → 솟음(upTime) → 반복
// - 솟아 있는 동안 플레이어가 칸 안에 있으면 피해 (한 번 솟을 때 한 번만)
// - 높이는 보지 않음: 점프로는 못 피함 (보스 장판과 같은 규칙)
// - 몬스터는 영향 없음
// - phase: 칸마다 시작 시점을 한 바퀴의 몇 %로 엇갈림 (0과 0.5 → 정확히 번갈아 솟음, 시간을 바꿔도 유지)
public class SpikeTrap : MonoBehaviour
{
    public SpikeTrapData data;
    [Range(0f, 1f)] public float phase;   // 이 칸의 시작 시점 (한 바퀴 중 비율)

    [Header("연결")]
    public Transform spikes;          // 가시 묶음 (위아래로 움직임)
    public Renderer warnRenderer;     // 경고 바닥 (반투명 빨강)

    const float LoweredY = -1.1f;     // 숨었을 때 (가시 끝까지 바닥 아래)
    const float RaisedY = 0f;         // 솟았을 때
    const float MoveTime = 0.08f;     // 솟는·숨는 데 걸리는 시간 (확 솟음)

    static readonly Color WarnColor = new Color(1f, 0.16f, 0.1f);   // 빨강 (장판 경고와 같은 색)

    Transform player;
    PlayerHealth playerHealth;
    Material warnMat;
    float timer;
    bool hitThisRise;
    bool wasWarning, wasUp;           // 지난 프레임 상태 (소리를 한 번만 내려고)                 // 이번에 솟았을 때 이미 때렸는지

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        player = p.transform;
        playerHealth = p.GetComponent<PlayerHealth>();
        warnMat = warnRenderer.material;
        timer = phase * data.Period;
    }

    void Update()
    {
        timer = (timer + Time.deltaTime) % data.Period;
        float t = timer;
        float warnStart = data.downTime;
        float upStart = data.downTime + data.warnTime;

        // 1) 가시 높이: 솟는 구간이면 위로, 아니면 아래로 (빠르게)
        bool up = t >= upStart;

        // 소리: 경고가 시작될 때, 솟는 순간
        bool warning = t >= warnStart && !up;
        if (warning && !wasWarning) AudioManager.Play(SoundId.SpikeWarn, transform.position);
        if (up && !wasUp) AudioManager.Play(SoundId.SpikeUp, transform.position);
        wasWarning = warning;
        wasUp = up;
        float targetY = up ? RaisedY : LoweredY;
        Vector3 lp = spikes.localPosition;
        lp.y = Mathf.MoveTowards(lp.y, targetY, (RaisedY - LoweredY) / MoveTime * Time.deltaTime);
        spikes.localPosition = lp;

        // 2) 경고: 빨간 바닥이 천천히 숨 쉬듯 깜빡이며 점점 진해짐 (눈이 피로하지 않게 1초에 1~2번)
        float alpha = 0f;
        if (t >= warnStart && !up)
        {
            float k = (t - warnStart) / data.warnTime;                  // 0 → 1
            float pulse = 0.5f + 0.5f * Mathf.Sin((t - warnStart) * Mathf.PI * 2f * data.warnBlinkPerSecond);
            alpha = (0.2f + 0.4f * k) * (0.6f + 0.4f * pulse);
        }
        else if (up)
        {
            alpha = 0.15f;                                              // 솟아 있는 동안 은은하게
        }
        Color c = WarnColor;
        c.a = alpha;
        warnMat.color = c;

        // 3) 피해: 솟아 있는 동안 칸 안에 있으면 (이번 솟음에 한 번만)
        if (!up) { hitThisRise = false; return; }
        if (hitThisRise || playerHealth.IsDead) return;

        Vector3 d = player.position - transform.position;
        float half = data.size / 2f;
        if (Mathf.Abs(d.x) <= half && Mathf.Abs(d.z) <= half && d.y < 3f)
        {
            hitThisRise = true;
            playerHealth.TakeDamage(new DamageInfo
            {
                amount = data.damage,
                point = player.position,
                direction = Vector3.up
            });
        }
    }
}
