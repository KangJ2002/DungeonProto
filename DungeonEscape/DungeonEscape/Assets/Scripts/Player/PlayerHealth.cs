using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

// 플레이어 체력
// - 맞으면 체력이 줄고, "맞았다" 소식(Damaged)을 알린다 → HUD가 화면을 빨갛게 함
// - 카메라 흔들림(Cinemachine Impulse)을 일으킨다
// - 죽은 뒤 처리(쓰러짐·게임 오버)는 PlayerAnimator·GameManager가 IsDead를 보고 한다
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
    // "회복했다" 소식 → HUD가 화면 가장자리를 초록으로
    public event System.Action Healed;

    void Awake()
    {
        Current = data.maxHealth;
    }

    public void TakeDamage(DamageInfo info)
    {
        if (IsDead) return;                           // 이미 죽었으면 무시
        if (PresentationShots.Running) return;        // 발표 사진 찍는 중에는 안 맞음

        // 난이도 배율 (쉬움 0.6배 ~ 매우 어려움 1.7배), 최소 1
        int amount = Mathf.Max(1, Mathf.RoundToInt(info.amount * GameSettings.EnemyDamageMult));
        Current = Mathf.Max(0, Current - amount);

        Damaged?.Invoke();
        AudioManager.Play2D(IsDead ? SoundId.PlayerDeath : SoundId.PlayerHurt);                            // 등록된 함수들 부르기 (없으면 건너뜀)
        if (impulseSource != null)
            impulseSource.GenerateImpulse();          // 카메라 흔들기

        if (IsDead)
            Debug.Log("플레이어 사망!");
    }

    // 회복 (물약). 최대 체력을 넘지 않음
    public void Heal(int amount)
    {
        if (IsDead) return;
        Current = Mathf.Min(Max, Current + amount);
        Healed?.Invoke();
    }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 테스트용 키 (에디터·개발 빌드에서만): K = 10 피해, L = 체력 가득
    void Update()
    {
        if (Keyboard.current.kKey.wasPressedThisFrame)
            TakeDamage(new DamageInfo { amount = 10, point = transform.position });
        if (Keyboard.current.lKey.wasPressedThisFrame)
            Heal(Max);
    }
#endif
}