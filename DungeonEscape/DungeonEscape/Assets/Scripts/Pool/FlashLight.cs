using UnityEngine;

// 효과가 켜질 때 잠깐 번쩍이는 조명 (스킬 36: 동적 조명)
// 효과 프리팹의 자식 Point Light에 붙인다.
// 풀에서 다시 꺼낼 때마다(OnEnable) 가장 밝게 → duration 동안 점점 어두워져 꺼짐
[RequireComponent(typeof(Light))]
public class FlashLight : MonoBehaviour
{
    public float peakIntensity = 3f;   // 처음 밝기
    public float duration = 0.25f;     // 꺼질 때까지 걸리는 시간

    Light lt;
    float timer;

    void Awake()
    {
        lt = GetComponent<Light>();
    }

    void OnEnable()
    {
        timer = 0f;
        lt.enabled = true;
        lt.intensity = peakIntensity;
    }

    void Update()
    {
        timer += Time.deltaTime;
        float k = Mathf.Clamp01(timer / duration);       // 0 → 1
        lt.intensity = peakIntensity * (1f - k) * (1f - k);   // 처음엔 빨리, 끝엔 천천히 어두워짐
        if (k >= 1f) lt.enabled = false;                 // 다 꺼지면 조명 계산에서 빠짐
    }

    // 효과 색을 코드로 바꿀 때 빛 색도 같이 (PooledEffect.SetColor가 부름)
    public void SetColor(Color c)
    {
        if (lt == null) lt = GetComponent<Light>();
        lt.color = c;
    }
}