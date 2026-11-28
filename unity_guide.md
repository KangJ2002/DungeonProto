# 3D 던전 탈출! — Unity 이전 안내서 (3단계 기준)

HTML 프로토타입(`index.html`)을 보면서 Unity로 다시 만들 때 쓰는 설계도다.
"프로토타입에서 이렇게 했던 것 → Unity에서는 이렇게"를 한곳에 모았다.

- **Unity 버전**: 6000.6.0f1, **Universal 3D** 템플릿
- **정한 도구**
  - 입력: 새 Input System
  - 카메라: Cinemachine
  - 플레이어 이동: CharacterController
  - 수치 보관: 종류별 ScriptableObject
  - HUD: UGUI (Canvas)
- **이번 범위**: 방 1, 복도, 방 4(보스방). 씬은 하나. 방 2·3은 아직 만들지 않는다.
- **(제안)** 표시 = 질문에서 정하지 않아서 Claude가 채운 세부. 확인 후 고친다.

### 이번 판에서 바뀐 것 (2026-11-26)
| 항목 | 예전 안내서 | 지금 |
|---|---|---|
| 보스 | 돌 골렘, 부채꼴 + 충격파 | **해골 보스**: 장판 / 탄막 / 소환 + 보호막 / 약점 노출 / 2페이즈 |
| 파이어볼 | 누르고 있으면 연사 | **클릭 → 휘두르기 → Animation Event에서 발사**, 연사 없음, 끝나기 0.15초 전 클릭은 예약 |
| 죽었을 때 | R = 지금 방 처음부터 | **게임 오버 → 방 1부터**. R·4는 에디터·개발 빌드에서만 |
| 보스방 입장 | 체력 가득 | **체력 그대로** (4번 키만 가득) |
| 새 장 | — | 모델·애니메이션(5장), 래그돌(6장), 풀링(7장), 에셋 계획(10장), 스킬 증빙표(12장) |
| 카메라 | Cinemachine | Cinemachine 그대로 + **직접 구현 방법을 비교용으로** (9-2절). 스킬 21·23은 사용 안 함 |

### 에셋을 받아 확인한 뒤 정한 것 (2026-11-26, 사용자 확정)
받은 에셋: **KayKit Dungeon Pack 1.0**, Adventurers 2.0 FREE, Skeletons 1.1 FREE, **Character Animations 1.1**. 네 팩 모두 **CC0** (표기 의무 없음).

| 항목 | 결정 |
|---|---|
| 던전 에셋 시점 | **1단계부터** KayKit Dungeon으로 꾸민다. 충돌은 보이지 않는 큐브가 맡는다 |
| 크기 | 던전 FBX **Scale Factor 1.25** (타일 5m, 벽 높이 5m → 방 20×30 = 4×6칸), 캐릭터 FBX **Scale Factor 0.8** (키 약 1.8m) |
| 보스방 | **원형 → 네모 30×30** (6×6칸). 둥근 벽 내용(9-10절)은 네모 방으로 바뀜 |
| Rig | **Generic** (캐릭터·애니가 모두 같은 Rig_Medium 뼈. Mixamo는 꼭 필요할 때만) |

1.25배 기준 실제 크기 (glb 파일에서 잰 값)
| 조각 | 크기 |
|---|---|
| 바닥 타일 `tileBrickB_medium` | 5 × 5 (두께 1.25, 윗면이 y = 1.25 → y = -1.25에 놓으면 윗면 0) |
| 벽 `wall` | 폭 5, 높이 5, 두께 1.875 (가운데 기준) |
| 문 벽 `wall_door` | 폭 7.5, 구멍 **폭 2.5 × 높이 3.2** (프로토타입 3 × 3) |
| 기둥 `pillar` | 2.0 × 2.0, 높이 5 (프로토타입 1.5) |
| 벽 횃불 `torchWall` | 불꽃이 원점에서 위 1.0, 앞 0.76 |
| 캐릭터 (0.8배) | 몸 약 1.76, 모자 포함 약 2.1 |

---

