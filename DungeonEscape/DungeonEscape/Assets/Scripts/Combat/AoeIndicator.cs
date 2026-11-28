using UnityEngine;

// 범위 폭발 미리보기 원
// - 테두리: 원 둘레에 점을 찍어 LineRenderer로 잇는다
// - 안쪽: 아주 납작한 원기둥 (반투명)
// - 쿨타임 중이면 회색
public class AoeIndicator : MonoBehaviour
{
    [Header("연결")]
    public LineRenderer ring;    // 테두리
    public Transform fill;       // 안쪽 (납작한 원기둥)

    [Header("모양")]
    public int segments = 64;    // 테두리를 몇 개의 점으로 그릴지 (많을수록 매끈)
    public Color readyColor = new Color(1f, 0.54f, 0.16f);     // 주황 (쓸 수 있음)
    public Color coolingColor = new Color(0.47f, 0.47f, 0.47f); // 회색 (쿨타임 중)
    public float fillAlpha = 0.18f;                             // 안쪽 투명도

    // 원을 보이게 하고 위치·크기·색을 맞춤 (조준하는 동안 매 프레임 불림)
    public void Show(Vector3 groundPoint, float radius, bool ready)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);

        // 바닥에 딱 붙으면 깜빡거려서 3cm 띄움
        transform.position = groundPoint + Vector3.up * 0.03f;

        // 안쪽: 원기둥 기본 지름이 1이라 지름(반지름×2)만큼 늘림
        fill.localScale = new Vector3(radius * 2f, 0.005f, radius * 2f);

        // 테두리: 원 둘레의 점 계산 (cos, sin)
        ring.loop = true;              // 마지막 점과 첫 점을 이음
        ring.useWorldSpace = false;    // 점 좌표를 이 오브젝트 기준으로
        ring.positionCount = segments;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius));
        }

        // 색: 쓸 수 있으면 주황, 쿨타임 중이면 회색
        Color c = ready ? readyColor : coolingColor;
        ring.startColor = c;
        ring.endColor = c;
        c.a = fillAlpha;
        fill.GetComponent<Renderer>().material.color = c;
    }

    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }
}