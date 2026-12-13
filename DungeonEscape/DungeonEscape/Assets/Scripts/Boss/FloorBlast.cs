using UnityEngine;

// 보스의 빨간 장판 하나
// 1) 경고: 빨간 테두리 + 안쪽이 점점 차오름 (warnTime 동안)
// 2) 다 차면 폭발: 플레이어가 원 안(수평 거리)이면 피해 → 점프로는 못 피함
// 3) 0.3초 동안 흐려지며 사라지고 풀로 돌아감
// 같은 번에 깔린 원들은 BlastGroup 하나를 같이 써서, 여러 원이 겹쳐도 한 번만 맞는다.
public class FloorBlast : MonoBehaviour
{
    [Header("연결")]
    public LineRenderer ring;    // 테두리
    public Transform fill;       // 안쪽 (납작한 원기둥)

    [Header("모양")]
    public int segments = 64;
    public Color color = new Color(1f, 0.165f, 0.102f);   // 빨강 #FF2A1A (장판 경고 색)
    public float fillAlpha = 0.4f;                        // 안쪽 투명도
    public float fadeTime = 0.45f;                        // 폭발 후 사라지는 시간
    public float pillarHeight = 4f;                       // 터질 때 솟는 불기둥 높이 (점프로 못 피한다는 표시)

    // 같은 번에 깔린 원들이 함께 보는 "이미 맞았나?" 메모
    public class BlastGroup { public bool hit; }

    float radius, warnTime, timer;
    int damage;
    bool exploded;
    BlastGroup group;
    PlayerHealth target;
    Material fillMat;
    Transform pillar;            // 불기둥 (안쪽 원기둥을 복사해서 세움)
    Material pillarMat;

    void Awake()
    {
        fillMat = fill.GetComponent<Renderer>().material;   // 이 원만의 머티리얼 복사본

        pillar = Instantiate(fill.gameObject, transform).transform;
        pillar.name = "Pillar";
        pillarMat = pillar.GetComponent<Renderer>().material;
        pillar.gameObject.SetActive(false);
    }

    // 보스가 풀에서 꺼내자마자 불러 줌
    public void Init(float radius, float warnTime, int damage, BlastGroup group, PlayerHealth target)
    {
        this.radius = radius;
        this.warnTime = warnTime;
        this.damage = damage;
        this.group = group;
        this.target = target;
        timer = 0f;
        exploded = false;

        // 테두리: 원 둘레에 점을 찍어 잇기 (범위 폭발 원과 같은 방법)
        ring.loop = true;
        ring.useWorldSpace = false;
        ring.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            ring.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
        }

        fill.localScale = new Vector3(0.01f, 0.005f, 0.01f);   // 안쪽은 0에서 시작
        pillar.gameObject.SetActive(false);
        SetAlpha(1f);
    }

    void Update()
    {
        timer += Time.deltaTime;

        // 경고: 안쪽이 0 → 원 크기까지 차오름
        if (!exploded)
        {
            float k = Mathf.Clamp01(timer / warnTime);
            float d = radius * 2f * k;                     // 원기둥 기본 지름이 1이라 지름만큼 늘림
            fill.localScale = new Vector3(d, 0.005f, d);
            if (k >= 1f) Explode();
            return;
        }

        // 폭발 뒤: 불기둥이 0.1초 만에 솟고, 다 같이 흐려지다가 풀로 돌아감
        float after = timer - warnTime;
        float alpha = 1f - after / fadeTime;
        float h = pillarHeight * Mathf.Clamp01(after / 0.1f);
        pillar.localScale = new Vector3(radius * 2f, h / 2f, radius * 2f);   // 원기둥 기본 높이 2
        pillar.localPosition = new Vector3(0f, h / 2f, 0f);
        SetAlpha(Mathf.Max(0f, alpha));
        if (alpha <= 0f) GetComponent<PooledObject>().Release();
    }

    void Explode()
    {
        exploded = true;
        pillar.gameObject.SetActive(true);

        // 맞음 판정: 높이는 무시하고 바닥 위 거리만 잼 (점프로 못 피함)
        Vector3 p = target.transform.position;
        Vector3 c = transform.position;
        float dist = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(c.x, c.z));

        if (!group.hit && dist <= radius && !target.IsDead)
        {
            group.hit = true;   // 겹친 다른 원은 이제 안 때림
            target.TakeDamage(new DamageInfo { amount = damage, point = p, direction = Vector3.up });
        }

        PoolManager.Instance.floorBlastBoom.Get(c, Quaternion.identity);
        AudioManager.Play(SoundId.BossBlastBoom, c);   // 빨강 + 보라 불꽃
    }

    void SetAlpha(float a)
    {
        Color c = color;
        c.a = a;
        ring.startColor = c;
        ring.endColor = c;
        c.a = fillAlpha * a;
        fillMat.color = c;
        Color p = new Color(1f, 0.35f, 0.1f, 0.55f * a);     // 불기둥: 주황빛 빨강
        pillarMat.color = p;
    }
}