using UnityEngine;

// 시작 화면 카메라: 한 점을 가운데 두고 천천히 빙 돌며 바라봄
// (Cinemachine 카메라 오브젝트에 붙임. 따라갈 대상 없이 이 스크립트가 위치·방향을 정함)
public class TitleCameraOrbit : MonoBehaviour
{
    public Vector3 center = new Vector3(0f, 1.5f, -2f);   // 바라볼 곳 (방 1 앞쪽)
    public float radius = 8.5f;
    public float height = 4.5f;
    public float degreesPerSecond = 6f;                   // 1분에 한 바퀴쯤

    float angle;

    void Update()
    {
        angle += degreesPerSecond * Time.unscaledDeltaTime;
        float a = angle * Mathf.Deg2Rad;
        transform.position = center + new Vector3(Mathf.Sin(a) * radius, height, Mathf.Cos(a) * radius);
        transform.LookAt(center);
    }
}
