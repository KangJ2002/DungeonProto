using UnityEngine;

// 시작 화면 카메라: 동굴 입구 안쪽 낮은 곳에서 동굴 깊은 곳을 바라봄
// - 천천히 좌우로 고개를 돌리고(sway), 앞으로 조금 다가갔다가 돌아옴(drift) → 살아 있는 풍경
// - 천장 아래·벽 안쪽에 있도록 자리는 동굴 던전 만들기 메뉴가 정해 줌 (viewPoint, lookAt)
// - 메뉴는 화면 왼쪽에 있으니, yawOffset만큼 왼쪽으로 돌려서 바라보는 곳이 화면 오른쪽에 오게 함
// (Cinemachine 카메라 오브젝트에 붙임. 따라갈 대상 없이 이 스크립트가 위치·방향을 정함)
public class TitleCameraOrbit : MonoBehaviour
{
    public Vector3 viewPoint = new Vector3(1f, 2.4f, 13f);   // 카메라 자리 (동굴 맨 앞 안쪽)
    public Vector3 lookAt = new Vector3(-10f, 1.8f, -8f);    // 바라볼 곳 (첫 넓은 동굴 방)
    public float yawOffset = -12f;        // 왼쪽으로 돌리는 각도 (- = 왼쪽)
    public float swayDegrees = 6f;        // 좌우로 고개 돌리는 폭
    public float driftDistance = 1.5f;    // 앞으로 다가가는 거리 (m)
    public float period = 30f;            // 한 번 흔들리는 데 걸리는 시간 (초)

    void Update()
    {
        // 시작 화면에서는 게임이 멈춰 있을 수 있어 unscaledTime(실제 시간)을 씀
        float t = Time.unscaledTime * Mathf.PI * 2f / period;

        Vector3 ahead = lookAt - viewPoint;
        ahead.y = 0f;
        ahead.Normalize();

        // 앞으로 0 → driftDistance → 0 (흔들림의 절반 빠르기로 천천히)
        float forward = driftDistance * (0.5f - 0.5f * Mathf.Cos(t * 0.5f));
        transform.position = viewPoint + ahead * forward;

        Quaternion look = Quaternion.LookRotation(lookAt - transform.position);
        transform.rotation = look * Quaternion.Euler(0f, yawOffset + swayDegrees * Mathf.Sin(t), 0f);
    }
}
