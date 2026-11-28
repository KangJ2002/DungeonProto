using UnityEngine;

// 범위 폭발 수치 데이터 파일의 틀
[CreateAssetMenu(menuName = "Dungeon/Aoe Data", fileName = "AoeData")]
public class AoeData : ScriptableObject
{
    public float radius = 3f;        // 폭발 반지름
    public int damage = 40;
    public float cooldown = 5f;      // 쿨타임 (초)
    public float maxDistance = 25f;  // 플레이어에서 최대 이만큼 떨어진 곳까지
    public float maxHeight = 4f;     // 바닥에서 이 높이까지 떠 있는 적도 맞음
}