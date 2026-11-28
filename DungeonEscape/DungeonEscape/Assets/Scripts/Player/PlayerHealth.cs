using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

// 플레이어 체력
// - 맞으면 체력이 줄고, "맞았다" 소식(Damaged)을 알린다 → HUD가 화면을 빨갛게 함
// - 카메라 흔들림(Cinemachine Impulse)을 일으킨다
// - 죽음 처리(게임 오버 화면)는 12단계에서 추가
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("데이터")]
    public PlayerData data;

    [Header("연결")]
    public CinemachineImpulseSource impulseSource;   // 맞을 때 카메라 흔들기

    public int Current { get; private set; }         // 지금 체력
    public int Max => data.maxHealth;                 // 최대 체력
    public bool IsDead => Current <= 0;

    // "맞았다" 소식. HUD처럼 관심 있는 스크립트가 여기에 자기 함수를 등록해 둔다.
    public event System.Action Damaged;

    void Awake()
    {
        Current = data.maxHealth;
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead) return;                           // 이미 죽었으면 무시

        Current = Mathf.Max(0, Current - info.amount);

        Damaged?.Invoke();                            // 등록된 함수들 부르기 (없으면 건너뜀)
        if (impulseSource != null)
            impulseSource.GenerateImpulse();          // 카메라 흔들기

        if (IsDead)
            Debug.Log("플레이어 사망! (게임 오버 화면은 12단계에서 만든다)");
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 테스트용 키 (에디터·개발 빌드에서만): K = 10 피해, L = 체력 가득
    void Update()
    {
        if (Keyboard.current.kKey.wasPressedThisFrame)
            TakeDamage(new DamageInfo { amount = 10, point = transform.position });
        if (Keyboard.current.lKey.wasPressedThisFrame)
            Current = Max;
    }
#endif
}