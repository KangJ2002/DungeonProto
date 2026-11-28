using UnityEngine;

// 횃불 일렁임 (동적 조명)
// 빠르기가 다른 사인파 3개를 섞어서 불규칙하게 밝기를 흔든다.
// 횃불마다 시작점(p0~p2)을 무작위로 줘서 다 같이 깜빡이지 않게 한다.
public class TorchFlicker : MonoBehaviour
{
    public float amount = 0.25f;   // 밝기 흔들림 정도 (0.25 = ±25%, 0이면 안 깜빡임)

    Light torchLight;
    float baseIntensity;           // 원래 밝기 (인스펙터에 넣은 값)
    float p0, p1, p2;              // 사인파 3개의 시작점

    void Awake()
    {
        torchLight = GetComponentInChildren<Light>();
        baseIntensity = torchLight.intensity;
        p0 = Random.Range(0f, 10f);
        p1 = Random.Range(0f, 10f);
        p2 = Random.Range(0f, 10f);
    }

    void Update()
    {
        float t = Time.time;
        // 큰 흔들림(13) + 중간(7.3) + 잔떨림(23). 합은 -1 ~ 1 사이
        float n = 0.5f * Mathf.Sin(t * 13f + p0)
                + 0.3f * Mathf.Sin(t * 7.3f + p1)
                + 0.2f * Mathf.Sin(t * 23f + p2);
        torchLight.intensity = baseIntensity * (1f + amount * n);
    }
}