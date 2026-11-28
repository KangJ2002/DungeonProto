using UnityEngine;

// 풀에 들어가는 파티클 효과에 붙인다.
// 켜질 때마다 처음부터 재생하고, 재생이 끝나면 스스로 풀로 돌아간다.
// (Particle System의 Stop Action을 Callback으로 해야 OnParticleSystemStopped가 불린다)
[RequireComponent(typeof(ParticleSystem))]
public class PooledEffect : MonoBehaviour
{
    ParticleSystem ps;
    PooledObject pooled;

    void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        pooled = GetComponent<PooledObject>();
    }

    void OnEnable()
    {
        ps.Clear();
        ps.Play();
    }

    // ★ 21: 같은 효과를 코드로 색만 바꿔서 쓰기 (스킬 38)
    // 꺼낸 직후 같은 프레임에 부르면, 이번에 튀는 알갱이부터 이 색이 된다.
    public void SetColor(Color c)
    {
        if (ps == null) ps = GetComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;   // 파티클 기본 설정 묶음
        main.startColor = c;                         // 알갱이 시작 색

        FlashLight flash = GetComponentInChildren<FlashLight>();
        if (flash != null) flash.SetColor(c);        // 순간 조명도 같은 색
    }

    void OnParticleSystemStopped()
    {
        if (pooled == null) pooled = GetComponent<PooledObject>();
        if (pooled != null) pooled.Release();
        else Destroy(gameObject);
    }
}