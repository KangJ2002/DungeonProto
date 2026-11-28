using UnityEngine;

// 적 마법구 수치 데이터 파일의 틀 (지상 몬스터·도깨비불이 같이 씀)
[CreateAssetMenu(menuName = "Dungeon/Enemy Orb Data", fileName = "EnemyOrbData")]
public class EnemyOrbData : ScriptableObject
{
    public float speed = 10f;     // 1초에 10m
    public int damage = 10;
    public float range = 40f;     // 40m 날아가면 사라짐
    // 지름(0.5)은 프리팹 크기와 Projectile의 Hit Radius(0.25)로 정한다
}