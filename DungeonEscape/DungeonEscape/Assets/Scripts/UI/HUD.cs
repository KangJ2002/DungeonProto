using UnityEngine;
using UnityEngine.UI;

// 화면 위 정보(HUD)
// - 체력바·체력 숫자
// - 쿨타임 칸 3개
// - 맞으면 화면 가장자리 빨갛게, 회복하면 초록으로 (0.35초 동안 점점 사라짐)
public class HUD : MonoBehaviour
{
    [Header("플레이어")]
    public PlayerHealth health;
    public PlayerController controller;
    public PlayerAttack attack;

    [Header("체력")]
    public RectTransform healthFill;   // 빨간 막대 (Pivot X = 0 이라 왼쪽 기준으로 줄어듦)
    public Text healthText;

    [Header("쿨타임")]
    public SkillSlotUI fireballSlot;
    public SkillSlotUI aoeSlot;
    public SkillSlotUI teleportSlot;

    [Header("피격 표시")]
    public Image vignette;             // 화면 전체를 덮는 이미지 (가장자리만 빨감)
    public float vignetteTime = 0.35f;
    public Color damageColor = new Color(1f, 0f, 0f, 0.85f);   // 맞았을 때
    public Color healColor = new Color(0.2f, 1f, 0.35f, 0.7f); // 회복했을 때

    float vignetteTimer;
    Color vignetteColor;

    void Awake()
    {
        // 가장자리만 빨간 그림을 코드로 직접 만들어 넣음 (그림 파일이 필요 없음)
        vignette.sprite = MakeVignetteSprite();
        SetVignetteAlpha(0f);
    }

    // PlayerHealth의 "맞았다" 소식에 등록 / 해제
    void OnEnable()  { health.Damaged += OnDamaged; health.Healed += OnHealed; }
    void OnDisable() { health.Damaged -= OnDamaged; health.Healed -= OnHealed; }

    void OnDamaged() { Flash(damageColor); }
    void OnHealed()  { Flash(healColor); }

    void Flash(Color c)
    {
        vignetteColor = c;
        vignetteTimer = vignetteTime;
    }

    void Update()
    {
        // 1) 체력바
        float hpRatio = (float)health.Current / health.Max;
        healthFill.localScale = new Vector3(hpRatio, 1f, 1f);
        healthText.text = $"{health.Current} / {health.Max}";

        // 2) 쿨타임 3개 (각 스크립트가 알려 주는 남은 시간 / 전체 쿨타임)
        fireballSlot.Set(attack.FireCooldownLeft, attack.fireData.cooldown);
        aoeSlot.Set(attack.AoeCooldownLeft, attack.aoeData.cooldown);
        teleportSlot.Set(controller.TeleportCooldownLeft, controller.data.teleportCooldown);

        // 3) 피격 표시: 남은 시간 비율만큼 진하게
        if (vignetteTimer > 0f)
        {
            vignetteTimer = Mathf.Max(0f, vignetteTimer - Time.deltaTime);
            SetVignetteAlpha(vignetteTimer / vignetteTime);
        }
    }

    void SetVignetteAlpha(float a)
    {
        Color c = vignetteColor;
        c.a = vignetteColor.a * a;
        vignette.color = c;
    }

    // 가운데는 투명, 가장자리로 갈수록 진한 흰색 그림 (색은 Image 색으로 입힘: 빨강/초록)
    Sprite MakeVignetteSprite()
    {
        int size = 128;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // 가운데가 (0,0), 가장자리가 ±1 이 되게 바꿈
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);   // 가운데에서 거리

                // 거리 0.5까지는 투명, 1.2로 갈수록 진하게
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1.2f, dist));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }
}