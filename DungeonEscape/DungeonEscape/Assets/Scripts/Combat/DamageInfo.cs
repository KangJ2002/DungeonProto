using UnityEngine;

// 모든 공격이 같이 쓰는 "맞은 정보" 묶음
public struct DamageInfo
{
    public int amount;          // 데미지
    public Vector3 point;       // 맞은 곳
    public Vector3 direction;   // 날아온 방향 (나중에 래그돌 힘, 보스 약점 판정에 씀)
    public bool isFireball;     // 파이어볼인지 (보스 약점 2배는 파이어볼만)
    public bool quiet;          // 화상·불바다처럼 자주 들어오는 작은 피해 (밀림·아픈 소리·멈칫 없음)
}

// "맞을 수 있는 것"이라는 약속 (인터페이스)
// 몬스터·보스·과녁·플레이어가 이걸 붙이면, 공격 쪽은 상대가 누구든 TakeDamage만 부르면 된다.
public interface IDamageable
{
    void TakeDamage(DamageInfo info);
}