using UnityEngine;
using UnityEngine.UI;
using Unity.Cinemachine;

// 보스 등장 연출: 보스가 깨어나는 순간
// - 화면 가운데 위쪽에 보스 이름이 크게 떴다가(0.6초) 잠시 머물고(2초) 사라짐(1초)
// - 카메라가 살짝 흔들림 (보스의 포효 흔들림을 약하게 재사용)
public class BossIntroUI : MonoBehaviour
{
    public BossController boss;
    public CanvasGroup group;          // 이름 + 부제목 묶음 (투명도로 나타났다 사라짐)
    public Text nameText;
    public float fadeIn = 0.6f, hold = 2f, fadeOut = 1f;
    public float shakeForce = 0.5f;    // 포효(1)보다 약하게

    float timer = -1f;                 // -1 = 연출 안 함
    bool played;

    void Start()
    {
        LocalizedText.Attach(nameText, boss.data.bossName);   // 언어에 따라 이름이 바뀜
        group.alpha = 0f;
    }

    void Update()
    {
        // 잠에서 깨는 순간 한 번만
        if (!played && boss.State == BossState.Wake)
        {
            played = true;
            timer = 0f;
            if (boss.roarImpulse != null) boss.roarImpulse.GenerateImpulseWithForce(shakeForce);
        }
        if (timer < 0f) return;

        timer += Time.deltaTime;
        float a;
        if (timer < fadeIn) a = timer / fadeIn;                                  // 나타남
        else if (timer < fadeIn + hold) a = 1f;                                  // 머묾
        else a = 1f - (timer - fadeIn - hold) / fadeOut;                         // 사라짐
        group.alpha = Mathf.Clamp01(a);

        // 나타날 때 조금 크게 시작해서 제자리로 (쿵 하고 박히는 느낌)
        float s = timer < fadeIn ? Mathf.Lerp(1.3f, 1f, timer / fadeIn) : 1f;
        group.transform.localScale = Vector3.one * s;

        if (a <= 0f && timer > fadeIn) timer = -1f;
    }
}
