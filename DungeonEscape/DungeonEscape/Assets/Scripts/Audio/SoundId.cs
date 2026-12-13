// 게임에 나오는 모든 효과음의 이름표
// 소리 파일 이름도 이것과 같게 짓는다 (변형이 여러 개면 FireballHit_1, FireballHit_2 ...)
public enum SoundId
{
    None,

    // 플레이어
    FireballCast, FireballHit, AoeBlast, Teleport, Jump, Land, Footstep, PlayerHurt, PlayerDeath,

    // 몬스터
    EnemyCast, EnemyOrbHit, MeleeWindup, MeleeSwing, ShieldBlock, EnemyHurt, BoneDeath, WispDeath,

    // 보스
    BossWake, BossBlastWarn, BossBlastBoom, BossFan, BossSummon, ShieldUp, ShieldHit, ShieldBreak,
    WeakHit, BossRoar, BossDeath,

    // 환경·UI
    DoorOpen, DoorClose, KeyPickup, PotionPickup, SpikeWarn, SpikeUp, UIClick, GameOver, Escape, TorchLoop,

    // 새 몬스터·보스·강화 전용 (번호가 밀리지 않게 항상 맨 뒤에 추가)
    SniperAim, SniperShot, BomberFuse, BomberBoom, NecroHeal, ChainZap, BossChargeHit, BookPickup,
}

// 배경음악 종류
public enum MusicId { None, Dungeon, Boss }
