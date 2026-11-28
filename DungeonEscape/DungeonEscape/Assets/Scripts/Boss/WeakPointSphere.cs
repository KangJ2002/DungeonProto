using UnityEngine;

// 약점 구(눈·가슴 핵)의 크기를 "실제 세상 크기"로 맞춤
// - 보스 모델을 키워도 보이는 크기와 약점 판정 크기가 그대로 유지된다
// - ExecuteAlways: 편집 화면에서도 바로 적용돼서 크기를 눈으로 확인할 수 있음
[ExecuteAlways]
[RequireComponent(typeof(SphereCollider))]
public class WeakPointSphere : MonoBehaviour
{
    public float visualDiameter = 0.14f;   // 보이는 구의 지름 (m)
    public float hitRadius = 0.35f;        // 약점 판정 반지름 (m)

    void Awake()  { Apply(); }
    void OnValidate() { Apply(); }         // 인스펙터에서 숫자를 바꾸면 바로

    void Apply()
    {
        // 부모(뼈)의 실제 크기 배율로 나눠서, 결과적으로 원하는 실제 크기가 되게
        float parentScale = transform.parent != null ? transform.parent.lossyScale.x : 1f;
        if (parentScale <= 0f) return;
        transform.localScale = Vector3.one * (visualDiameter / parentScale);

        // 구 콜라이더 반지름은 "구 크기 기준"이라서: 실제 반지름 ÷ 구 지름
        GetComponent<SphereCollider>().radius = hitRadius / visualDiameter;
    }
}