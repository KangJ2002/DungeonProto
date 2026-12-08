using UnityEngine;

// 보스 보호막 (반투명 구)
// - 켜져 있는 동안 콜라이더도 켜짐 → 파이어볼이 표면에서 터지고, 플레이어는 보호막 크기만큼 밀려남
// - 맞으면 피해 없이 잠깐 밝아짐
// - 도깨비불을 다 잡으면 Break() → 보스 빛 색(1페이즈 하얀 푸른빛, 2페이즈 초록) 조각이 튐
public class BossShield : MonoBehaviour, IDamageable
{
    [Header("연결")]
    public Renderer rend;
    public Collider col;
    public Light bossLight;    // 보스 조명 (깨짐 효과 색을 여기서 가져옴)

    [Header("모양")]
    public float size = 5.2f;

    public bool IsActive { get; private set; }

    Material mat;
    Color baseColor;
    float hitGlow;
    float t;

    void Awake()
    {
        mat = rend.material;
        baseColor = mat.color;
        Hide();
    }

    public void Show()
    {
        AudioManager.Play(SoundId.ShieldUp, transform.position);
        IsActive = true;
        rend.enabled = true;
        col.enabled = true;
        hitGlow = 0.4f;
        t = 0f;
    }

    public void Break()
    {
        AudioManager.Play(SoundId.ShieldBreak, transform.position);
        Hide();
        GameObject fx = PoolManager.Instance.shieldBreak.Get(transform.position, Quaternion.identity);
        fx.GetComponent<PooledEffect>().SetColor(bossLight.color);   // 지금 보스 빛 색으로
    }

    public void Hide()
    {
        IsActive = false;
        rend.enabled = false;
        col.enabled = false;
    }

    public void TakeDamage(DamageInfo info)
    {
        if (info.quiet) return;                     // 화상·불바다는 조용히 막힘
        AudioManager.Play(SoundId.ShieldHit, info.point);
        HitFeedback.Report(info.point, 0, HitKind.Blocked, false);   // "막힘"
        hitGlow = 0.3f;
    }

    void Update()
    {
        if (!IsActive) return;
        t += Time.deltaTime;
        hitGlow = Mathf.Max(0f, hitGlow - Time.deltaTime * 2f);

        float w = 1f + 0.02f * Mathf.Sin(t * 3f);
        transform.localScale = new Vector3(size * w, size * (2f - w), size * w);

        Color c = baseColor;
        c.a = baseColor.a + 0.06f * Mathf.Sin(t * 5f) + hitGlow;
        mat.color = c;
    }
}