using UnityEngine;
using UnityEngine.UI;

// 스킬 쿨타임 칸 하나
// - 덮개: 남은 시간 비율만큼 아래에서부터 덮음 (점점 줄어듦)
// - 숫자: 남은 초 (준비되면 빈칸)
// - 테두리: 준비됨 = 주황, 쿨타임 중 = 회색
public class SkillSlotUI : MonoBehaviour
{
    [Header("연결")]
    public RectTransform cover;   // 어두운 덮개 (Pivot Y = 0 이라 아래 기준으로 줄어듦)
    public Text timeText;         // 남은 초
    public Outline outline;       // 테두리

    [Header("색")]
    public Color readyColor = new Color(1f, 0.63f, 0.24f);     // 주황
    public Color coolingColor = new Color(0.47f, 0.47f, 0.47f); // 회색

    // HUD가 매 프레임 불러 줌
    public void Set(float remaining, float cooldown)
    {
        bool ready = remaining <= 0f;
        float ratio = (ready || cooldown <= 0f) ? 0f : Mathf.Clamp01(remaining / cooldown);

        cover.localScale = new Vector3(1f, ratio, 1f);           // 세로 크기만 바꿈
        timeText.text = ready ? "" : remaining.ToString("0.0"); // 예: 2.4
        outline.effectColor = ready ? readyColor : coolingColor;
    }
}