using UnityEngine;

// 카메라가 머리에 너무 가까워지면 플레이어를 반투명하게 만든다. (5단계 버전)
public class PlayerFader : MonoBehaviour
{
    [Header("데이터")]                                     // ★
    public CameraData cameraData;      // ★ 반투명 거리를 여기서 읽음

    [Header("연결")]
    public Transform cameraTarget;     // 머리 위치
    public Material fadedMaterial;     // 반투명 머티리얼 (M_Player_Faded)

    Renderer[] renderers;
    Material[] originalMaterials;
    Transform cam;
    bool isFaded;

    void Awake()
    {
        cam = Camera.main.transform;
        renderers = GetComponentsInChildren<Renderer>();
        originalMaterials = new Material[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
            originalMaterials[i] = renderers[i].sharedMaterial;
    }

    void LateUpdate()
    {
        float distance = Vector3.Distance(cam.position, cameraTarget.position);
        bool shouldFade = distance < cameraData.fadeDistance;             // ★

        if (shouldFade == isFaded) return;
        isFaded = shouldFade;

        for (int i = 0; i < renderers.Length; i++)
            renderers[i].sharedMaterial = isFaded ? fadedMaterial : originalMaterials[i];
    }
}