## 목차
1. [전체 대응표](#1-전체-대응표)
2. [프로젝트 준비](#2-프로젝트-준비)
3. [수치 데이터 (ScriptableObject)](#3-수치-데이터-scriptableobject)
4. [확정된 게임 규칙 모음](#4-확정된-게임-규칙-모음)
5. [모델·애니메이션 (스킬 31·32·33)](#5-모델애니메이션-스킬-313233)
6. [래그돌 (스킬 34)](#6-래그돌-스킬-34)
7. [오브젝트 풀링 (스킬 04)](#7-오브젝트-풀링-스킬-04)
8. [보스 (스킬 28·37)](#8-보스-스킬-2837)
9. [스크립트별 옮기는 법 (보스 외)](#9-스크립트별-옮기는-법-보스-외)
10. [에셋 교체 계획](#10-에셋-교체-계획)
11. [작업 순서 (단계별 완료 기준)](#11-작업-순서-단계별-완료-기준)
12. [스킬 증빙 준비표](#12-스킬-증빙-준비표)
13. [자주 겪는 문제](#13-자주-겪는-문제)

---

## 1. 전체 대응표

| 프로토타입 (index.html) | Unity |
|---|---|
| `CONFIG` 객체 | 종류별 **ScriptableObject** 데이터 파일 (3장) |
| lil-gui 조절 패널 (H키) | 플레이 중 **인스펙터**에서 ScriptableObject 값 바꾸기 |
| 기본 도형 (상자, 캡슐, 구) | 처음엔 Cube / Capsule / Sphere → 나중에 KayKit 모델로 교체 (11장 순서) |
| 상자 충돌 계산 (`resolveCircleVsBoxes`) | **Collider** (Box/Capsule/Sphere). 직접 계산할 필요 없음 |
| 원형 벽 충돌 (`room4WallHit`) | 벽 조각을 원 모양으로 배치 (9-10절) |
| 레이캐스트 (`THREE.Raycaster`) | `Physics.Raycast`, `SphereCast`, `CapsuleCast` |
| `PlayerController` | `PlayerController.cs` + **CharacterController** + `PlayerAnimator.cs` |
| `ThirdPersonCamera` | **Cinemachine Camera + Third Person Follow** + `PlayerLook.cs` |
| 카메라 흔들림 | **Cinemachine Impulse** |
| `PlayerAttack` (휘두르기 → 0.12초 뒤 발사) | `PlayerAttack.cs` + 공격 애니메이션의 **Animation Event** |
| `Projectile` | `Projectile.cs` + **오브젝트 풀** (7장) |
| `FX.pool` (입자 재사용) | 효과 Particle System 프리팹 + 오브젝트 풀 |
| `GroundEnemy` 단순 길찾기 | `GroundEnemy.cs` + **NavMeshAgent** + 해골 모델·래그돌 |
| `FlyingEnemy` | `FlyingEnemy.cs` (길찾기 없이 직접 이동). 보스 소환에도 재사용 |
| `KeyAndDoor` | `KeyPickup.cs`, `Door.cs`, `Room1Manager.cs` |
| `BossController`, `BossAttacks` | `BossController.cs` (상태머신 + 공격 함수) |
| `FloorBlast` | `FloorBlast.cs` + **URP Decal Projector** |
| `BossShield` | `BossShield.cs` (반투명 구 + Sphere Collider) |
| 보스 눈·가슴 빛 | **Emission을 코드로** 켜고 끄고 색 바꾸기 + Point Light |
| 약점 판정 (직선이 약점 구를 지나는지) | 몸통 콜라이더와 **따로 둔 약점 콜라이더**에 Raycast |
| `RoomManager`, `Game` | `GameManager.cs` (게임 흐름), `BossRoomTrigger.cs` |
| `HUD`, 보스 체력바 | **Canvas (UGUI)** + `HUD.cs` |
| 마우스 잠금 (Pointer Lock) | `Cursor.lockState = CursorLockMode.Locked` |
| 잠금 해제 시 일시정지 | `Time.timeScale = 0` |
| 횃불·안개·밝기 | Point Light + Lighting 창의 Fog/Environment |

---

## 2. 프로젝트 준비

### 2-1. 패키지 설치 (Window → Package Manager → Unity Registry)
| 패키지 | 용도 |
|---|---|
| **Cinemachine** | 숄더뷰 카메라, 벽 충돌, 흔들림 |
| **AI Navigation** | 지상 몬스터·보스 길찾기 (NavMeshSurface, NavMeshAgent) |
| Input System | 템플릿에 이미 들어 있음 |

### 2-2. 프로젝트 설정
- **입력**: Edit → Project Settings → Player → Other Settings → *Active Input Handling* = **Both** 그대로. 코드는 새 Input System만 쓴다.
- **렌더링 경로**: Assets/Settings의 PC용 Renderer 에셋 → *Rendering Path* = **Forward+**
  - 이유: 방 1·4를 합치면 포인트 라이트가 16개쯤 된다. 그냥 Forward는 물체 하나에 비추는 조명 수에 제한이 있어서 횃불이 깜빡 꺼져 보일 수 있다.
- **Decal (장판 경고 원용)**: 같은 Renderer 에셋 → 맨 아래 *Add Renderer Feature* → **Decal**
- **빛 번짐(Bloom)**: 씬의 Global Volume → *Add Override* → Post-processing → **Bloom**
  - Main Camera의 *Rendering → Post Processing*도 체크해야 보인다.
  - 파이어볼, 마법구, 눈, 횃불은 머티리얼의 **Emission**을 켜면 빛나 보인다.

### 2-3. 레이어 (Edit → Project Settings → Tags and Layers)
| 레이어 | 넣을 것 |
|---|---|
| `Environment` | 바닥, 벽, 천장, 기둥, 문 |
| `Player` | 플레이어 |
| `Enemy` | 지상·비행 몬스터, 보스 몸통, 보스 보호막 |
| `PlayerProjectile` | 파이어볼 |
| `EnemyProjectile` | 적·보스 마법구 |
| `WeakPoint` | 보스 눈·가슴 약점 콜라이더 (8-5절) |
| `Ragdoll` | 해골 래그돌 뼈 콜라이더 (6장) |

**Layer Collision Matrix** (Project Settings → Physics)에서 끄는 것
- PlayerProjectile ↔ EnemyProjectile: 서로 지나침 (규칙)
- PlayerProjectile ↔ Player: 내 파이어볼이 나를 맞히지 않게
- `WeakPoint` ↔ 모든 레이어: 약점은 Raycast로만 찾는다 (몸을 밀거나 막지 않게)
- `Ragdoll` ↔ Player, Enemy, 두 Projectile: 쓰러진 뼈는 바닥·벽(Environment)과만 부딪힘

### 2-4. 폴더 구조 (추천)
```
Assets/
  Scripts/
    Player/      PlayerController, PlayerLook, PlayerAttack, PlayerHealth, PlayerAnimator, AnimationEventRelay
    Combat/      IDamageable, DamageInfo, Projectile, AreaBlast
    Pool/        SimplePool, PooledObject, PoolManager
    Enemies/     EnemyBase, GroundEnemy, FlyingEnemy, RagdollController
    Boss/        BossController, BossShield, FloorBlast, BossGlow
    World/       Door, KeyPickup, Room1Manager, BossRoomTrigger, EscapeTrigger, TorchFlicker, RoundWallBuilder
    Game/        GameManager
    UI/          HUD
  Data/          ScriptableObject 데이터 파일들 (.asset)
  Prefabs/       Player, Fireball, EnemyOrb, BossOrb, GroundEnemy, FlyingEnemy, Boss, FloorBlast, 각종 효과
  Models/        KayKit, Mixamo, 직접 만든 모델 (10장)
  Animations/    Animator Controller, Avatar Mask
  Materials/
  Scenes/        Dungeon.unity (방 1 + 복도 + 방 4)
```

> **씬은 하나로**: 다시 시작은 **씬을 다시 불러오는 방식**으로 만든다 (9-11절). 모든 걸 손으로 되돌리는 것보다 훨씬 간단하고 버그가 적다.

---

## 3. 수치 데이터 (ScriptableObject)

프로토타입의 `CONFIG`를 종류별로 나눈다. 만드는 법은 모두 같다.
1. `[CreateAssetMenu]`가 붙은 클래스를 만든다.
2. Project 창에서 우클릭 → **Create → Dungeon → ...** 으로 `.asset` 파일을 만든다.
3. 그 파일을 스크립트의 인스펙터 칸에 끌어다 넣는다.

```csharp
// Assets/Scripts/Player/PlayerData.cs
using UnityEngine;

[CreateAssetMenu(menuName = "Dungeon/Player Data")]
public class PlayerData : ScriptableObject
{
    [Header("몸")]
    public float height = 1.8f;
    public float radius = 0.4f;
    public int maxHealth = 100;

    [Header("이동")]
    public float moveSpeed = 5f;
    public float jumpHeight = 1.5f;
    public float gravity = 25f;

    [Header("순간이동")]
    public float teleportDistance = 5f;
    public float teleportCooldown = 3f;
}
```

> ⚠️ **ScriptableObject는 플레이 중에 바꾼 값이 정지해도 남는다.** 좋은 값을 찾았으면 메모해 두거나 git으로 관리하자.

### 3-1. 값 목록 (프로토타입 3단계의 시작값)

**PlayerData**
| 항목 | 값 |
|---|---|
| 키 / 반지름 / 최대 체력 | 1.8 / 0.4 / 100 |
| 이동 속도 | 5 |
| 점프 높이 / 중력 | 1.5 / 25 (점프 속도 = √(2 × 중력 × 높이)) |
| 순간이동 거리 / 쿨타임 | 5 / 3초 |

**CameraData** (Cinemachine에 옮길 값. 9-2절)
| 항목 | 값 |
|---|---|
| 어깨 위치: 오른쪽 / 위 / 뒤 | 0.6 / 1.6 / 3.5 |
| 위아래 각도 제한 | 위 70° ~ 아래 60° |
| 마우스 감도 | 프로토타입 0.0025 라디안/픽셀 ≈ **0.14도/픽셀** |
| 시야각(FOV) | 70 |
| 벽에서 띄우는 거리 | 0.2 |
| 플레이어 반투명 거리 | 1.3 |
| 피격 흔들림 세기 / 시간 | 0.15 / 0.25초 |

**FireballData**
| 항목 | 값 |
|---|---|
| 속도 / 데미지 / 사거리 | 20 / 25 / 50 |
| 지름 / 맞는 판정 반지름 | 0.4 / 0.3 |
| 쿨타임 (= 휘두르는 동작 길이) | 0.4초, 휘두르기 시작부터 셈 |
| 발사 시점 | 휘두르기 시작 **0.12초 뒤** (Animation Event 위치) |
| 예약 구간 | 끝나기 **0.15초 전**부터의 클릭 |

**AoeData** (범위 폭발)
| 반지름 | 데미지 | 쿨타임 | 최대 거리 | 맞는 높이 |
|---|---|---|---|---|
| 3 | 40 | 5초 | 25 | 4까지 |

**EnemyOrbData** (지상·비행 몬스터 마법구 공용)
| 속도 | 데미지 | 지름 | 사거리 |
|---|---|---|---|
| 10 | 10 | 0.5 | 40 |

**GroundEnemyData**
| 항목 | 값 |
|---|---|
| 키 / 반지름 / 체력 | 1.8 / 0.4 / 60 |
| 이동 속도 / 게걸음 비율 | 3 / 0.5 |
| 발견 거리 / 유지 거리 | 15 / 7 ~ 12 |
| 공격 간격 | 2초 |

**FlyingEnemyData**
| 항목 | 값 |
|---|---|
| 지름 / 체력 | 0.8 / 30 |
| 발견 거리 | 15 |
| 원 반지름 / 나는 속도 | 8 / 4 |
| 높이 범위 / 오르내림 빠르기 | 3 ~ 5 (방 1에서는 천장에 안 묻히게 최대 4.55) / 1.2 |
| 공격 간격 | 3초 |

**BossData** (감옥의 파수꾼)
| 항목 | 값 |
|---|---|
| 체력 / 이동 속도 | 600 / 2 |
| 키 / 충돌 반지름 | 4 / 1.2 |
| 공격 간격 | 2.5초 (2페이즈 1.6초). 공격이 끝난 뒤부터 셈 (장판이면 약점 노출이 끝난 뒤부터) |
| 탄막 예고 | 1초 (2페이즈 0.7초) |
| 기준선 | 75% 소환 → 50% 2페이즈 → 35% 소환 |
| 깨어남 / 포효 / 사라질 때까지 | 1.5초 / 1초 / 2초 |
| 장판 | 3개 (2페이즈 5개), 반지름 2.5, 경고 1.2초 (0.9초), 데미지 20, 무작위 범위 6m, 원끼리 2m 이상 |
| 탄막 | 5개 (2페이즈 7개 × 2번, 0.5초 간격), 60°, 속도 12, 데미지 10, 지름 0.6, 사거리 40 |
| 소환 | 도깨비불 2마리 (35%는 3마리), 보스 주변 3m · 높이 4 |
| 보호막 | 반지름 2.6, 보호막 중 장판 간격 = 공격 간격 × 2 |
| 약점 노출 | 3초, 데미지 2배, 눈 판정 0.35, 가슴 판정 0.6 |
| 색 | 뼈 `#CFC8B4`, 평소 `#BFE6FF`, 2페이즈 `#4DFF6A`, 약점 `#FFC400` |

**WorldData** (방·문·효과)
| 항목 | 값 |
|---|---|
| 방 1 | 20 × 30, 벽 높이 5 |
| 방 1 기둥 | 1.5m 사각, (±4, ±6) |
| 방 1 시작 위치 | (0, 11), 문 반대쪽 |
| 문 | 너비 3, 높이 3 |
| 복도 | 길이 10, 천장 3.5 |
| 방 4 | **네모 30 × 30** (원래 지름 30 원형), 천장 8 |
| 방 4 기둥 | 중심에서 9m, 대각선 4방향 |
| 기둥 굵기 (KayKit) | 2.0 (프로토타입 1.5) |
| 문 구멍 (KayKit `wall_door`) | 폭 2.5 × 높이 3.2 (프로토타입 3 × 3) |
| 방 4 횃불 | 6개 |
| 열쇠 줍는 거리 | 1.2 |
| 문 열리는 거리 / 속도 | 3 / 1.5 |
| 보스전 시작 | 방 4 입구에서 3m 안쪽 |
| 맞을 때 번쩍임 / 죽고 사라질 때까지 | 0.1초 / 1초 (래그돌은 6장) |
| 화면 빨개짐 / 순간이동 빛 | 0.35초 / 0.3초 |
| 숨었다 보이면 쏘기까지 최소 | 0.5초 |

> **조명 밝기 숫자는 그대로 옮기지 않는다.** three.js와 URP는 빛의 단위가 달라서, 같은 숫자를 넣어도 밝기가 다르다. 대신 **느낌**을 맞춘다.
> - "어둡지만 기둥·몬스터는 잘 보이는 정도"
> - 따뜻한 회색 전체 조명 (Environment Lighting → Ambient Color 약 `#A89C8C`)
> - 주황 횃불 (`#FF8A3A`), 비추는 거리 약 24m
> - 안개 20 ~ 70m

---

## 4. 확정된 게임 규칙 모음

프로토타입을 만들며 질문으로 정한 규칙들이다. **코드보다 이 목록이 더 중요하다.**

### 색 규칙
| 색 | 쓰는 곳 |
|---|---|
| 주황 | 내 공격 |
| 보라 | 적 공격 |
| 청록 | 도깨비불 |
| 빨강 | 장판 경고 |
| 하얀 푸른빛 / 초록 / 노랑 | 보스 빛 (평소 / 2페이즈 / 약점 노출). 보호막도 하얀 푸른빛 |

### 플레이어
- WASD는 **카메라 기준** 이동이다. 몸은 항상 카메라의 수평 방향을 바라본다 (옆걸음·뒷걸음 가능 → 2D Blend Tree).
- 점프는 땅에 있을 때만 된다.
- 순간이동
  - **공중에서도 가능**, 수평으로만.
  - 방향은 누르고 있는 이동 방향, 아무것도 안 누르면 앞.
  - 벽·기둥·닫힌 문 **앞에서 멈춘다**. **몬스터·보스는 통과한다**.
  - **무적 시간은 없다**.
- 피격되면 화면 가장자리가 빨개지고 카메라가 흔들린다.

### 카메라
- 오른쪽 어깨 뒤 숄더뷰. 위치는 **살짝만 부드럽게** 따라가고, 마우스 회전은 즉시 반응한다.
- 벽이 사이에 있으면 카메라를 앞으로 당긴다. 너무 가까우면 플레이어를 **반투명**하게 한다.

### 공격
- **3D 조준**
  1. 화면 중앙에서 레이를 쏜다. 카메라와 플레이어 사이에 있는 물체는 무시한다.
  2. 아무것도 안 맞으면 50m 앞을 조준점으로 쓴다.
  3. 지팡이 끝에서 조준점을 향해 발사한다 (위아래 방향 포함).
- **파이어볼**
  - 좌클릭 → 지팡이를 휘두르고 → **Animation Event**에서 발사 (휘두르기 시작 약 0.12초 뒤).
  - 조준 방향은 **발사하는 순간**의 조준점.
  - **연사 없음**. 클릭 한 번 = 한 발. 쿨타임 0.4초는 휘두르기 시작부터 센다.
  - 휘두르는 중 클릭: 끝나기 **0.15초 전부터는 예약** → 끝나자마자 한 번 더. 그보다 이르면 무시.
- **범위 폭발**
  - 우클릭을 **누르는 동안** 바닥에 원, **떼면** 폭발.
  - 조준점이 벽·공중이면 그 아래 바닥. 25m보다 멀면 25m로, 방 밖으로는 안 나감.
  - 쿨타임 중에는 원이 **회색**이고, 떼도 터지지 않는다.
  - 누른 채로 **좌클릭하면 취소** (쿨타임 안 씀, 파이어볼도 안 나감).
  - 나는 피해를 입지 않는다. 보스 약점과는 상관없이 **평소 데미지**.
- **내 공격과 적 마법구는 서로 지나친다.**

### 몬스터 (방 1)
- 상태: 대기 → 추격 → 공격.
- 발견: 거리 15 안에 들어오거나 **공격에 맞으면**. 한 번 발견하면 계속 추격.
- **지상 몬스터** (해골 마법사)
  - 7~12m 거리를 유지하며 **옆으로 천천히 게걸음**. 막히면 방향을 바꾸고, 가끔 스스로도 바꾼다.
  - 플레이어가 **안 보이면 쏘지 않는다**. 다시 보이면 최소 0.5초 뒤에 쏜다.
  - 죽으면 **래그돌**로 맞은 방향으로 쓰러진다.
- **비행 몬스터** (도깨비불): 플레이어 주변을 원(반지름 8)을 그리며 날며 공격. 죽으면 래그돌 없이 빛이 꺼지며 떨어진다.
- 적 마법구는 **쏘는 순간의 플레이어 위치로 직선**. 유도·예측 없음.
- 머리 위 **체력바**. 맞으면 0.1초 하얗게 번쩍인다.
- 마지막 몬스터가 죽으면 문 앞에 열쇠. 열쇠를 줍고 문에 다가가면 열린다.

### 보스 (방 4) — 감옥의 파수꾼
- **보스전 시작**: 방 4에 3m 들어오면 입구 문이 닫히고 보스가 깨어난다. **체력은 채우지 않는다.** 화면 위에 이름과 체력바.
- **잠듦·깨어남 동안은 피해 없음.**
- **평소 공격**: 장판과 탄막 중 **무작위**, 같은 패턴 **3번 연속 금지**.
- **장판**
  - 1개는 **플레이어 발밑**, 나머지는 **주변 6m 안 무작위** (방 밖으로 안 나감, 원끼리 중심 2m 이상).
  - 빨간 원 안쪽이 **점점 차오르고**, 꽉 차는 순간 폭발. 그때 원 안(수평 거리)이면 맞음 → **점프로는 못 피하고 이동해서 피한다**.
  - 여러 원이 겹쳐도 **한 번만** 맞는다.
  - 따로 예고 상태는 없다. 보스가 팔을 드는 동작 + 빨간 원이 예고.
  - 다 터지면 → **약점 노출 3초**.
- **탄막**: 예고(팔을 앞으로, 1초 / 0.7초) → 보라 마법구 부채꼴. 2페이즈는 0.5초 뒤 **틈 위치를 엇갈려 한 번 더**. 탄막 뒤에는 약점 노출이 없다.
- **소환 + 보호막** (체력 75%, 35%)
  - 도깨비불 2마리 (35%는 3마리). 보스 주변 높이 4에서 청록 빛과 함께 나타나고, **처음부터 플레이어를 발견**.
  - 보호막: 하얀 푸른빛 반투명 구 (반지름 2.6). 있는 동안 **파이어볼·범위 폭발 모두 피해 없음** (파이어볼은 표면에서 터짐).
  - 보스는 **제자리**, **장판만** 평소의 **2배 간격**. 보호막 중 장판 뒤에는 약점 노출 없음.
  - 도깨비불을 **모두 잡으면** 보호막이 깨짐 → **약점 노출 3초**.
- **기준선은 건너뛰지 않는다**: 한 번의 공격으로 75%·50%·35% 아래로 떨어지지 않고, 그 선에서 멈춘 뒤 해당 행동을 시작한다.
- **약점 노출 3초**: 보스가 멈춰 숨을 고른다. 눈 2개(판정 0.35)와 가슴 핵(0.6)이 **진한 노랑으로 강하게 깜빡임**. 그곳을 파이어볼로 맞히면 **2배**, 노란 불꽃이 크게 튄다. 노출이 아닐 때는 그곳도 평소 데미지.
- **2페이즈 (50%)**: 포효 1초(번쩍임 + 화면 흔들림, 공격 안 함) → 빛 초록, 공격 간격 1.6초, 예고 0.7초, 장판 5개·경고 0.9초, 탄막 7개 × 2번, 소환 3마리.
- 몸에 닿으면 **밀려나기만** 한다 (보호막 중에는 보호막 크기로 밀려남).
- 보스가 죽으면 남은 보스 마법구·장판·도깨비불이 사라지고 출구가 열린다. 출구로 나가면 **"탈출 성공!"**.

### 게임 흐름
- **죽으면 게임 오버 → 방 1부터** 다시 시작한다. 화면 표시: 크게 "1 또는 클릭: 처음부터".
- **1**: 게임 처음부터 (언제나).
- **R** (지금 방 처음부터), **4** (보스방 바로, 체력 가득): **에디터·개발 빌드에서만** 동작 (`#if UNITY_EDITOR || DEVELOPMENT_BUILD`). 게임 오버 화면에 작게 "R: (테스트) 이 방 처음부터".
- **ESC**로 마우스 잠금이 풀리면 게임이 **멈춘다**. 화면을 클릭하면 계속.

---

## 5. 모델·애니메이션 (스킬 31·32·33)

> 순서: 기본 도형으로 게임이 다 돌아간 **뒤에** 모델을 바꾼다 (11장 17~19단계). 코드는 처음부터 "애니메이션이 붙을 자리"를 비워 두면 교체가 쉽다.

### 5-1. 쓸 모델
| 대상 | 파일 | 비고 |
|---|---|---|
| 플레이어 | KayKit Adventurers `Characters/fbx/Mage.fbx` | 지팡이 `staff.fbx`를 손에 붙임 |
| 지상 몬스터 | KayKit Skeletons `Skeleton_Mage.fbx` | 마법구를 쏘는 해골 마법사 |
| 보스 | KayKit Skeletons `Skeleton_Warrior.fbx` | **크기를 키워 키 4m** |
| 애니메이션 | 두 팩의 `Animations/fbx/Rig_Medium/` (General, MovementBasic) | 두 팩 내용이 같으니 한 번만 가져온다 |
| 텍스처 | `mage_texture.png`, `skeleton_texture.png` | 색상표 한 장짜리 텍스처 |

### 5-2. 가져오기와 Rig 설정 (Generic으로 확정)
1. 파일을 `Assets/Models/KayKit/` 아래에 끌어다 놓는다.
2. Project 창에서 캐릭터 모델(.fbx)을 클릭 → **Model** 탭 → *Scale Factor* = **0.8** → Apply
3. **Rig** 탭
   - *Animation Type* = **Generic**
   - *Avatar Definition* = **Create From This Model**, *Root node* = 맨 위 뼈(보통 `root`) → **Apply**
4. 애니메이션 FBX(`Rig_Medium_General`, `MovementBasic`, `MovementAdvanced`, `CombatRanged`, `Special`)
   - Model 탭 *Scale Factor* = **0.8** (캐릭터와 같아야 걸음 폭이 맞음)
   - Rig = **Generic**, *Avatar Definition* = **Copy From Other Avatar** → Mage의 Avatar
   - 해골용은 Skeleton 모델의 Avatar를 쓰거나, 같은 뼈라 Mage Avatar를 그대로 써도 된다.

> 아래 Humanoid 비교표는 참고용이다. 필요한 애니가 KayKit 팩에 거의 다 있어서 **Generic**으로 정했다 (자세가 틀어질 일이 없고 설정이 단순).
4. **Animation** 탭에서 클립마다
   - 걷기·달리기·대기: **Loop Time** 체크
   - *Root Transform Rotation / Position (Y) / Position (XZ)*: **Bake Into Pose** 체크 (애니메이션이 캐릭터를 움직이지 않게. 이동은 코드가 한다)
5. **Materials** 탭 → *Extract Materials* → 폴더 선택. 꺼낸 머티리얼의 셰이더가 URP/Lit인지 확인 (분홍색이면 Edit → Rendering → Materials → Convert).

**Humanoid vs Generic — 왜 Humanoid인가**
| | Generic | Humanoid |
|---|---|---|
| 뜻 | 뼈 이름 그대로 재생 | 뼈를 "사람 몸 표준(머리·팔·다리)"에 맞춰 재생 |
| KayKit 애니만 쓸 때 | ✅ 된다 (같은 Rig_Medium 뼈라서) | ✅ 된다 |
| **Mixamo 애니를 섞을 때** | ❌ 뼈 이름이 달라서 안 움직임 | ✅ **리타게팅**으로 아무 사람형 애니나 재생 |
| Avatar Mask (상체만) | Transform 목록에서 뼈를 하나하나 체크 | 몸 그림에서 클릭으로 끝 |
| 단점 | — | 손가락·장신구 뼈처럼 표준에 없는 뼈는 무시됨. 가끔 자세가 살짝 달라짐 |

→ (처음 계획) Mixamo를 섞을 것 같아 Humanoid를 추천했지만, **Character Animations 팩에 필요한 동작이 있어서 Generic으로 바꿨다.** Mixamo 동작을 꼭 넣어야 하면 그때 Humanoid로 바꾼다.

### 5-3. 쓸 애니메이션 (Character Animations 1.1 팩에서 확인함)
| 쓰는 곳 | 클립 (FBX 파일) |
|---|---|
| 대기 / 앞으로 | `Idle_A` (General) / `Running_A` 또는 `Walking_A` (MovementBasic) |
| 뒷걸음 | `Walking_Backwards` (MovementAdvanced) |
| 옆걸음 | `Running_Strafe_Left`, `Running_Strafe_Right` (MovementAdvanced) |
| 점프 | `Jump_Start`, `Jump_Idle`, `Jump_Land` (MovementBasic) |
| 지팡이 공격 (플레이어) | `Ranged_Magic_Shoot` (CombatRanged) |
| 해골 마법사 마법구 | `Ranged_Magic_Shoot` 또는 `Ranged_Magic_Spellcasting` |
| 피격 / 죽음 | `Hit_A` / 래그돌 (플레이어는 `Death_A`) |
| 해골 걷기 | `Skeletons_Walking` (Special) |
| 보스 잠듦 → 깨어남 | `Skeletons_Inactive_Floor_Pose` → `Skeletons_Awaken_Floor` (Special) |
| 보스 탄막 예고 | `Ranged_Magic_Raise` 또는 `Ranged_Magic_Spellcasting` |
| 보스 장판 (팔 들기) | `Ranged_Magic_Spellcasting_Long` 등 눈으로 골라 보기 |
| 보스 소환 | `Ranged_Magic_Summon` |
| 보스 포효 | `Skeletons_Taunt` |
| 보스 약점 노출 (숨 고르기) | 딱 맞는 클립 없음 → `Idle_B` 또는 `Skeletons_Inactive_Standing_Pose` **(제안)**. 어색하면 이것만 Mixamo |

### 5-3-1. (예비) 그래도 빠진 애니메이션 구하기
기본 팩에 있는 것: Idle, Walking, Running, Jump(Start/Idle/Land), Hit, Death, **Throw**, Use_Item, Interact, Spawn
없는 것: **옆걸음, 뒷걸음, 지팡이 공격**, 보스용 동작(팔 들기, 숨 고르기, 포효)

1. **먼저 KayKit Character Animations 팩** (https://kaylousberg.itch.io/kaykit-character-animations)
   - 받은 뒤 클립 이름에 *Strafe*, *Backwards*, *Attack*, *Spellcast*, *Cast* 등이 있는지 확인한다.
   - 같은 Rig_Medium이면 3단계처럼 *Copy From Other Avatar*로 바로 쓴다.
2. **없으면 Mixamo** (https://www.mixamo.com, Adobe 계정 필요, 무료)
   - 검색어 예: `Strafe Left`, `Strafe Right`, `Walking Backwards`, `Standing 1H Magic Attack`, `Magic Spell Casting`, `Zombie Scream`(포효), `Dizzy`·`Tired`(숨 고르기)
   - 오른쪽에서 **In Place** 체크 (제자리 걷기. 있는 애니만 나옴)
   - Download: Format **FBX for Unity**, Skin **Without Skin**, 30fps
   - Unity에서 Rig = **Humanoid**, Avatar Definition = **Create From This Model** (Mixamo 뼈 기준으로 Avatar를 따로 만든다)
   - 이제 이 클립을 KayKit 캐릭터의 Animator에 넣어도 Humanoid 리타게팅으로 움직인다.
   - 리타게팅 후 팔이 몸을 뚫으면: 클립 Import Settings → *Muscles & Settings* 대신, Animator 상태 오른쪽의 *Foot IK* 체크, 또는 다른 애니로 바꾼다.

### 5-4. 플레이어 Animator (스킬 31)
**만들기**: `Assets/Animations`에서 우클릭 → Create → **Animator Controller** → `PlayerAnimator`. 플레이어 모델(자식 오브젝트)의 Animator 컴포넌트 *Controller* 칸에 넣는다. **Apply Root Motion은 끈다.**

**파라미터** (Animator 창 왼쪽 Parameters 탭 → +)
| 이름 | 종류 | 누가 넣나 |
|---|---|---|
| `MoveX`, `MoveY` | Float | 매 프레임, 몸 기준 이동 방향 (-1 ~ 1) |
| `IsGrounded` | Bool | 매 프레임, `controller.isGrounded` |
| `Jump` | Trigger | 점프한 순간 |
| `Attack` | Trigger | 휘두르기 시작 (상체 레이어) |
| `Hit` | Trigger | 맞은 순간 |
| `Dead` | Bool | 죽은 순간 |

**Base Layer 상태와 전환**
```
[Locomotion (2D Blend Tree)] ──Jump──▶ [Jump_Start] ──(끝)──▶ [Jump_Idle] ──IsGrounded=true──▶ [Jump_Land] ──(끝)──▶ Locomotion
Any State ──Hit──▶ [Hit_A] ──(끝)──▶ Locomotion
Any State ──Dead=true──▶ [Death_A]   (Can Transition To Self 끔, 되돌아가는 전환 없음)
```
- 전환 화살표 만들기: 상태 우클릭 → *Make Transition* → 다음 상태 클릭.
- 조건이 있는 전환은 **Has Exit Time 체크 해제**, *Transition Duration* 0.1.
- "(끝)" 전환은 조건 없이 **Has Exit Time 체크**, Exit Time 0.9.

### 5-5. 2D Blend Tree — 앞·뒤·옆걸음 (스킬 32)
1. Base Layer 빈 곳 우클릭 → *Create State → From New Blend Tree* → 이름 `Locomotion` (기본 상태로: 우클릭 → *Set as Layer Default State*)
2. 더블클릭해서 들어가 Blend Tree 클릭 → *Blend Type* = **2D Freeform Directional**, Parameters = `MoveX`, `MoveY`
3. *Motion* 목록에 + → Add Motion Field를 5번, 클립과 위치를 넣는다.

| 클립 | Pos X | Pos Y |
|---|---|---|
| Idle_A | 0 | 0 |
| Running_A (또는 Walking_A) | 0 | 1 |
| 뒷걸음 (Walking Backwards) | 0 | -1 |
| 왼쪽 옆걸음 (Strafe Left) | -1 | 0 |
| 오른쪽 옆걸음 (Strafe Right) | 1 | 0 |

**코드에서 값 넣기**
```csharp
// PlayerAnimator.cs (플레이어 루트에 붙임)
using UnityEngine;

public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;      // 자식 모델의 Animator
    [SerializeField] PlayerController mover;  // 이번 프레임 이동 속도를 알려줌

    void Update()
    {
        // 월드 기준 이동 속도를 "몸 기준"으로 바꿈: 앞이면 (0, 1), 오른쪽이면 (1, 0)
        Vector3 local = transform.InverseTransformDirection(mover.HorizontalVelocity) / mover.Data.moveSpeed;
        // 0.1초 동안 부드럽게 바뀌게 (dampTime)
        animator.SetFloat("MoveX", local.x, 0.1f, Time.deltaTime);
        animator.SetFloat("MoveY", local.z, 0.1f, Time.deltaTime);
        animator.SetBool("IsGrounded", mover.IsGrounded);
    }
}
```
- `PlayerController`에 `public Vector3 HorizontalVelocity`, `public bool IsGrounded`, `public PlayerData Data`를 만들어 둔다.
- 대각선(W+D)은 (0.7, 0.7)이 되고, Blend Tree가 앞·오른쪽 애니를 섞어 준다.

### 5-6. 걸으면서 쏘기 — 상체 레이어 (Avatar Mask)
1. Project 우클릭 → Create → **Avatar Mask** → `UpperBody`
   - (Generic) *Transform* 펼치기 → *Use skeleton from* = Mage Avatar → **Import skeleton**
   - 뼈 목록에서 **전부 체크 해제** → `spine`(척추)부터 그 아래 **가슴·목·머리·팔·손** 뼈만 다시 체크
   - (Humanoid였다면 그림에서 다리·발·Root만 빨갛게 하면 끝)
2. Animator 창 Layers 탭 → + → `UpperBody` 레이어
   - 톱니바퀴: *Weight* = 1, *Mask* = UpperBody, *Blending* = **Override**
3. 레이어 안에 상태 2개
   - `Empty` (Motion 없음, 기본 상태)
   - `Attack` (지팡이 공격 클립. 없으면 KayKit **Throw**로 먼저 시작)
4. 전환
   - **Any State → Attack**: 조건 `Attack`, Has Exit Time 끔, Duration 0.05, **Can Transition To Self 체크** (예약된 두 번째 휘두르기용)
   - **Attack → Empty**: 조건 없음, Has Exit Time 체크(0.9), Duration 0.1
5. **휘두르는 길이를 0.4초로 맞추기**: Attack 상태의 *Speed* = (클립 길이 ÷ 0.4). 예: 클립이 1.2초면 Speed 3.

→ 다리는 Base Layer가 걷고, 상체는 UpperBody 레이어가 휘두른다.

### 5-7. Animation Event로 발사 (스킬 33)
**이벤트 넣기** (FBX 클립은 직접 고칠 수 없어서 Import Settings에서 넣는다)
1. 공격 클립이 들어 있는 FBX 클릭 → **Animation** 탭 → 클립 선택
2. 아래 **Events** 펼치기 → 미리보기를 움직여 **지팡이를 앞으로 내미는 프레임**에 놓고 *Add Event*
   - *Function* = `FireStaff`
   - 위치 기준: Speed 적용 후 **휘두르기 시작 약 0.12초**. Speed가 3이면 클립 시간 0.36초쯤.
3. 같은 방법으로 마지막 근처에 `SwingEnd` 이벤트 (선택. 아래 코드는 시간으로도 끝을 잰다)
4. **Apply**

**이벤트를 받는 스크립트 위치 주의**: 이벤트는 **Animator가 붙은 오브젝트(자식 모델)**의 스크립트로만 간다. `PlayerAttack`은 루트에 있으므로 중계 스크립트를 모델에 붙인다.
```csharp
// AnimationEventRelay.cs — Animator가 있는 자식 모델에 붙임
using UnityEngine;

public class AnimationEventRelay : MonoBehaviour
{
    [SerializeField] PlayerAttack attack;
    public void FireStaff() => attack.OnFireEvent();   // 클립의 이벤트 이름과 같아야 함
}
```

**PlayerAttack의 휘두르기·예약** (프로토타입 `PlayerAttack`과 같은 흐름)
```csharp
// PlayerAttack.cs 중 파이어볼 부분
bool swinging, fired, queued;
float swingTimer;
float SwingLength => fireData.cooldown;       // 0.4초 (Attack 상태 Speed를 이 길이에 맞춤)

void OnAttackPressed()                         // Input의 Attack.performed 에 연결
{
    if (aoeAiming) { CancelAoe(); return; }    // 범위 폭발 조준 중 = 취소
    if (!swinging) { StartSwing(); return; }
    // 휘두르는 중: 끝나기 0.15초 전부터만 예약, 그보다 이르면 무시
    if (SwingLength - swingTimer <= fireData.reserveWindow) queued = true;
}

void StartSwing()
{
    swinging = true; fired = false; queued = false; swingTimer = 0f;
    animator.SetTrigger("Attack");
}

public void OnFireEvent()                       // Animation Event가 부름
{
    if (!swinging || fired) return;             // 한 번 휘두르기에 한 발만
    fired = true;
    FireFireball();                             // 이 순간의 조준점으로 발사 (9-3절)
}

void Update()
{
    if (!swinging) return;
    swingTimer += Time.deltaTime;
    if (swingTimer >= SwingLength)
    {
        if (!fired) OnFireEvent();              // 안전장치: 전환이 끊겨 이벤트가 안 왔으면 여기서라도 발사
        swinging = false;
        if (queued && !aoeAiming) StartSwing(); // 예약된 클릭 → 끝나자마자 한 번 더
    }
}
```
> 모델이 생기기 전(11장 6단계)에는 `Update`에서 `swingTimer >= fireData.fireDelay(0.12)`일 때 `OnFireEvent()`를 부르게 해 둔다. 17단계에서 이 줄을 지우고 Animation Event로 바꾼다.

### 5-8. 지팡이를 손 뼈에 붙이기
1. Hierarchy에서 플레이어 모델을 펼쳐 오른손 뼈를 찾는다. KayKit은 보통 **`handslot.r`** 같은 손 슬롯 뼈가 있다 (없으면 `hand.r` / `RightHand`).
2. `staff.fbx`를 그 뼈의 **자식**으로 끌어다 넣고, 위치·회전을 0에서 시작해 손에 맞게 조정한다.
3. 지팡이 끝에 빈 오브젝트 **`staffTip`**을 만든다 → `PlayerAttack`의 발사 지점 칸에 넣는다.
   - 애니메이션 중에도 손을 따라 움직이므로, 발사 순간의 지팡이 끝에서 파이어볼이 나간다.
   - 지팡이 끝이 벽 속이면 가슴 앞에서 발사 (프로토타입과 같음).

### 5-9. 해골 몬스터·보스 Animator
**지상 몬스터 (Skeleton_Mage)** — `GroundEnemyAnimator`
| 상태 | 클립 | 조건 |
|---|---|---|
| Locomotion | 플레이어와 같은 2D Blend Tree (게걸음용) | 기본 |
| Cast (상체 레이어) | Throw 또는 Spellcast | `Attack` 트리거. **Animation Event `FireOrb`** 에서 마법구 발사 |
| Hit | Hit_A | `Hit` 트리거 |
| (죽음) | 없음 → **래그돌** (6장) | — |

- 코드: `agent.velocity`를 몸 기준으로 바꿔 `MoveX/MoveY`에 넣는다 (5-5절과 같은 식).

**보스 (Skeleton_Warrior, 키 4m)** — `BossAnimator`
| 상태 | 클립 (예) | 들어가는 때 |
|---|---|---|
| Sleep | Idle을 웅크린 자세로, 또는 Mixamo `Sitting Idle` | 기본 |
| Wake | Spawn_Ground | `Wake` 트리거 |
| Walk | Walking_A | `Speed` > 0.1 |
| Telegraph | 팔을 앞으로 뻗는 시전 동작 (Mixamo `Magic Spell Casting` 등) | `Telegraph` 트리거 |
| FireFan | 앞으로 내미는 동작 | 예고 끝 |
| Blast | 두 팔을 들었다 내리치는 동작 (Mixamo `Standing 2H Magic Area Attack` 등) | `Blast` 트리거. **Animation Event `BlastSlam`**은 연출만 (판정은 FloorBlast가 시간으로) |
| Weak | 숨 고르기 (Mixamo `Tired` / `Dizzy`) | `Weak` 트리거 |
| Summon | Use_Item 또는 팔을 드는 동작 | `Summon` 트리거 |
| Roar | Mixamo `Zombie Scream` 등 | `Roar` 트리거 |
| Hit | Hit_A (상체 레이어, 짧게) | `Hit` 트리거 |
| (죽음) | **래그돌** | — |

- **보스 크기**: 모델의 Transform *Scale*을 키워 키 4m로 (KayKit 키를 재서 4 ÷ 원래 키). NavMeshAgent·콜라이더 값은 스케일 영향을 받으므로 9-7절 값을 다시 맞춘다.
- 보스의 **판단(상태머신)은 코드**가 하고, Animator는 **보여주기만** 한다. 코드가 상태를 바꿀 때 트리거를 하나씩 넣는다 (8-2절 `SetState`).

---

## 6. 래그돌 (스킬 34)

죽는 순간 애니메이션을 끄고 물리로 쓰러지게 한다. **지상 해골·보스**에 쓴다. 도깨비불은 래그돌 없이 빛이 꺼지며 떨어진다.

### 6-1. Ragdoll Wizard로 만들기
1. 해골 프리팹을 씬에 놓고 **GameObject → 3D Object → Ragdoll...**
2. 칸마다 뼈를 끌어다 넣는다 (Hierarchy에서 모델 펼치기)

| 칸 | 넣을 뼈 (이름은 모델마다 다름) |
|---|---|
| Pelvis | hips |
| Left/Right Hips | upperleg.l / upperleg.r |
| Left/Right Knee | lowerleg.l / lowerleg.r |
| Left/Right Foot | foot.l / foot.r |
| Left/Right Arm | upperarm.l / upperarm.r |
| Left/Right Elbow | lowerarm.l / lowerarm.r |
| Middle Spine | spine 또는 chest |
| Head | head |

3. *Total Mass*: 지상 해골 20, 보스 80 **(제안)** → **Create**
4. 뼈마다 Rigidbody + Collider + Character Joint가 생겼다. 이 뼈 콜라이더들을 모두 **`Ragdoll` 레이어**로 바꾼다 (부모 선택 → Layer 바꿀 때 "자식도 바꿀까요?" → *Yes, change children*… 단, 루트 콜라이더는 Enemy로 되돌린다).
5. 보스는 **스케일을 키운 뒤에** Wizard를 실행한다 (콜라이더 크기가 맞게 나옴).

### 6-2. 살아 있는 동안은 꺼 두고, 죽는 순간 켜기
```csharp
// RagdollController.cs — 해골 루트에 붙임
using UnityEngine;
using UnityEngine.AI;

public class RagdollController : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] Collider mainCollider;      // 살아 있을 때 맞는 몸통 캡슐 (Enemy 레이어)
    Rigidbody[] bones;
    Collider[] boneColliders;

    void Awake()
    {
        bones = animator.GetComponentsInChildren<Rigidbody>();
        boneColliders = new Collider[bones.Length];
        for (int i = 0; i < bones.Length; i++) boneColliders[i] = bones[i].GetComponent<Collider>();
        SetRagdoll(false);                       // 처음엔 애니메이션이 뼈를 움직임
    }

    void SetRagdoll(bool on)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i].isKinematic = !on;          // 꺼져 있으면 물리가 뼈를 건드리지 않음
            boneColliders[i].enabled = on;
        }
    }

    // 죽는 순간 부름. hitPoint·hitDir = 마지막으로 맞은 곳과 방향
    public void Activate(Vector3 hitPoint, Vector3 hitDir, float force)
    {
        animator.enabled = false;                                // 1) 애니메이션 끄기
        var agent = GetComponent<NavMeshAgent>();
        if (agent) agent.enabled = false;                        //    길찾기 끄기
        mainCollider.enabled = false;                            //    살아 있을 때 몸통 판정 끄기
        SetRagdoll(true);                                        // 2) 뼈 물리 켜기

        // 3) 맞은 곳에서 가장 가까운 뼈를 맞은 방향으로 밀기
        Rigidbody nearest = bones[0];
        float best = float.MaxValue;
        foreach (var b in bones)
        {
            float d = (b.worldCenterOfMass - hitPoint).sqrMagnitude;
            if (d < best) { best = d; nearest = b; }
        }
        nearest.AddForce((hitDir + Vector3.up * 0.3f).normalized * force, ForceMode.Impulse);
    }
}
```
- 힘: 지상 해골 8, 보스 30 **(제안)**. 범위 폭발로 죽으면 `hitDir` = 폭발 중심 → 해골 방향.
- 사라지는 시간: 지상 해골 **3초**, 보스 **4초** 뒤 **(제안)** (프로토타입은 1초·2초였지만 래그돌은 쓰러지는 데 시간이 더 걸린다). 사라질 때는 뼈 위치에서 뼛가루 파티클.
- 보스 죽음 때 **약점 Emission을 서서히 끈다** (8-6절).

---

## 7. 오브젝트 풀링 (스킬 04)

`Instantiate`/`Destroy`를 계속 하면 메모리 청소(GC) 때문에 화면이 잠깐 멈출 수 있다. 미리 만들어 두고 **꺼 두었다가(SetActive false) 다시 쓰는** 것이 풀링이다. 프로토타입의 `FX.pool`(입자 재사용)과 같은 생각이다.

> Unity에도 `UnityEngine.Pool.ObjectPool<T>`가 있지만, **증빙용으로는 직접 만든 작은 풀이 낫다** ("기성 기능을 켜기만 한 것"으로 보이지 않게).

### 7-1. 풀 스크립트
```csharp
// SimplePool.cs — 프리팹 하나당 하나. 빈 오브젝트 "Pools" 아래에 여러 개 둠
using System.Collections.Generic;
using UnityEngine;

public class SimplePool : MonoBehaviour
{
    [SerializeField] GameObject prefab;
    [SerializeField] int prewarm = 10;                 // 시작할 때 미리 만들 개수

    readonly Queue<GameObject> idle = new();           // 쉬고 있는 것 (꺼져 있음)
    readonly List<GameObject> active = new();          // 사용 중인 것

    void Awake()
    {
        for (int i = 0; i < prewarm; i++) idle.Enqueue(Create());
    }

    GameObject Create()
    {
        var obj = Instantiate(prefab, transform);
        obj.GetComponent<PooledObject>().pool = this;  // 돌아올 풀을 알려 줌
        obj.SetActive(false);
        return obj;
    }

    // 꺼내기: 쉬는 것이 없으면 새로 만듦
    public GameObject Get(Vector3 position, Quaternion rotation)
    {
        var obj = idle.Count > 0 ? idle.Dequeue() : Create();
        obj.transform.SetPositionAndRotation(position, rotation);
        obj.SetActive(true);                           // OnEnable에서 값 초기화
        active.Add(obj);
        return obj;
    }

    // 돌려놓기
    public void Release(GameObject obj)
    {
        if (!obj.activeSelf) return;                   // 이미 돌아옴 (두 번 돌려놓기 방지)
        obj.SetActive(false);
        active.Remove(obj);
        idle.Enqueue(obj);
    }

    // 사용 중인 것 전부 돌려놓기 (보스가 죽을 때 보스 마법구 지우기 등)
    public void ReleaseAll()
    {
        foreach (var obj in active.ToArray()) Release(obj);
    }
}
```
```csharp
// PooledObject.cs — 풀에 들어가는 프리팹에 붙임
using UnityEngine;

public class PooledObject : MonoBehaviour
{
    [HideInInspector] public SimplePool pool;
    public void Release()
    {
        if (pool != null) pool.Release(gameObject);
        else Destroy(gameObject);                      // 풀 없이 씬에 직접 놓은 경우
    }
}
```
```csharp
// PoolManager.cs — 어디서든 풀을 찾을 수 있게
using UnityEngine;

public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance;
    public SimplePool fireball, enemyOrb, bossOrb, floorBlast, wisp;
    public SimplePool smallExplosion, bigExplosion, purpleExplosion, weakSpark, teleportFlash;
    void Awake() => Instance = this;
}
```

### 7-2. 무엇을 풀로 만드나
| 풀 | 미리 만들 개수 (제안) | 돌아가는 때 |
|---|---|---|
| 파이어볼 | 10 | 무언가에 맞음 / 사거리 끝 |
| 적 마법구 | 15 | 같음 |
| 보스 탄막 | 30 (7개 × 2번 + 여유) | 같음 + 보스 죽음 때 `ReleaseAll` |
| 장판 (`FloorBlast`) | 6 | 폭발 후 0.3초 + 보스 죽음 때 `ReleaseAll` |
| 폭발·불꽃 효과 | 종류별 10 | 파티클 재생 끝 |
| 도깨비불 (보스 소환) | 3 | 죽는 연출 끝 + 보스 죽음 때 |

### 7-3. 풀로 바꿀 때 고칠 곳
- **`Destroy(gameObject)` → `GetComponent<PooledObject>().Release()`**
- **초기화는 `Start`가 아니라 `OnEnable`에서**: `Start`는 처음 한 번만 불린다.
  ```csharp
  // Projectile.cs
  void OnEnable() { traveled = 0f; }   // 다시 꺼내질 때마다 날아간 거리 초기화
  public void Launch(Vector3 dir, float speed, int damage, float range) { ... }   // 꺼낸 직후 값 넣기
  ```
- **효과 파티클**: Particle System → *Main* → *Stop Action* = **Callback**, 그리고
  ```csharp
  // PooledEffect.cs — 효과 프리팹에 붙임
  void OnEnable() => GetComponent<ParticleSystem>().Play();
  void OnParticleSystemStopped() => GetComponent<PooledObject>().Release();  // 재생이 끝나면 풀로
  ```
- **Trail Renderer**가 있으면 꺼낼 때 `trail.Clear()` (안 하면 이전 위치에서 꼬리가 길게 그어진다).
- **보스 소환 도깨비불**: `PoolManager.Instance.wisp.Get(...)` → `FlyingEnemy.ResetForSummon()`에서 체력·상태(Chase)·`summoned = true`를 다시 넣는다.

---

## 8. 보스 (스킬 28·37)

### 8-1. 오브젝트 구성
```
Boss (BossController, NavMeshAgent, CapsuleCollider[Enemy], RagdollController, Cinemachine Impulse Source)
├─ Model (Skeleton_Warrior, Animator, BossAnimEventRelay)
│   └─ … 뼈 …
│       ├─ head
│       │   ├─ EyeL  (작은 구 + Emission 머티리얼, SphereCollider[WeakPoint, Is Trigger])
│       │   └─ EyeR  (같음)
│       └─ chest
│           └─ Core  (구 + Emission, SphereCollider[WeakPoint, Is Trigger])
├─ BossLight (Point Light)
└─ Shield (Sphere 메시 + 반투명 머티리얼, SphereCollider[Enemy], BossShield) — 처음엔 꺼짐
```
- **몸통 콜라이더**: CapsuleCollider 반지름 **0.8**, 높이 4 (프로토타입 `hitRadius`). 플레이어를 밀어내는 크기는 NavMeshAgent 반지름 1.2.
- **약점 콜라이더**는 몸통과 **따로** 둔다. 뼈의 자식이라 애니메이션을 따라 움직인다.
  - 반지름: 눈 0.35, 가슴 0.6 (월드 크기). 보스 스케일을 키웠다면 *SphereCollider.radius* = 0.35 ÷ 스케일.

### 8-2. 상태머신
```csharp
public enum BossState { Sleep, Wake, Chase, Telegraph, Attack, Weak, Summon, Roar, Dead }
public enum BossPattern { None, Blast, Fan }
enum BossEvent { None, Summon1, Phase2, Summon2 }

void Update()
{
    switch (state)
    {
        case BossState.Sleep:     break;
        case BossState.Wake:      UpdateWake();      break;
        case BossState.Chase:     UpdateChase();     break;
        case BossState.Telegraph: UpdateTelegraph(); break;
        case BossState.Attack:    UpdateAttack();    break;
        case BossState.Weak:      UpdateWeak();      break;
        case BossState.Summon:    UpdateSummon();    break;
        case BossState.Roar:      UpdateRoar();      break;
        case BossState.Dead:      break;             // 래그돌이 처리
    }
}

// 상태를 바꿀 때는 꼭 이 함수로: 시간 초기화 + 애니메이션 트리거 + 길찾기 멈춤/재개
void SetState(BossState next, string animTrigger = null)
{
    state = next;
    timer = 0f;
    agent.isStopped = next != BossState.Chase;      // 추격 중에만 움직임
    if (animTrigger != null) animator.SetTrigger(animTrigger);
    glow.Refresh(this);                              // 상태에 맞는 빛 색 (8-6절)
}
```

| 상태 | 하는 일 | 다음 |
|---|---|---|
| Sleep | 아무것도 안 함. 피해 무시 | `Wake()` (BossRoomTrigger) → Wake |
| Wake | 1.5초 일어남. 빛 0.15 → 1. 피해 무시 | `GoChase(간격 × 0.6)` |
| Chase | `agent.SetDestination(플레이어)`. 쿨타임 끝나면 `PickPattern()` | 장판 → Attack(Blast), 탄막 → Telegraph |
| Telegraph | 탄막 전에만. 멈춰서 회전 + 빛 강하게 + 떨림 (1초 / 0.7초) | Attack(Fan) + 1번째 탄막 |
| Attack (Blast) | 장판 깔기, 경고 시간 + 0.2초 기다림 | **Weak** |
| Attack (Fan) | 2페이즈면 0.5초 뒤 엇갈린 탄막 한 번 더, 마지막 발사 0.4초 뒤 | `GoChase(간격)` |
| Weak | 3초 멈춤. 약점 노랑 깜빡임, 약점 2배 | `GoChase(간격)` |
| Summon | 도깨비불 소환 + 보호막. 제자리. 장판만 2배 간격. 도깨비불 전멸 확인 | 보호막 깨짐 → **Weak** |
| Roar | 1초 포효 (Impulse, 번쩍임). `phase = 2` | `GoChase(간격 × 0.5)` |
| Dead | 래그돌, 보스 공격·도깨비불 정리, 출구 열기 | — |

**패턴 고르기 (3연속 금지)**
```csharp
BossPattern last1, last2;                          // 바로 전, 그 전
BossPattern PickPattern()
{
    BossPattern p = Random.value < 0.5f ? BossPattern.Blast : BossPattern.Fan;
    if (last1 == p && last2 == p) p = (p == BossPattern.Blast) ? BossPattern.Fan : BossPattern.Blast;
    last2 = last1; last1 = p;
    return p;
}
```

**기준선 (75% → 50% → 35%, 건너뛰지 않음)**
```csharp
bool summon1Done, summon2Done;
int phase = 1;

// 아직 안 지난 다음 기준선
BossEvent NextEvent(out float ratio)
{
    if (!summon1Done) { ratio = data.summonRatio1; return BossEvent.Summon1; }   // 0.75
    if (phase == 1)   { ratio = data.phase2Ratio;  return BossEvent.Phase2; }    // 0.5
    if (!summon2Done) { ratio = data.summonRatio2; return BossEvent.Summon2; }   // 0.35
    ratio = 0f; return BossEvent.None;
}

void StartEvent(BossEvent ev)
{
    if (ev == BossEvent.Phase2) { StartRoar(); return; }
    if (ev == BossEvent.Summon1) summon1Done = true; else summon2Done = true;
    StartSummon();
}

// 행동이 끝나면 부름: 이미 닿은 기준선이 있으면 그것부터, 아니면 추격
void GoChase(float cooldown)
{
    BossEvent ev = NextEvent(out float ratio);
    if (ev != BossEvent.None && health <= maxHealth * ratio) { StartEvent(ev); return; }
    attackCooldown = cooldown;
    SetState(BossState.Chase);
}
```

### 8-3. 피해 받기 (보호막 · 약점 · 기준선)
```csharp
// DamageInfo.cs — 모든 공격이 같이 쓰는 "맞은 정보"
public struct DamageInfo
{
    public int amount;
    public Vector3 point;        // 맞은 곳
    public Vector3 direction;    // 날아온 방향 (래그돌 힘, 약점 판정에 씀)
    public bool isFireball;      // 약점 2배는 파이어볼만
}
public interface IDamageable { void TakeDamage(DamageInfo info); }
```
```csharp
// BossController.TakeDamage
public void TakeDamage(DamageInfo info)
{
    if (state == BossState.Sleep || state == BossState.Wake || state == BossState.Dead) return;
    if (shield.IsActive) { shield.OnHit(info.point); return; }        // 보호막: 피해 없음

    float amount = info.amount;
    if (state == BossState.Weak && info.isFireball && HitsWeakPoint(info, out Vector3 wp))
    {
        amount *= data.weakDamageMult;                                // 2배
        PoolManager.Instance.weakSpark.Get(wp, Quaternion.identity);  // 노란 불꽃 크게
    }

    // 기준선 아래로는 한 번에 안 떨어짐
    BossEvent ev = NextEvent(out float ratio);
    float hp = health - amount;
    if (ev != BossEvent.None) hp = Mathf.Max(hp, maxHealth * ratio);
    health = Mathf.Max(0f, hp);
    flash.Play();                                                     // 0.1초 하얗게

    if (health <= 0f) { Die(info); return; }
    if (ev != BossEvent.None && health <= maxHealth * ratio && state != BossState.Roar) StartEvent(ev);
}
```

### 8-4. 약점 판정 — 별도 콜라이더 + Raycast
프로토타입과 같은 생각: **파이어볼이 날아온 직선이 약점을 지나가는가?** 파이어볼은 몸통 캡슐에 먼저 닿으므로, 그 직선을 연장해서 `WeakPoint` 레이어만 검사한다.
```csharp
[SerializeField] LayerMask weakPointMask;   // WeakPoint 레이어만

bool HitsWeakPoint(DamageInfo info, out Vector3 weakPos)
{
    weakPos = Vector3.zero;
    // 보스 등 뒤에서 날아온 것은 인정 안 함
    if (Vector3.Dot(info.direction, transform.forward) > 0f) return false;
    // 맞은 곳보다 1.5m 뒤에서 시작해 날아온 방향으로 4.5m 검사 (Raycast는 시작점이 콜라이더 안이면 못 찾음)
    Vector3 start = info.point - info.direction * 1.5f;
    if (Physics.Raycast(start, info.direction, out RaycastHit hit, 4.5f, weakPointMask, QueryTriggerInteraction.Collide))
    {
        weakPos = hit.collider.transform.position;
        return true;
    }
    return false;
}
```
- 약점 콜라이더는 **Is Trigger**라서 아무것도 밀지 않고, 파이어볼 `hitMask`에도 `WeakPoint`가 없어서 파이어볼이 거기서 멈추지 않는다.
- 약점이 빛나지 않을 때(Weak 상태가 아닐 때)는 검사 자체를 안 한다 → 평소 데미지.
- 범위 폭발은 `isFireball = false` → 항상 평소 데미지.

### 8-5. 보호막 (`BossShield.cs`)
- 자식 Sphere: 반지름 2.6 (Scale 5.2), 중심 높이 2
- 머티리얼: URP/Unlit, *Surface Type* = Transparent, *Blending* = **Additive**, 색 `#BFE6FF` 알파 약 0.2
- **SphereCollider (Enemy 레이어)**: 보호막이 켜져 있는 동안만 `enabled`
  - 파이어볼이 이 콜라이더에 먼저 닿아 **표면에서 터진다**.
  - CharacterController가 이 콜라이더에 막혀서 플레이어가 **보호막 크기만큼 밀려난다**.
```csharp
public class BossShield : MonoBehaviour, IDamageable
{
    [SerializeField] Renderer rend;
    [SerializeField] Collider col;
    [SerializeField] SimplePool breakEffect;
    public bool IsActive { get; private set; }
    float hitGlow, t;

    public void Show() { IsActive = true;  rend.enabled = col.enabled = true; hitGlow = 0.4f; }
    public void Break()                                     // 도깨비불을 다 잡았을 때
    {
        IsActive = false; rend.enabled = col.enabled = false;
        breakEffect.Get(transform.position, Quaternion.identity);
    }
    public void Hide() { IsActive = false; rend.enabled = col.enabled = false; }

    // 파이어볼이 보호막에 맞으면 여기로 옴 → 피해 없음, 잠깐 밝아짐
    public void TakeDamage(DamageInfo info) => OnHit(info.point);
    public void OnHit(Vector3 p) { hitGlow = 0.3f; }

    void Update()
    {
        if (!IsActive) return;
        t += Time.deltaTime;
        hitGlow = Mathf.Max(0f, hitGlow - Time.deltaTime * 2f);
        float w = 1f + 0.02f * Mathf.Sin(t * 3f);                     // 은은한 일렁임
        transform.localScale = new Vector3(5.2f * w, 5.2f * (2f - w), 5.2f * w);
        Color c = rend.material.color;
        c.a = 0.18f + 0.06f * Mathf.Sin(t * 5f) + hitGlow;
        rend.material.color = c;
    }
}
```

### 8-6. 약점 빛 — Emission을 코드로 (스킬 37)
- 눈·핵 머티리얼: URP/Lit, **Emission 체크**, 색 아무거나 (코드가 덮어씀).
- 보스는 한 마리라 `renderer.material`(복사본)을 바꿔도 된다. 몬스터처럼 여러 마리가 같은 머티리얼을 쓰면 **MaterialPropertyBlock**을 쓴다.
```csharp
// BossGlow.cs — 눈 2개 + 핵의 빛과 보스 조명을 한곳에서 관리
using UnityEngine;

public class BossGlow : MonoBehaviour
{
    [SerializeField] Renderer[] glowParts;      // EyeL, EyeR, Core
    [SerializeField] Light bossLight;
    [SerializeField] BossData data;             // 색: glow1, glow2, weak (HDR 아닌 일반 색)
    Color baseColor;
    float level = 1f;                            // 0 = 꺼짐, 1 = 평소, 2 이상 = 강하게

    void Awake()
    {
        foreach (var r in glowParts) r.material.EnableKeyword("_EMISSION");   // Emission 켜기
    }

    public void Refresh(BossController b)        // 상태가 바뀔 때마다 부름
    {
        baseColor = b.State == BossState.Weak ? data.weakColor
                  : b.Phase == 2            ? data.phase2Color
                  :                            data.phase1Color;
    }

    public void SetLevel(float v) => level = v;  // 예고·포효 때 올리고, 죽을 때 0으로

    void Update()
    {
        float lv = level;
        // 약점 노출 중: 빠르게 강하게 깜빡임 (프로토타입: 2 + 0.8 × sin(t × 25))
        if (baseColor == data.weakColor) lv = 2f + 0.8f * Mathf.Sin(Time.time * 25f);
        Color emission = baseColor * Mathf.Max(0.12f, lv) * 2f;   // ×2: HDR로 Bloom이 잘 먹게
        foreach (var r in glowParts) r.material.SetColor("_EmissionColor", emission);
        bossLight.color = baseColor;
        bossLight.intensity = 2f * lv;           // URP 단위라 값은 눈으로 맞춘다
    }
}
```
- 확인 방법: 플레이 중 "지금 약점 노출"(8-9절 디버그 키)을 누르면 노랗게 깜빡여야 한다.

### 8-7. 장판 경고 — Decal Projector (`FloorBlast.cs`)
1. 2-2절에서 Renderer Feature **Decal**을 추가했는지 확인
2. 원 텍스처 2장: `circle_fill.png` (꽉 찬 원), `circle_ring.png` (테두리만). 10장의 "Claude Code로 만들 것"에 포함.
3. 머티리얼 2개: Create → Material → Shader = **Shader Graphs/Decal** → Base Map에 텍스처, 색 빨강 `#FF2A1A`
4. 프리팹 `FloorBlast`
   ```
   FloorBlast (FloorBlast.cs, PooledObject)
   ├─ Ring  (URP Decal Projector: 링 머티리얼, Size 5 × 5 × 2, X축 90° 회전해서 아래를 비춤)
   └─ Fill  (URP Decal Projector: 꽉 찬 원 머티리얼, 처음 Size 0.01)
   ```
```csharp
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class FloorBlast : MonoBehaviour
{
    [SerializeField] DecalProjector ring, fill;
    float radius, warn, timer;
    int damage;
    bool exploded;
    BlastGroup group;                      // 같은 번에 깔린 원들이 함께 쓰는 "이미 맞았나"

    public class BlastGroup { public bool hit; }

    public void Init(float radius, float warnTime, int damage, BlastGroup group)
    {
        this.radius = radius; warn = warnTime; this.damage = damage; this.group = group;
        timer = 0f; exploded = false;
        ring.size = new Vector3(radius * 2f, radius * 2f, 2f);
        ring.fadeFactor = fill.fadeFactor = 1f;
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (!exploded)
        {
            float k = Mathf.Min(1f, timer / warn);                       // 0 → 1 차오름
            fill.size = new Vector3(radius * 2f * k, radius * 2f * k, 2f);
            if (k >= 1f) Explode();
            return;
        }
        float f = 1f - (timer - warn) / 0.3f;                           // 0.3초 동안 사라짐
        ring.fadeFactor = fill.fadeFactor = Mathf.Max(0f, f);
        if (f <= 0f) GetComponent<PooledObject>().Release();
    }

    void Explode()
    {
        exploded = true;
        // 맞음 판정: 물리 충돌 대신 수평 거리 (점프로 못 피함)
        Vector3 p = PlayerHealth.Instance.transform.position;
        float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(transform.position.x, transform.position.z));
        if (!group.hit && d <= radius)
        {
            group.hit = true;                                           // 겹친 다른 원에는 안 맞음
            PlayerHealth.Instance.TakeDamage(new DamageInfo { amount = damage, point = p, direction = Vector3.up });
        }
        PoolManager.Instance.bigExplosion.Get(transform.position, Quaternion.identity);
    }
}
```
**장판 깔기** (BossController 안)
```csharp
float CastFloorBlast()
{
    int count = phase == 2 ? data.blastCount2 : data.blastCount;
    float warn = phase == 2 ? data.blastWarn2 : data.blastWarn;
    var group = new FloorBlast.BlastGroup();
    var spots = new List<Vector3> { Flat(player.position) };           // 1개는 플레이어 발밑
    for (int i = 1; i < count; i++) spots.Add(RandomSpot(spots));
    foreach (var s in spots)
        PoolManager.Instance.floorBlast.Get(s, Quaternion.identity)
            .GetComponent<FloorBlast>().Init(data.blastRadius, warn, data.blastDamage, group);
    return warn;
}

// 플레이어 주변 6m 안, 방 안, 다른 원과 2m 이상. 30번 시도
Vector3 RandomSpot(List<Vector3> spots)
{
    Vector3 found = Flat(player.position);
    for (int t = 0; t < 30; t++)
    {
        Vector2 r = Random.insideUnitCircle * data.blastRandomRange;
        Vector3 p = Flat(player.position) + new Vector3(r.x, 0f, r.y);
        if (Vector3.Distance(p, Flat(room4Center.position)) > room4Radius - 1f) continue;   // 방 밖
        found = p;
        bool farEnough = true;
        foreach (var s in spots) if (Vector3.Distance(s, p) < data.blastMinGap) farEnough = false;
        if (farEnough) break;
    }
    return found;
}
static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0.05f, v.z);
```
> Decal이 어렵거나 안 보이면 대안: 납작한 Quad 두 장(링, 꽉 찬 원)에 반투명 Unlit 머티리얼을 바닥 바로 위(y 0.05)에 눕히고 `localScale`로 차오르게 한다. 평평한 바닥에서는 똑같이 보인다.

### 8-8. 탄막·소환
```csharp
// 탄막: shiftHalf = true면 마법구 사이 틈 위치로 반 칸 옮겨서
void FireFan(bool shiftHalf)
{
    int count = phase == 2 ? data.fanCount2 : data.fanCount;
    Vector3 origin = transform.position + Vector3.up * 2.8f + transform.forward * 1f;
    Vector3 baseDir = (player.ChestPosition - origin).normalized;
    float spread = data.fanSpreadDeg;
    float step = count == 1 ? 0f : spread / (count - 1);
    for (int i = 0; i < count; i++)
    {
        float ang = (count == 1 ? 0f : -spread / 2f + step * i) + (shiftHalf ? step / 2f : 0f);
        Vector3 dir = Quaternion.AngleAxis(ang, Vector3.up) * baseDir;     // 좌우로 퍼뜨림
        PoolManager.Instance.bossOrb.Get(origin, Quaternion.LookRotation(dir))
            .GetComponent<Projectile>().Launch(dir, data.fanSpeed, data.fanDamage, data.fanRange);
    }
}

// 소환: 보스 주변 3m, 높이 4. 처음부터 Chase
readonly List<FlyingEnemy> summons = new();
void StartSummon()
{
    int count = phase == 2 ? data.summonCount2 : data.summonCount;
    summons.Clear();
    for (int i = 0; i < count; i++)
    {
        float a = i * Mathf.PI * 2f / count;
        Vector3 p = transform.position + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * data.summonDistance;
        p.y = data.summonHeight;
        var w = PoolManager.Instance.wisp.Get(p, Quaternion.identity).GetComponent<FlyingEnemy>();
        w.ResetForSummon();                    // 체력 가득, summoned = true, state = Chase
        summons.Add(w);
    }
    shield.Show();
    shieldBlastTimer = AttackInterval * data.shieldBlastIntervalMult;   // 첫 장판까지
    SetState(BossState.Summon, "Summon");
}

void UpdateSummon()
{
    timer += Time.deltaTime;
    FacePlayer(1.5f);                          // 제자리에서 몸만 돌림
    shieldBlastTimer -= Time.deltaTime;
    if (shieldBlastTimer <= 0f)
    {
        float warn = CastFloorBlast();         // 장판만. 끝나도 약점 노출 없음
        animator.SetTrigger("Blast");
        shieldBlastTimer = warn + AttackInterval * data.shieldBlastIntervalMult;
    }
    if (summons.TrueForAll(s => !s.IsAlive))   // 도깨비불 전멸
    {
        shield.Break();
        SetState(BossState.Weak, "Weak");
    }
}
```
- `FlyingEnemy`는 `summoned`일 때 **방 4 원 안**으로 목표를 제한한다 (프로토타입 `flyToward`).
- 소환된 도깨비불은 `Room1Manager`의 "남은 몬스터"·열쇠 판단에 넣지 않는다.

### 8-9. 테스트용 키 (에디터·개발 빌드에서만)
프로토타입 조절 패널의 버튼을 키로 옮긴다 **(제안)**: F1 지금 소환 시작, F2 지금 약점 노출, F3 보스 체력 50%로(75% 소환은 건너뜀), F4 보스 다시 소환. 모두 `#if UNITY_EDITOR || DEVELOPMENT_BUILD` 안에 둔다.

### 8-10. 죽음
```csharp
void Die(DamageInfo info)
{
    SetState(BossState.Dead);
    shield.Hide();
    PoolManager.Instance.bossOrb.ReleaseAll();      // 남은 보스 탄막 지우기
    PoolManager.Instance.floorBlast.ReleaseAll();   // 남은 장판 지우기
    foreach (var s in summons) if (s.IsAlive) s.Kill();   // 남은 도깨비불도 함께 (떨어지는 연출)
    glow.SetLevel(0f);                               // 빛 끄기 (서서히 끄려면 코루틴)
    ragdoll.Activate(info.point, info.direction, 30f);
    GameManager.Instance.OnBossDefeated();          // 출구 열기, 보스 체력바 숨기기
}
```

---

## 9. 스크립트별 옮기는 법 (보스 외)

### 9-1. PlayerController (이동, 점프, 순간이동) — 스킬 12·13
**붙일 컴포넌트**: CharacterController (Height 1.8, Radius 0.4, Center y 0.9), `PlayerController.cs`

**입력 (Input System)**
1. 템플릿의 `Assets/InputSystem_Actions.inputactions`를 더블클릭. Player 맵에 Move, Look, Attack, Jump 등이 있다.
2. **추가할 액션** (Action 목록의 + → 이름 → 오른쪽 Binding의 Path에서 키 선택)
   - `Teleport`: Left Shift. 템플릿 `Sprint`도 Shift를 쓰니 Sprint 액션을 지운다.
   - `AreaBlast`: Right Button (Mouse)
   - `GotoStart`: 1
   - `Restart`: R, `GotoBoss`: 4 (코드에서 개발용으로만 처리)
3. `.inputactions` 파일 인스펙터 → **Generate C# Class** 체크 → Apply. 코드에서 `actions.Player.Jump`처럼 쓴다.

**이동 (카메라 기준)**
```csharp
Vector3 forward = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;
Vector3 right   = Vector3.ProjectOnPlane(cam.right,   Vector3.up).normalized;
Vector2 input   = actions.Player.Move.ReadValue<Vector2>();
Vector3 move    = (forward * input.y + right * input.x).normalized * data.moveSpeed;
HorizontalVelocity = move;                                         // PlayerAnimator가 읽음

if (controller.isGrounded && velocityY < 0) velocityY = -2f;        // 땅에 붙여두기
if (controller.isGrounded && actions.Player.Jump.WasPressedThisFrame())
{
    velocityY = Mathf.Sqrt(2f * data.gravity * data.jumpHeight);
    animator.SetTrigger("Jump");
}
velocityY -= data.gravity * Time.deltaTime;
controller.Move((move + Vector3.up * velocityY) * Time.deltaTime);
IsGrounded = controller.isGrounded;

transform.rotation = Quaternion.LookRotation(forward);              // 몸은 카메라 수평 방향
```

**순간이동**: 벽(Environment)만 검사하는 캡슐 캐스트 → 몬스터는 통과
```csharp
Vector3 p1 = transform.position + Vector3.up * radius;
Vector3 p2 = transform.position + Vector3.up * (height - radius);
float dist = data.teleportDistance;
if (Physics.CapsuleCast(p1, p2, radius - 0.02f, dir, out RaycastHit hit, dist, environmentMask))
    dist = Mathf.Max(0f, hit.distance - 0.05f);                     // 벽 바로 앞에서 멈춤
controller.enabled = false;                                         // 켜진 채로는 위치를 직접 못 바꿈
transform.position += dir * dist;
controller.enabled = true;
```
- 빛 효과는 출발·도착 자리에서 `PoolManager.Instance.teleportFlash.Get(...)`.

### 9-2. 카메라 — Cinemachine (본 방식) + 직접 구현 (비교용)

#### 본 방식: Cinemachine
1. 플레이어 안에 빈 오브젝트 **`CameraTarget`** (y = 1.6, 머리 높이)
2. Hierarchy 우클릭 → Cinemachine → **Cinemachine Camera**
   - Main Camera에 Cinemachine Brain이 자동으로 붙는다.
   - *Tracking Target* = `CameraTarget`, *Position Control* = **Third Person Follow**, *Rotation Control* = 없음
   - Lens → Field of View = 70
3. **Third Person Follow** 값

   | 항목 | 값 |
   |---|---|
   | Shoulder Offset | (0.6, 0, 0) |
   | Vertical Arm Length | 0 |
   | Camera Side | 1 (오른쪽) |
   | Camera Distance | 3.5 |
   | Damping | (0.1, 0.1, 0.1) → "살짝만 부드럽게" |
   | **Avoid Obstacles** | Enabled 체크, Collision Filter = `Environment`, Camera Radius = 0.2 |

4. `PlayerLook.cs`: 마우스로 `CameraTarget`을 회전
   ```csharp
   Vector2 look = actions.Player.Look.ReadValue<Vector2>();   // 이번 프레임 마우스 이동량(픽셀)
   yaw   += look.x * sensitivityDegPerPixel;                  // 약 0.14
   pitch -= look.y * sensitivityDegPerPixel;
   pitch  = Mathf.Clamp(pitch, -70f, 60f);                    // Unity는 아래가 +: 위 70°, 아래 60°
   cameraTarget.rotation = Quaternion.Euler(pitch, yaw, 0f);  // 몸과 따로, 월드 기준으로 넣기
   ```
5. **흔들림**: Cinemachine Camera → *Add Extension* → **Cinemachine Impulse Listener**. 플레이어에 **Cinemachine Impulse Source** → 맞을 때 `impulseSource.GenerateImpulse()`.
6. **가까우면 반투명** (이건 직접 짠다): 카메라~머리 거리 < 1.3이면 플레이어 Renderer들을 반투명 머티리얼로 바꾸거나 알파를 낮춘다.
7. **마우스 잠금**: `Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;`

#### 비교용: 직접 구현 (프로토타입 `ThirdPersonCamera` 방식)
Cinemachine을 끄고 Main Camera에 이 스크립트를 붙이면 같은 동작이 된다. 발표에서 "Cinemachine이 대신 해 준 일"을 설명할 때 쓴다.
```csharp
// ThirdPersonCameraManual.cs — 비교용. 실제 게임에서는 쓰지 않음
void LateUpdate()
{
    // 1) 부드럽게 따라가기
    followPos = Vector3.Lerp(followPos, player.position, 1f - Mathf.Exp(-20f * Time.deltaTime));
    Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
    Vector3 head = followPos + Vector3.up * 1.6f;
    Vector3 desired = head + rot * new Vector3(0.6f, 0f, -3.5f);    // 오른쪽 어깨 뒤

    // 2) 벽 당기기: 머리 → 원하는 위치로 SphereCast, 막히면 앞으로
    Vector3 dir = (desired - head).normalized;
    float dist = Vector3.Distance(head, desired);
    if (Physics.SphereCast(head, 0.2f, dir, out RaycastHit hit, dist, environmentMask))
        dist = Mathf.Max(0.1f, hit.distance);
    transform.position = head + dir * dist;
    transform.rotation = rot;

    // 3) 흔들림: 남은 시간만큼 위치를 무작위로
    if (shakeTimer > 0f)
    {
        shakeTimer -= Time.deltaTime;
        transform.position += Random.insideUnitSphere * 0.15f * (shakeTimer / 0.25f);
    }

    // 4) 가까우면 반투명
    playerFader.SetFaded(dist < 1.3f);
}
```

| | Cinemachine (본 방식) | 직접 구현 |
|---|---|---|
| 만드는 시간 | 짧다. 인스펙터 값만 넣으면 됨 | 길다. 코드 40~60줄 |
| 벽 충돌 품질 | 좋다 (부드럽게 당기고 풀림, 감쇠 조절 가능) | 단순. 갑자기 당겨지는 느낌을 직접 다듬어야 함 |
| 흔들림 | Impulse: 모양·감쇠를 그래프로 조절 | 무작위 흔들기 정도 |
| 이해·설명 | 내부가 안 보여서 "켜기만 한 것"으로 보임 | 한 줄씩 설명할 수 있음 |
| 평가 | **스킬 21·23 점수로 인정 안 됨** → 증빙표에서 "사용 안 함" | 21·23으로 낼 수 있음 |
| 결정 | ✅ **이 게임은 Cinemachine 사용** | 비교 자료로만 |

### 9-3. PlayerAttack (3D 조준, 범위 폭발) — 스킬 17·18
파이어볼 휘두르기·예약은 5-7절.

**조준점과 발사**
```csharp
Vector3 ComputeAimPoint()
{
    Ray ray = mainCam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));     // 화면 정중앙
    float skip = Vector3.Dot(head.position - ray.origin, ray.direction);    // 카메라~플레이어 사이 무시
    ray.origin += ray.direction * Mathf.Max(0f, skip);
    return Physics.Raycast(ray, out RaycastHit hit, 50f, environmentMask | enemyMask)
        ? hit.point : ray.origin + ray.direction * 50f;
}

void FireFireball()
{
    Vector3 origin = staffTip.position;
    if (Physics.CheckSphere(origin, 0.05f, environmentMask)) origin = chest.position;   // 지팡이가 벽 속이면
    Vector3 dir = (ComputeAimPoint() - origin).normalized;
    PoolManager.Instance.fireball.Get(origin, Quaternion.LookRotation(dir))
        .GetComponent<Projectile>().Launch(dir, fireData.speed, fireData.damage, fireData.range);
}
```

**범위 폭발**
- `AreaBlast.WasPressedThisFrame()` → 조준 시작, 누르는 동안 원 위치 갱신 (Decal 또는 납작한 원). 쿨타임 중이면 회색.
- `AreaBlast.WasReleasedThisFrame()` → 쿨타임이 끝났으면 폭발
  ```csharp
  Collider[] hits = Physics.OverlapCapsule(center, center + Vector3.up * 4f, aoeData.radius, enemyMask);
  var done = new HashSet<IDamageable>();                 // 같은 적의 콜라이더가 여러 개여도 한 번만
  foreach (var c in hits)
  {
      var d = c.GetComponentInParent<IDamageable>();
      if (d == null || !done.Add(d)) continue;
      Vector3 dir = (c.transform.position - center).normalized;
      d.TakeDamage(new DamageInfo { amount = aoeData.damage, point = c.transform.position, direction = dir, isFireball = false });
  }
  ```

### 9-4. Projectile (모든 마법구 공용, 풀 사용) — 스킬 17
프리팹 하나에 값만 다르게: Fireball / EnemyOrb / BossOrb. 모두 `PooledObject`를 붙인다.
```csharp
public void Launch(Vector3 dir, float speed, int damage, float range)
{ direction = dir; this.speed = speed; this.damage = damage; this.range = range; }

void OnEnable() { traveled = 0f; if (trail) trail.Clear(); }

void Update()
{
    float step = speed * Time.deltaTime;
    if (Physics.SphereCast(transform.position, hitRadius, direction, out RaycastHit hit, step, hitMask))
    {
        hit.collider.GetComponentInParent<IDamageable>()?.TakeDamage(new DamageInfo {
            amount = damage, point = hit.point, direction = direction, isFireball = isPlayerFireball });
        explosionPool.Get(hit.point, Quaternion.identity);
        GetComponent<PooledObject>().Release();          // Destroy 대신
        return;
    }
    transform.position += direction * step;
    traveled += step;
    if (traveled >= range) GetComponent<PooledObject>().Release();
}
```
- **hitMask**: 파이어볼 = Environment + Enemy, 적 마법구 = Environment + Player
- 효과: 구에 Emission 머티리얼 + 자식 Trail Renderer 또는 Particle System. **주황 = 내 공격, 보라 = 적 공격**.

### 9-5. EnemyBase / GroundEnemy — 스킬 27·28
```csharp
public enum EnemyState { Idle, Chase, Attack, Dead }
```
- 체력, `TakeDamage`(맞으면 Idle → Chase), 하얀 번쩍임 0.1초 (**MaterialPropertyBlock**으로 `_EmissionColor` 잠깐 흰색), 머리 위 체력바 (World Space Canvas + Image Filled)
- 시야 검사 `CanSeePlayer()`: 눈 → 플레이어 머리·가슴으로 `Physics.Linecast(..., environmentMask)`, 둘 중 하나라도 안 막히면 보임
- **GroundEnemy + NavMeshAgent** (speed 3, radius 0.4, height 1.8)
  - 추격: 12m보다 멀면 `SetDestination(플레이어)`, 7m보다 가까우면 반대쪽으로
  - 공격(7~12m): `agent.updateRotation = false`, 몸은 직접 플레이어를 향하고, 옆으로 `agent.Move(side * speed * 0.5f * Time.deltaTime)`
  - 범위에서 0.5m 이상 벗어나면 다시 추격
  - 발사는 **Animation Event `FireOrb`** (모델 교체 전에는 타이머로)
  - 안 보이면 `timer = Mathf.Min(timer, interval - 0.5f)`
- **죽음**: `RagdollController.Activate(...)` → 3초 뒤 `Destroy` (방 1 몬스터는 수가 적어 풀링하지 않음)

### 9-6. FlyingEnemy (방 1 + 보스 소환)
- NavMesh 없이 직접 이동: 목표 = 플레이어 + (cos, sin) × 8, 각도는 매 프레임 `속도/반지름`만큼 증가, `Vector3.MoveTowards`
- 높이: `mid + amp * Mathf.Sin(t * 1.2f)`. 방 1은 최대 4.55, 방 4는 천장이 높아 그대로 3~5
- 벽·기둥: 이동 전에 `Physics.SphereCast(..., environmentMask)`로 막혔는지 확인
- `summoned`면 목표를 **방 4 원 안**(반지름 15 - 1.5)으로 제한
- 빛: Emission 구 + 입자 꼬리(Simulation Space = **World**). Point Light는 **한 개만** 두고 살아 있는 첫 번째 도깨비불을 따라가게 하는 방식도 가능 (프로토타입). URP Forward+면 도깨비불마다 하나씩 달아도 된다 **(제안)**.
- 죽음: 래그돌 없음. 빛이 꺼지며 떨어지고 1초 뒤 사라짐 (소환된 것은 풀로 `Release`).

### 9-7. 보스 이동 값
- NavMeshAgent: speed 2, radius 1.2, height 4, *Stopping Distance* = 1.2 + 0.4 + 0.4
- 몸통 CapsuleCollider: 반지름 0.8, 높이 4 (파이어볼 맞는 판정)
- 보스는 입구·출구로 못 나간다: 문에 *NavMesh Obstacle (Carve)*

### 9-8. KeyAndDoor (방 1)
- `Room1Manager`가 방 1 몬스터 목록을 들고 있다가 모두 죽으면 열쇠 프리팹을 켠다.
- **KeyPickup**: Sphere Collider (Is Trigger, 반지름 1.2) → `OnTriggerEnter`로 플레이어면 획득
- **Door**: BoxCollider + `Door.cs`. 열쇠를 가진 플레이어가 3m 안이면 코루틴으로 위로 (속도 1.5)
- 회전·둥둥은 `transform.Rotate`와 `Mathf.Sin`. 노란 Point Light.

### 9-9. TorchFlicker — 스킬 36
```csharp
float n = 0.5f*Mathf.Sin(t*13+p0) + 0.3f*Mathf.Sin(t*7.3f+p1) + 0.2f*Mathf.Sin(t*23+p2);
light.intensity = baseIntensity * (1 + 0.25f * n);
```
- 동적 조명으로 증빙할 것: 횃불 깜빡임, 보스 빛 색 변화(8-6절), 도깨비불 조명, 폭발 순간 조명(`lightPulse`).

### 9-10. 방 4 — 네모 30×30으로 변경 (2026-11-26)
KayKit에 둥근 벽이 없어서 **보스방을 네모(30×30, 6×6칸)**로 바꿨다. 방 1과 같은 방법(타일 + 보이지 않는 충돌 큐브)으로 만든다.
- 천장 높이 8: 벽 조각(5m) 위에 한 줄 더 쌓거나, 위쪽은 어두운 큐브로 막는다.
- 기둥 4개는 대각선 방향 그대로 (중심에서 9m → 약 (±6.4, ±6.4)).
- 장판 "방 밖으로 안 나감", 도깨비불 "방 안으로 제한"은 원 대신 **네모 범위**(가운데 ±14)로 검사한다.
- 아래 원형 벽 코드는 참고용으로만 남긴다.

(참고용) 둥근 벽 만들기 — **벽 조각(Cube)을 원 모양으로** 배치
```csharp
// RoundWallBuilder.cs — 컴포넌트 이름 옆 ⋮ 메뉴에서 "Build Round Wall" 한 번 실행
[ContextMenu("Build Round Wall")]
void Build()
{
    int segments = 40;
    for (int i = 0; i < segments; i++)
    {
        float a = i * Mathf.PI * 2f / segments;
        Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));     // a=0이 +Z(입구)
        if (Mathf.Abs(dir.x) * radius < doorWidth / 2f + 0.5f) continue; // 입구·출구 자리 비움
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.SetParent(transform);
        wall.transform.localPosition = dir * (radius + 0.5f) + Vector3.up * height / 2f;
        wall.transform.localRotation = Quaternion.LookRotation(dir);
        wall.transform.localScale = new Vector3(2f * Mathf.PI * radius / segments + 0.3f, height, 1f);
        wall.layer = LayerMask.NameToLayer("Environment");
    }
}
```
- 입구·출구 위쪽(문 높이 3 ~ 천장 8)은 Cube로 막는다.
- 다 만든 뒤 **NavMeshSurface → Bake**.

### 9-11. GameManager (게임 흐름) — 죽으면 방 1부터
```csharp
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public enum GameState { Playing, GameOver, Escaped }
    public GameState State { get; private set; } = GameState.Playing;
    public int CurrentRoom { get; set; } = 1;

    static int startRoom = 1;               // static: 씬을 다시 불러와도 남음
    [SerializeField] Transform room4Spawn;   // 보스방 입구 앞 빈 오브젝트
    float endTime;

    void Awake() => Instance = this;

    void Start()
    {
        if (startRoom == 4) { PlayerController.Instance.Teleport(room4Spawn.position); CurrentRoom = 4; }
        startRoom = 1;                       // 다음 재시작 기본값은 언제나 방 1
    }

    void Update()
    {
        var a = InputHub.Actions.Player;
        if (a.GotoStart.WasPressedThisFrame()) GotoStart();
        // 게임 오버·탈출 화면: 클릭 = 처음부터 (0.5초 뒤부터)
        if (State != GameState.Playing && a.Attack.WasPressedThisFrame() && Time.unscaledTime - endTime > 0.5f)
            GotoStart();

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 개발용 키: 정식 빌드에서는 코드 자체가 빠짐
        if (a.Restart.WasPressedThisFrame()) { startRoom = CurrentRoom; Reload(); }   // R: 이 방 처음부터
        if (a.GotoBoss.WasPressedThisFrame()) { startRoom = 4; Reload(); }           // 4: 보스방, 체력 가득
#endif
    }

    public void GameOver()
    {
        State = GameState.GameOver; endTime = Time.unscaledTime;
        HUD.Instance.ShowGameOver();         // 크게 "1 또는 클릭: 처음부터", 개발 빌드면 작게 R 안내
    }
    public void Escape() { State = GameState.Escaped; endTime = Time.unscaledTime; HUD.Instance.ShowEscaped(); }

    public void GotoStart() { startRoom = 1; Reload(); }   // 죽으면 언제나 방 1부터
    void Reload() { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
}
```
- 씬을 다시 불러오면 체력은 원래 가득이다. 4번 키 = 체력 가득은 자동으로 지켜진다.
- **BossRoomTrigger**: 방 4 입구 안쪽 3m의 Box Collider (Is Trigger). 플레이어가 들어오면 입구 문 닫기 → `boss.Wake()` → `CurrentRoom = 4`. **체력은 건드리지 않는다.**
- **탈출**: 출구 뒤 복도의 트리거 → `Escape()`.
- **일시정지**: 커서 잠금이 풀리면 `Time.timeScale = 0`, 화면 클릭 → 다시 잠그고 `1`.
- `HUD`의 R 안내 문구도 `#if UNITY_EDITOR || DEVELOPMENT_BUILD`일 때만 보이게 한다.

### 9-12. HUD (UGUI) — 스킬 41
| 위치 | 내용 | 만드는 법 |
|---|---|---|
| 정중앙 | 조준점 `+` | Text 또는 작은 Image |
| 왼쪽 아래 | 체력바 | Image (Type = Filled, Horizontal) → `fillAmount = hp / max` |
| 아래 가운데 | 쿨타임 3개 | Image (Filled, Vertical) → `fillAmount = 남은시간 / 쿨타임` + 숫자 |
| 오른쪽 위 | 남은 몬스터 / 열쇠, 방 4에서는 "방 4 — 보스" | Text 2줄 (소환된 도깨비불은 세지 않음) |
| 위 가운데 | 보스 이름 + 큰 체력바 | 깨어날 때 켬. 색: 평소 빨강, **2페이즈 초록, 보호막 중 하늘색** |
| 전체 | 맞으면 가장자리 빨갛게 | 가장자리가 빨간 Image의 알파를 0.35초 동안 1 → 0 |
| 가운데 | 게임 오버 / 탈출 성공 / 일시정지 | Panel + Text. 게임 오버: 크게 "1 또는 클릭: 처음부터", 작게 "R: (테스트) 이 방 처음부터" |

### 9-13. 효과 (Particle System) — 스킬 38
| 효과 | 색 | 쓰는 때 |
|---|---|---|
| 작은 폭발 | 주황 / 보라 | 마법구가 맞음 |
| 범위 폭발 | 주황 | 우클릭 떼기 |
| 장판 폭발 | 빨강 + 보라 불꽃 | FloorBlast |
| 약점 불꽃 | 노랑, 크게 | 약점 2배 |
| 보호막 깨짐 | 하얀 푸른빛 | 도깨비불 전멸 |
| 소환 빛 | 청록 | 도깨비불 등장 |
| 순간이동 빛 | 하늘색 | 출발·도착 |
| 뼛가루 | 뼈 색 | 해골이 사라질 때 |

- 모두 *Stop Action* = **Callback** + 풀 (7-3절).
- 증빙: 색·개수를 **코드에서** 바꾸는 부분을 하나 이상 만든다 (예: `var main = ps.main; main.startColor = 색;`로 같은 프리팹을 주황/보라로 재사용).
- **안개**: Window → Rendering → Lighting → Environment → Fog (Linear, 20 ~ 70, 거의 검정)

---

## 10. 에셋 교체 계획

### 10-1. 받아야 할 것 (새 PC)
| 에셋 | 상태 | 쓰는 곳 |
|---|---|---|
| KayKit Adventurers 2.0 FREE | 다시 받기 | 플레이어 Mage, 지팡이 |
| KayKit Skeletons 1.1 FREE | 다시 받기 | 지상 몬스터 Skeleton_Mage, 보스 Skeleton_Warrior |
| KayKit Character Animations | 받기 | 옆걸음·뒷걸음·공격이 있는지 확인 (5-3절) |
| Mixamo 애니메이션 | 필요하면 | 위 팩에 없는 동작, 보스 동작 |
| **KayKit Dungeon** | **아직 안 받음** | 바닥, 벽, 기둥, 문, 횃불 |

**KayKit Dungeon으로 바꾸는 법**
1. 받은 뒤 타일 하나의 크기를 먼저 잰다 (씬에 놓고 Scale 1에서 길이 확인).
2. 방 1(20 × 30)이 타일 크기로 나누어떨어지지 않으면 **방 크기를 타일에 맞춰 조금 바꾸는 것**과 **타일 크기를 바꾸는 것** 중 하나를 고른다 → 그때 다시 묻기.
3. 바닥·벽은 타일을 붙이고, **콜라이더는 큰 Box Collider 몇 개로 따로** 둔다 (타일마다 콜라이더를 두면 이음새에 걸린다).
4. 방 4의 둥근 벽: KayKit에 둥근 벽이 없으면 9-10절의 40조각 벽에 KayKit 벽 머티리얼만 입힌다.
5. 교체가 끝나면 NavMesh 다시 Bake.

### 10-2. Claude Code로 따로 만들 모델
KayKit에 없는 것은 Claude Code가 **.obj + .mtl** 파일로 만든다 (요청하면 그때 만든다).

| 모델 | 모양 | 색 |
|---|---|---|
| 도깨비불 | 둥근 불꽃 (구 + 위로 뾰족한 꼬리) | 청록 |
| 열쇠 | 고리 + 막대 + 이빨 2개 | 노랑·금색 |
| 파이어볼 | 불꽃 모양 구 | 주황 |
| 적 투사체 | 가시가 있는 구 | 보라 |
| 보스 보호막 | 낮은 다각형 구 (면이 보이게) | 하얀 푸른빛 |
| 장판 원 텍스처 | `circle_fill.png`, `circle_ring.png` (투명 배경 PNG) | 흰색 (색은 머티리얼에서) |

**만드는 규칙** (Claude Code에 이대로 부탁한다)
- **1 unit = 1m**, **Y가 위**, **앞이 +Z**
- **KayKit 색상표 텍스처로 UV 매핑**: KayKit 텍스처(예: `mage_texture.png`)는 작은 색 칸이 모인 한 장짜리 그림이다. 각 면의 UV를 원하는 색 칸 한가운데로 보내면, KayKit 모델과 **같은 그림체**가 된다.
  - 만들기 전에 Claude Code에게 텍스처 파일을 보여 주고 "어느 칸이 어떤 색인지"부터 확인시킨다.
- 빛나는 것(도깨비불, 파이어볼, 적 투사체)은 Unity에서 Emission을 켠다.

**Unity로 가져오기**
1. `.obj`, `.mtl`, 텍스처를 같은 폴더(`Assets/Models/Custom/`)에 넣는다.
2. 모델 Import Settings → *Materials* → **Extract Materials** → URP/Lit인지 확인, Base Map에 KayKit 텍스처
3. 방향 확인: Unity의 OBJ 가져오기는 **좌우(X)가 뒤집힐 수 있다**. 씬에 놓고 앞(+Z)·오른쪽이 맞는지 본다. 뒤집혔으면 Claude Code에 "X 반전해서 다시"라고 하거나 Scale X = -1.

### 10-3. 에셋 출처 정리 (보고서용)
작업하면서 바로 이 표를 채운다. 나중에 찾으려면 어렵다.

| 에셋 | 만든 사람 | 주소 | 라이선스 | 받은 날 | 쓴 곳 |
|---|---|---|---|---|---|
| KayKit Adventurers 2.0 | Kay Lousberg | kaylousberg.itch.io | (받을 때 페이지에서 확인해 적기) | | 플레이어, 지팡이 |
| KayKit Skeletons 1.1 | Kay Lousberg | kaylousberg.itch.io | (확인) | | 몬스터, 보스 |
| KayKit Character Animations | Kay Lousberg | kaylousberg.itch.io/kaykit-character-animations | (확인) | | 애니 |
| KayKit Dungeon | Kay Lousberg | kaylousberg.itch.io | (확인) | | 던전 |
| Mixamo (각 애니 이름) | Adobe | mixamo.com | Adobe Mixamo 이용 약관 | | (애니 이름별로) |
| 도깨비불 등 직접 만든 모델 | 본인 (Claude Code로 생성) | — | — | | |
| 효과음·음악 (넣는다면) | | | | | |

- 라이선스 문구는 **받은 페이지에 적힌 그대로** 옮긴다.
- 보고서에는 "에셋은 모양만, **연결·제어 코드는 직접 작성**"을 분명히 쓴다 (평가 기준).

---

## 11. 작업 순서 (단계별 완료 기준)

**원칙**: 기본 도형(캡슐·상자)으로 게임이 끝까지 돌아가게 만든 **뒤에** 모델·애니를 입힌다. 모델이 있어야 하는 스킬(31·32·33·34)은 17~19단계에 들어간다.
한 단계의 **완료 기준을 다 통과하면** 다음으로 가고, 단계마다 저장(가능하면 git 커밋)한다.

| 단계 | 할 일 | 완료 기준 | 스킬 |
|---|---|---|---|
| **1. 바닥과 벽** | 방 1을 **KayKit Dungeon 조각 + 보이지 않는 충돌 큐브**로, 레이어, 조명·안개, Forward+ | 씬 뷰에서 방이 보이고, 충돌 큐브가 모두 Environment 레이어다 | |
| **2. 플레이어 이동** | 캡슐 + CharacterController, Input 액션, WASD·점프·중력 | 걷고 점프하고, 벽·기둥에 막힌다 | 12, 13 |
| **3. 카메라** | Cinemachine 숄더뷰, `PlayerLook`, 마우스 잠금, 반투명, Impulse | 마우스로 둘러보고, 기둥 뒤에서도 카메라가 벽을 뚫지 않는다 | (21·23 아님) |
| **4. 순간이동** | CapsuleCast 순간이동, 쿨타임, 빛 효과 | 벽 앞에서 멈추고, 공중에서도 된다 | 12 |
| **5. 데이터 분리** | 숫자를 PlayerData 등으로 | 플레이 중 인스펙터에서 속도를 바꾸면 바로 반영된다 | 50 |
| **6. 파이어볼** | 3D 조준, Projectile, IDamageable, 휘두르기 **타이머 0.12초**, 예약, 과녁 더미 | 클릭 한 번 = 한 발, 누르고 있어도 연사 안 됨, 끝나기 직전 클릭은 한 번 더 나간다 | 17 |
| **7. 풀링** | SimplePool, 파이어볼·폭발을 풀로 | 1분 연사해도 Hierarchy의 파이어볼 수가 늘지 않는다 (재사용) | **04** |
| **8. 범위 폭발** | 원 미리보기, 떼면 폭발, 취소, 쿨타임 회색 | 원 안의 더미만 피해를 입는다 | 18 |
| **9. HUD** | 체력바, 쿨타임 3개, 조준점, 피격 표시 | 쿨타임이 줄어드는 게 보인다 | 41 |
| **10. 지상 몬스터** | NavMesh Bake, 상태 3개, 시야 검사, 적 마법구(풀), 피격·사망 | 거리를 유지하며 게걸음, 기둥 뒤에 숨으면 안 쏜다 | 27, **28** |
| **11. 비행 몬스터** | FlyingEnemy, 입자 꼬리, 조명 | 원을 그리며 날고, 위로 조준해 맞힐 수 있다 | 38 |
| **12. 방 1 루프** | 열쇠, 문, GameManager(게임 오버 → 방 1, 개발용 R, 일시정지) | 3마리 처치 → 열쇠 → 문 열림. 죽으면 클릭으로 방 1부터 | |
| **13. 복도와 방 4** | 복도, 둥근 벽, 기둥, 횃불(깜빡임), 문, 보스방 트리거, 개발용 4번 키 | 4번 키로 바로 가고, 들어가면 문이 닫힌다. 걸어 들어가면 체력이 그대로다 | 36 |
| **14. 보스 기본** | 캡슐 보스, 상태(잠듦~추격), 보스 체력바, 번쩍임 | 깨어나서 천천히 다가온다 | 27, 28 |
| **15. 보스 패턴** | 장판(Decal), 탄막, 무작위 + 3연속 금지, 약점 노출(구 콜라이더로 임시), Emission 빛 | 장판은 이동으로 피하고, 장판 뒤 3초 동안 약점이 노랗게 빛나며 2배가 들어간다 | 28, 37 |
| **16. 소환·보호막·2페이즈·끝** | 기준선, 도깨비불 소환(풀), 보호막, 포효, 2페이즈 표, 죽음, 출구, 탈출 | 75%에서 보호막 → 다 잡으면 약점 노출, 50% 초록, 35% 3마리, 처치 → 탈출 성공 | 28, 04 |
| **17. 플레이어 모델·애니** | Mage + 지팡이(손 뼈), Generic Rig(5-2절), Animator, **2D Blend Tree**, 상체 레이어, **Animation Event**로 발사 교체 | 걸으면서 쏠 수 있고, 지팡이를 내미는 순간 파이어볼이 나간다. 옆·뒷걸음 애니가 맞게 나온다 | **31, 32, 33** |
| **18. 해골 몬스터 + 래그돌** | Skeleton_Mage, Animator(FireOrb 이벤트), Ragdoll Wizard, `RagdollController` | 죽이면 맞은 방향으로 쓰러진다 | 31, 33, **34** |
| **19. 보스 모델 + 래그돌** | Skeleton_Warrior 확대, 보스 Animator, 약점 콜라이더·Emission 구를 머리·가슴 뼈에, 래그돌 | 약점 위치가 애니를 따라 움직이고, 처치하면 무너져 내린다 | 31, 34, 37 |
| **20. 남은 에셋** | (던전은 1·13단계에서 이미 넣음) Claude Code 모델(도깨비불·열쇠·투사체·보호막), 장식(통·상자·깃발) | 기본 도형이 남아 있지 않다. NavMesh 다시 Bake | |
| **21. 다듬기·증빙** | Bloom, 파티클, 조명 느낌, 12장 증빙표대로 시연 영상 | 프로토타입과 나란히 봐도 느낌이 비슷하고, 스킬마다 10~20초 시연 클립이 있다 | 전부 |

> 막히면 `index.html`에서 같은 이름의 구역을 찾아본다. 구역 이름이 Unity 스크립트 이름과 같다.

---

## 12. 스킬 증빙 준비표

- **필수 8**: 17, 27, 31, 32, 33, 34, 36, 38
- **선택 2 (확정)**: **28 상태머신 AI**, **04 풀링**
- **예비** (점수가 깎이면 대신 낼 것): 12, 13, 18, 30, 37, 41, 50
- **사용 안 함**: 21, 23 (Cinemachine을 썼으므로)

| 번호 | 스킬 | 이 게임에서 | 스크립트·오브젝트 | 시연 방법 | "내가 짠 코드"로 보이려면 |
|---|---|---|---|---|---|
| **04** | 오브젝트 풀링 ⭐선택 | 파이어볼·마법구·보스 탄막·장판·효과·소환 도깨비불 재사용 | `SimplePool`, `PooledObject`, `PoolManager` | 연사하면서 Hierarchy의 Pools 아래 개수가 그대로인 것, 보스 죽을 때 `ReleaseAll` | Unity `ObjectPool` 대신 **Queue로 직접 만든 풀**, `OnEnable` 초기화를 설명 |
| 12 | 고급 이동 (예비) | 공중 순간이동, 점프 높이로 속도 계산 | `PlayerController` | 벽 앞에서 멈추는 순간이동, 공중 순간이동 | CapsuleCast로 멈출 거리를 계산하는 줄, √(2gh) 식 |
| 13 | 카메라 기준 이동 (예비) | WASD가 카메라 방향 기준 | `PlayerController` | 카메라를 돌린 뒤 W가 화면 앞으로 가는 것 | `ProjectOnPlane`으로 수평 방향을 만드는 줄 |
| **17** | 투사체 ⭐필수 | 파이어볼, 적 마법구, 보스 탄막(부채꼴·엇갈림) | `Projectile`, `PlayerAttack`, `BossController.FireFan` | 위를 조준하면 위로, 벽에 맞으면 폭발, 2페이즈 엇갈린 탄막 | Rigidbody 대신 **SphereCast로 직접 이동**, 3D 조준점 계산 |
| 18 | 전투 시스템 (예비) | IDamageable, DamageInfo, 약점 2배, 보호막 무효, 범위 폭발 | `IDamageable`, `DamageInfo`, `AreaBlast` | 같은 파이어볼이 몸 25 / 눈 50 / 보호막 0 | 피해 계산을 한 함수에서 하는 흐름 |
| 21 | (카메라) | **사용 안 함** — Cinemachine | — | 9-2절 직접 구현 비교만 설명 | — |
| 23 | (카메라) | **사용 안 함** — Cinemachine | — | — | — |
| **27** | NavMesh 추격 ⭐필수 | 해골 마법사 거리 유지·게걸음, 보스 추격 | `GroundEnemy`, `BossController`, NavMeshSurface | 기둥을 돌아 추격, 7~12m 유지, 너무 가까우면 물러남 | `SetDestination`만이 아니라 **거리 유지·게걸음 판단 코드**, `agent.Move` |
| **28** | 상태머신 AI ⭐선택 | 몬스터 3상태, 보스 9상태 + 기준선 이벤트 | `EnemyBase`, `BossController` | 보스: 장판 → 약점 노출, 75% 소환·보호막, 50% 포효 | `enum` + `switch` + `SetState`, `GoChase`의 기준선 처리 |
| 30 | 고급 AI (예비) | 시야 검사, 3연속 금지 무작위, 기준선을 건너뛰지 않음 | `CanSeePlayer`, `PickPattern`, `NextEvent` | 숨으면 안 쏘고 다시 보이면 0.5초 뒤 발사 | Linecast 2개(머리·가슴), 패턴 기록 2칸 |
| **31** | Animator 상태머신 ⭐필수 | 플레이어(이동·점프·공격·피격·사망), 해골, 보스 | `PlayerAnimator`, Animator Controller 3개 | Animator 창을 띄워 놓고 상태가 바뀌는 것 | 파라미터를 **코드에서 넣는 부분**, 보스 `SetState`가 트리거를 넣는 부분 |
| **32** | Blend Tree ⭐필수 | 2D Freeform Directional (MoveX, MoveY) 앞·뒤·옆걸음 | `PlayerAnimator`, Locomotion | 카메라를 고정하고 WASD 각각 + 대각선 | **월드 속도 → 몸 기준(`InverseTransformDirection`)** 변환 줄 |
| **33** | Animation Event ⭐필수 | 지팡이를 내미는 순간 발사, 해골 `FireOrb` | `AnimationEventRelay`, `PlayerAttack.OnFireEvent` | 느린 재생(Time.timeScale 0.2)으로 손이 나갈 때 발사되는 것 | 예약·한 번만 발사(`fired`)·안전장치 코드 |
| **34** | 래그돌 ⭐필수 | 해골 마법사·보스 죽음 | `RagdollController` | 다른 방향에서 쏴서 쓰러지는 방향이 달라지는 것 | Animator·Agent 끄기 → `isKinematic` 전환 → **맞은 뼈에 힘** |
| **36** | 동적 조명 ⭐필수 | 횃불 깜빡임, 보스 빛 색(평소/초록/노랑), 폭발 순간 조명, 도깨비불 | `TorchFlicker`, `BossGlow`, 폭발 효과 | 2페이즈에서 방 색이 초록으로, 약점 때 노랑 | 사인파 3개를 섞는 식, 상태에 따라 색을 고르는 코드 |
| 37 | Emission (예비) | 보스 눈·핵, 맞을 때 하얀 번쩍임 | `BossGlow`, MaterialPropertyBlock | 약점 노출 깜빡임 | `EnableKeyword("_EMISSION")`, `SetColor("_EmissionColor")`를 코드로 |
| **38** | 파티클 ⭐필수 | 폭발, 장판, 약점 불꽃, 보호막 깨짐, 순간이동, 꼬리 | 효과 프리팹, `PooledEffect` | 효과 모음 장면 | 코드로 색을 바꿔 재사용, Callback으로 풀에 돌려놓기 |
| 41 | HUD (예비) | 체력바, 쿨타임, 보스 바(색 변화), 게임 오버 | `HUD` | 쿨타임 줄어듦, 보스 바 색 | `fillAmount` 계산, 상태별 색 |
| 50 | ScriptableObject (예비) | PlayerData, FireballData, BossData 등 | `Data/*.asset` | 플레이 중 값 바꾸기 → 바로 반영 | 데이터를 읽는 쪽 코드, 하나의 BossData로 1·2페이즈 값 고르기 |

**발표 준비 팁**
- 스킬마다 **코드 줄 위치**(파일:줄)를 메모해 둔다. 교수님이 "그 부분 보여주세요"라고 하면 바로 연다.
- 즉석 수정에 대비해 숫자는 모두 ScriptableObject에 있게 한다 ("장판 개수를 7개로" → 인스펙터에서 바로).

---

## 13. 자주 겪는 문제

| 증상 | 원인 / 해결 |
|---|---|
| 순간이동 후 원래 자리로 돌아감 | CharacterController가 켜진 채로 위치를 바꿈 → 바꾸기 전 `enabled = false`, 후 `true` |
| 점프가 가끔 안 됨 | `isGrounded`가 흔들림 → 땅에 있을 때 `velocityY = -2f` |
| 파이어볼이 내 몸에서 터짐 | Layer Collision Matrix에서 PlayerProjectile ↔ Player 끄기, hitMask에서 Player 빼기 |
| 조준점이 카메라와 플레이어 사이 물체에 걸림 | 레이 시작점을 플레이어 머리 거리만큼 앞으로 (9-3절) |
| 위아래 시점이 반대 | Unity는 X축 회전에서 아래가 +. `pitch -= look.y` |
| 횃불 몇 개가 깜빡 꺼짐 | Rendering Path → **Forward+** |
| 플레이 중 바꾼 수치가 정지 후에도 남음 | ScriptableObject의 정상 동작 |
| 게임 오버 후 다시 시작해도 멈춰 있음 | 씬을 다시 불러오기 전에 `Time.timeScale = 1f` |
| **Animation Event가 안 불림** | ① 이벤트 받는 스크립트가 Animator와 **같은 오브젝트**에 없음 → `AnimationEventRelay` ② 함수 이름 오타 ③ 이벤트 위치 전에 다른 상태로 넘어감 → 5-7절 안전장치 |
| "AnimationEvent has no receiver" 경고 | ①과 같음. 함수가 `public`인지 확인 |
| 캐릭터가 애니메이션 때문에 혼자 미끄러짐 | Animator의 **Apply Root Motion 끄기**, 클립의 Root Transform을 Bake Into Pose |
| Mixamo 애니에서 캐릭터가 안 움직임 | Rig가 Generic임 → 양쪽 모두 **Humanoid** |
| Blend Tree에서 옆걸음 대신 앞걸음이 나옴 | 월드 속도를 그대로 넣음 → `InverseTransformDirection`으로 몸 기준으로 |
| 래그돌이 살아 있을 때부터 흐느적거림 | 시작할 때 `isKinematic = true` 안 함 (6-2절 `SetRagdoll(false)`) |
| 래그돌이 튀어 오르거나 폭발함 | 뼈 콜라이더끼리 / 몸통 캡슐과 겹침 → 죽을 때 몸통 캡슐 끄기, Ragdoll 레이어끼리 충돌 확인, 힘을 줄이기 |
| 풀에서 꺼낸 마법구가 바로 사라짐 | `traveled` 초기화를 `Start`에 둠 → **`OnEnable`**로 |
| 풀에서 꺼낸 마법구 꼬리가 길게 그어짐 | 꺼낼 때 `trail.Clear()` |
| 약점에 맞혀도 2배가 안 됨 | 약점 콜라이더 레이어가 `WeakPoint`인지, Raycast에 `QueryTriggerInteraction.Collide`를 넣었는지, 보스 스케일 때문에 반지름이 너무 작거나 큰지 |
| Emission 색을 바꿔도 안 빛남 | `EnableKeyword("_EMISSION")` 안 함, 또는 Bloom이 꺼져 있음 (Camera → Post Processing 체크) |
| Decal(장판 원)이 안 보임 | Renderer에 **Decal 기능을 추가 안 함**, 또는 Projector가 바닥을 향하지 않음 (X 90°) |
| 보호막 안에 플레이어가 갇힘 | 보호막이 켜질 때 플레이어가 안에 있었음 → 보호막 켤 때 반지름 밖으로 밀어내기 (프로토타입과 같음) |
