using UnityEngine;

// 파이어볼 수치 데이터 파일의 틀
[CreateAssetMenu(menuName = "Dungeon/Fireball Data", fileName = "FireballData")]
public class FireballData : ScriptableObject
{
    [Header("날아가기")]
    public float speed = 20f;          // 1초에 20m
    public int damage = 25;
    public float range = 50f;          // 50m 날아가면 사라짐

    [Header("휘두르기")]
    public float cooldown = 0.4f;      // 휘두르는 동작 길이 = 쿨타임 (휘두르기 시작부터 셈)
    public float fireDelay = 0.12f;    // 휘두르기 시작 후 발사까지 (17단계에서 Animation Event로 바뀜)
    public float reserveWindow = 0.15f;// 끝나기 0.15초 전부터의 클릭은 예약
}