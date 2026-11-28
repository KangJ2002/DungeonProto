using UnityEngine;

// 카메라·시점 관련 수치 데이터 파일의 "틀"
// (카메라 거리·어깨 위치·시야각은 Cinemachine 컴포넌트에 그대로 둔다)
[CreateAssetMenu(menuName = "Dungeon/Camera Data", fileName = "CameraData")]
public class CameraData : ScriptableObject
{
    [Header("마우스")]
    public float sensitivity = 0.14f;    // 마우스 1픽셀당 몇 도 돌지
    public float maxUpAngle = 70f;       // 위로 최대 70도
    public float maxDownAngle = 60f;     // 아래로 최대 60도

    [Header("반투명")]
    public float fadeDistance = 1.3f;    // 카메라가 머리에 이보다 가까우면 반투명
}