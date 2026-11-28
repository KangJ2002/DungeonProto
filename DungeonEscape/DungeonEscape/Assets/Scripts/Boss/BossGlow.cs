using UnityEngine;

// 보스의 눈 2개와 가슴 핵의 빛
// - 머티리얼의 Emission(스스로 빛나는 색)을 코드로 바꾸고, 보스 조명도 같은 색으로 맞춘다
// - strength: 0 = 꺼짐, 1 = 평소 밝기
// (15단계: 약점 노출 때 노랑 깜빡임, 16단계: 2페이즈 초록)
public class BossGlow : MonoBehaviour
{
    public Renderer[] glowRenderers;      // 눈 2개 + 가슴 핵
    public Light glowLight;               // 보스 조명
    public float emissionIntensity = 3f;  // 가장 밝을 때 Emission 세기
    public float lightIntensity = 4f;     // 가장 밝을 때 조명 세기

    public void Set(Color color, float strength)
    {
        foreach (Renderer r in glowRenderers)
            r.material.SetColor("_EmissionColor", color * (emissionIntensity * strength));

        glowLight.color = color;
        glowLight.intensity = lightIntensity * strength;
    }
}