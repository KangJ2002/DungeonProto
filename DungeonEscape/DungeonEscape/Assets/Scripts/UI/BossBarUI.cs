using UnityEngine;
using UnityEngine.UI;

// 화면 위 가운데 보스 이름 + 큰 체력바
// - 깨어나기 시작하면 나타나고, 죽으면 사라진다
// - 색: 평소 빨강 / 보호막 중 하늘색 / 2페이즈 초록
public class BossBarUI : MonoBehaviour
{
    public BossController boss;
    public GameObject root;
    public Text nameText;
    public Transform fill;

    [Header("색")]                                                     // ★ 16
    public Color normalColor = new Color(0.878f, 0.188f, 0.188f);      // 빨강 #E03030
    public Color phase2Color = new Color(0.30f, 0.85f, 0.35f);         // 초록
    public Color shieldColor = new Color(0.50f, 0.83f, 1f);            // 하늘색

    Image fillImage;

    void Start()
    {
        nameText.text = boss.data.bossName;
        fillImage = fill.GetComponent<Image>();
    }

    void Update()
    {
        bool show = boss.ShowBar;
        if (root.activeSelf != show) root.SetActive(show);
        if (!show) return;

        fill.localScale = new Vector3((float)boss.Health / boss.MaxHealth, 1f, 1f);

        // ★ 16: 상태에 따라 색 (보호막이 가장 먼저)
        if (boss.ShieldActive) fillImage.color = shieldColor;
        else if (boss.Phase == 2) fillImage.color = phase2Color;
        else fillImage.color = normalColor;
    }
}