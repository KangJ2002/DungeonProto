# CLAUDE.md — 3D 던전 탈출! 프로젝트 인수인계

이 파일은 다른 PC에서 Claude Code로 이어서 작업하기 위한 정리다.
(마지막 정리: 2026-11-26, 3단계 보스 구현 후. 이전 PC의 Claude 메모리는 옮겨지지 않으므로, 필요한 내용은 모두 여기에 적었다.)

---

## 1. 프로젝트 개요
- 대학 수업 **"게임엔진기초" 기말 프로젝트**. 혼자 만드는 3인칭 숄더뷰 던전 탈출 게임이다.
- 진행 방식
  1. 브라우저 HTML 프로토타입(`index.html`, three.js)으로 조작감·전투·루프를 먼저 확인한다.
  2. 그다음 **Unity로 본 게임**을 다시 만든다.
- **평가 방식** (Unity 설계에 직접 영향)
  - 50개 스킬 목록에서 **직접 구현한 스킬 10개**를 증명한다. 스킬당 10점: 기능 4 / 기술 구현 2 / 게임 통합 2 / 설명·시연 2.
  - 기성 시스템을 켜기만 한 것은 내 구현으로 인정되지 않는다 (예: Cinemachine 벽 충돌·Impulse).
  - 에셋(모델·애니·사운드)은 써도 된다. **연결·제어하는 코드**가 점수다.
  - 교수님이 코드 설명이나 즉석 수정을 요청할 수 있다 → **코드는 단순하게**.
  - **꼭 넣을 스킬 8개**: 17 투사체, 27 NavMesh 추격, 31 Animator 상태머신, 32 Blend Tree, 33 Animation Event, 34 래그돌, 36 동적 조명, 38 파티클
  - 나머지 2개 **확정 (2026-11-26): 28 상태머신 AI + 04 풀링**. 예비: 12, 13, 18, 30, 37, 41, 50
    - 21·23(카메라)은 **Cinemachine을 쓰기로 해서 제외**했다.

## 2. 사용자와 일하는 방식 (반드시 지킬 것)
- 사용자는 **코딩 초보**다. 설명은 **쉬운 한국어**로 한다. 코드 주석도 한국어로, 초보가 이해할 수 있게 쓴다.
- **애매하거나 명세에 없는 내용은 혼자 정하지 말고 먼저 묻는다.** 특히 플레이 느낌이 달라지는 것(수치, 동작, 배치).
  - 질문할 때: **선택지 2~4개 + 각 장단점 + 추천**. AskUserQuestion 도구를 쓴다.
  - 관련 있는 것끼리 **3~4개씩** 나눠 묻는다.
  - 작업 시작 전에 애매한 점을 모아서 먼저 묻는다.
- 코드를 어떻게 짤지 같은 기술적인 것은 Claude가 정해도 된다. 다만 정한 것은 끝에 보고한다.
- 질문에서 안 다룬 세부를 명세서에 채울 때는 **(제안)** 표시를 하고 확인을 받는다.
- 작업이 끝나면 **바꾼 것 / 직접 정한 것 / 알려진 문제**를 정리해서 알려준다.
- 사용자가 "한국어로 다시"라고 자주 요청한다. **처음부터 한국어로 답한다.**
- **작업 방식 변경 (2026-11-29, 방 확장부터)**: 사용자가 직접 하는 일을 **최대한 줄인다**. Unity 에디터에서만 가능한 일만 요청하고, 나머지는 Claude가 한다.
  - 스크립트는 Claude가 프로젝트(`C:\DungeonProto\DungeonEscape\DungeonEscape\Assets`)에 **직접 쓰고 고친다**. 넘기기 전에 `python C:\DungeonProto\tools\compile_check.py`로 컴파일 검사.
  - 씬·프리팹 설정은 **Editor 스크립트**(`Assets/Editor/`, 메뉴 `Dungeon/...`)로 자동화 → 사용자는 메뉴 한 번 클릭 + Play 확인.
  - 결과 확인은 `Logs/Editor.log`와 저장된 `.unity`/`.prefab` 파일을 Claude가 직접 읽는다.
  - 단계가 확인되면 git 커밋. 수치·배치 등 느낌이 바뀌는 결정은 여전히 묻는다.

## 3. 파일
| 파일 | 내용 |
|---|---|
| `index.html` | 프로토타입 (three.js 0.160.0 + lil-gui 0.19.2, CDN importmap). 더블클릭으로 크롬에서 실행, 인터넷 필요. **현재 3단계 상태** (4장 참고) |
| `spec_room4.md` | **3단계 보스 명세서 (해골 보스, 원래 기획판)**. (제안) 11개 모두 확정됨 |
| `unity_guide.md` | Unity 이전 안내서. **3단계 기준으로 고쳐 씀 (2026-11-26)**. 12장 스킬 증빙표, 11장 작업 순서 21단계 |
| `현재_결과_요약.md` | 클로드 앱에서 원래 기획과 대조할 때 쓴 2단계 결과 요약. 참고용 |
| `CLAUDE.md` | 이 파일 |

- 1단계 명세서는 파일이 없다 (채팅에 붙여넣었던 것). 그 규칙은 `unity_guide.md` 3·4장에 모두 반영되어 있다.

## 4. 지금까지 한 일 (index.html 현재 상태 = 2단계)
- **1단계 (방 1)**
  - 20×30 감옥, 기둥 4, 횃불 4
  - 플레이어: 이동, 점프, 순간이동
  - 숄더뷰 카메라 (벽 충돌, 반투명)
  - 3D 조준 파이어볼, 범위 폭발
  - 지상 몬스터 2 + 비행 몬스터(도깨비불) 1
  - 열쇠 → 문, HUD, lil-gui 조절 패널 (H)
- **조명 밝게 조정**: ambient 1.2 따뜻한 회색, hemisphere 1.0, 횃불 80 / 거리 24, 안개 20~70. 사용자 승인됨.
- **2단계 (방 4)**
  - 복도 10m, 원형 보스방 (지름 30, 천장 8, 기둥 4, 횃불 6, 입구·출구 문)
  - 돌 골렘 보스: 부채꼴 + 충격파, 2페이즈
  - 탈출 성공
  - R(지금 방 처음부터) / 1(처음부터) / 4(보스방 바로)
  - 파이어볼 누르면 연사
  - 사용자가 플레이해 보고 "괜찮다"고 했다.
- 코드 구조 (Unity 스크립트처럼 구역 나눔)
  - `CONFIG`
  - 충돌 도우미: 상자 AABB + 방 4 원형 벽 `room4WallHit`
  - `FX`, `Level`(+`buildRoom4`), `Input`
  - `PlayerController`, `ThirdPersonCamera`, `Projectile`, `PlayerAttack`
  - `EnemyBase` / `GroundEnemy` / `FlyingEnemy`, `KeyAndDoor`
  - `FloorBlast`, `BossShield`, `BossAttacks`, `BossController`, `RoomManager` (3단계 기준)
  - `HUD`, `DebugPanel`, `Game`

- **3단계 (2026-11-26, 해골 보스로 교체)** — `spec_room4.md` 그대로 구현. 자동 테스트 61개 통과, **사용자 플레이 확인 대기**
  - `Shockwave` 삭제 → `FloorBlast`, `BossShield` 추가. `BossAttacks`: floorBlast / fireFan / summon
  - `BossController` 상태: sleep, wake, chase, telegraph(탄막만), attack, weak, summon, roar, dead
  - 기준선 75%(소환) → 50%(포효) → 35%(소환)을 차례로, 한 번의 공격으로 건너뛰지 않음 (`nextEvent`, `goChase`)
  - 약점 판정: 파이어볼이 날아온 **직선**이 약점 구(눈 0.35, 핵 0.6)를 지나가는지 + 보스 앞쪽에서 온 것만
  - 파이어볼: 휘두르기(길이 = 쿨타임 0.4) → 0.12초 뒤 발사, 끝나기 0.15초 전 클릭은 예약, 연사 없음
  - 소환된 도깨비불은 `enemies`에 `summoned = true`로 들어감 (열쇠·HUD 개수에서 제외). 도깨비불 조명 1개는 게임 루프에서 첫 번째 살아 있는 도깨비불을 따라감
  - Claude가 정한 세부: 파이어볼 몸통 판정 반지름 0.8 (`CONFIG.boss.hitRadius`), 보호막 중 플레이어가 보호막 크기로 밀려남, 체력바 2페이즈 초록·보호막 중 하늘색, 공격 간격은 약점 노출이 끝난 뒤부터 셈, 게임 오버·탈출 화면 클릭은 0.5초 뒤부터 받음(탈출 화면도 클릭 = 처음부터), "보스 체력 50%로" 버튼은 75% 소환을 건너뜀, 장판 폭발 효과는 빨강 + 보라 불꽃

## 5. 원래 기획과 대조한 뒤 정한 변경 (진행 중)
사용자가 클로드 앱에서 원래 기획과 대조하고, 세 가지를 바꾸기로 했다.
1. **보스는 원래 기획대로** 해골 보스로 다시 만든다.
2. **Unity 본 게임에서는 죽으면 방 1부터** 다시 시작한다.
3. **`unity_guide.md` 보완**: 애니메이션, 래그돌, 풀링, 보스 패턴, 에셋, 작업 순서, 스킬 증빙표.

### 5-1. 이번 라운드 질문과 답 (사용자 확정)
| 질문 | 답 |
|---|---|
| 작업 순서 | **명세서 → 프로토타입 → 안내서** |
| Unity의 R·4 개발용 키 | **에디터·개발 빌드에서만** (`#if UNITY_EDITOR \|\| DEVELOPMENT_BUILD`) |
| 보스방 입장 체력 | **그대로 이어짐** (채우지 않음). 4번 테스트 키는 가득 |
| 보스 이름 | "감옥의 파수꾼" 유지 |
| 평소 패턴 고르기 | **무작위, 같은 패턴 3번 연속 금지** (장판 / 탄막) |
| 장판 개수·위치 | **3개: 발밑 1 + 주변 6m 무작위 2**. 2페이즈 5개 |
| 장판 수치 | **반지름 2.5, 경고 1.2초 (2페이즈 0.9), 데미지 20** |
| 탄막 | **기존 그대로** (5개 / 60° / 속도 12 / 데미지 10). **2페이즈는 7개 × 2번** |
| 소환 시점 | **체력 75%·35%에서 한 번씩** (항상 보호막과 함께) |
| 소환 수 | **2마리 (2페이즈 3마리)** |
| 보호막 중 보스 | **제자리, 장판만 평소 2배 간격** |
| 보호막이 막는 것 | **파이어볼·범위 폭발 모두** |
| 약점 노출 시점 | **장판 직후 + 보호막 깨진 직후** |
| 약점 노출 중 | **3초, 보스 멈춤**. 눈 판정 0.35, 가슴 0.6, 데미지 2배 |
| 2페이즈 변화 | **공격 간격 2.5→1.6초, 예고 1→0.7초** (+ 위의 장판·탄막·소환 변화) |
| 보스 빛 색 | **평소 하얀 푸른빛 → 2페이즈 초록, 약점 노출 진한 노랑** |
| 카메라 (Unity) | **Cinemachine 그대로**. 21·23 스킬은 제외. 직접 구현 방식은 비교용으로 안내서에 남김 |
| 발사 타이밍 (Unity) | **Animation Event에서 발사, 연사 없음** |
| 휘두르는 중 재클릭 | **끝나기 0.15초 전부터의 클릭은 예약** |
| 프로토타입 발사 | **Unity처럼 바꿈**: 클릭 → 휘두르기 → 0.12초 뒤 발사, 연사 없음 |
| 빠진 애니 (옆·뒷걸음·공격) | **KayKit Character Animations 팩 먼저 확인 → 없으면 Mixamo** |
| 프로토타입 사망 | **기본은 처음부터** (1 또는 클릭). R은 "(테스트) 이 방 처음부터"로 작게 표시 |

**색 규칙**

| 색 | 쓰는 곳 |
|---|---|
| 주황 | 내 공격 |
| 보라 | 적 공격 |
| 청록 | 도깨비불 |
| 빨강 | 장판 경고 |
| 하얀 푸른빛 / 초록 / 노랑 | 보스 빛 (평소 / 2페이즈 / 약점) |

### 5-2. (제안) 11개 — 2026-11-26 모두 추천안대로 확정
1. 뼈 색 `#CFC8B4`
2. 무작위 장판 원끼리 2m 이상 떨어짐. 여러 원이 겹쳐도 한 번만 맞음
3. 경고 원 안쪽이 점점 차오름
4. 장판은 따로 예고 상태가 없음 (팔 들기 + 빨간 원이 예고)
5. 한 번의 공격으로 소환 기준선(75%·35%)을 건너뛰지 못함
6. 소환된 도깨비불은 보스 주변 높이 4에서 등장, 처음부터 플레이어 발견. 보스가 죽으면 함께 사라짐
7. 보호막: 하얀 푸른빛 반투명 구, 반지름 2.6
8. 보호막 중 장판 뒤에는 약점 노출 없음
9. 범위 폭발은 약점과 상관없이 평소 데미지
10. 약점에 맞으면 노란 불꽃이 크게 튐
11. 조절 패널 버튼 "지금 소환 시작", "지금 약점 노출" 추가

## 6. 다음 할 일 (순서대로)
1. **(완료)** 5-2의 (제안) 11개 확인받기
2. **(완료)** `index.html` 보스를 3단계 명세대로 다시 만들기
   - 돌 골렘 → 해골 (기본 도형, 눈구멍 2 + 가슴 핵이 빛남)
   - `Shockwave` 삭제 → `FloorBlast`(빨간 경고 원 → 폭발)
   - `BossShield`, 소환 (기존 `FlyingEnemy` 재사용)
   - 약점 판정 (2배), 약점 노출 상태
   - 패턴 무작위 + 3연속 금지
   - 2페이즈 표
   - 파이어볼: 휘두르기 + 0.12초 지연 + 예약, **연사 제거**
   - 게임 오버 표시 변경
   - 보스방 입장 시 체력 채우기 **제거** (4번 키만 채움)
   - 조절 패널 항목 갱신
3. **테스트**: 자동 테스트 완료 (61개 통과). **사용자 플레이 확인 대기 중** → 의견 반영 후 4번으로
4. **(완료)** `unity_guide.md` 보완 — 3단계 기준으로 고쳐 씀. 모델: 보스 Skeleton_Warrior 확대, 지상 몬스터 Skeleton_Mage, Rig는 Humanoid. 안내서의 (제안) 표시 항목(래그돌 질량·힘·사라지는 시간, 풀 개수, 보스 테스트 키 F1~F4 등)은 확인 대기
   - 프로토타입 플레이 확인은 사용자가 나중에 한다 (3번)
5. **최종 보고**: 고친 파일 목록과 내용, 질문·답 정리 (5-1 + 5-2 결과), 아직 정하지 않은 것

### 6-1. unity_guide.md에 넣어야 할 것 (사용자 요청 원문 요약)
기존 안내서처럼 **어디를 누르는지, 코드 예시, 완료 기준**까지 자세히 쓴다.

- **게임 흐름 (4장, 5-12절)**
  - 죽으면 게임 오버 → **방 1부터**
  - R·4는 에디터·개발 빌드에서만
  - 보스방 입장 시 체력 그대로
- **카메라**
  - Cinemachine을 본 방식으로 쓴다.
  - 직접 구현 방법(SphereCast 벽 당기기, 반투명, 흔들림)도 비교용으로 남긴다. 장단점 비교 포함.
  - 증빙표에서 21·23은 "사용 안 함".
- **4-1. 모델·애니메이션 (스킬 31·32·33)**
  - KayKit 모델 가져오기, Rig 설정 (Humanoid vs Generic, 이유 설명)
    - KayKit 애니만 쓰면 Generic도 되지만, Mixamo를 섞으면 Humanoid 필요
  - Animator 상태 (대기, 이동, 점프, 공격, 피격, 사망), 전환 조건, 파라미터, 코드에서 넣는 법
  - **2D Blend Tree** (MoveX, MoveY): 앞·뒤·옆걸음
  - **Animation Event**로 휘두르는 순간 발사, 예약 처리
  - 걸으면서 쏘기 위한 **상체 레이어(Avatar Mask)**
  - 지팡이를 손 뼈에 붙이기, `staffTip`을 발사 지점으로
  - 해골 몬스터·보스 Animator (걷기, 공격, 예고, 피격)
  - 빠진 애니 대안: KayKit Character Animations 팩 → Mixamo (리타게팅·Rig 호환 설명)
- **4-2. 래그돌 (34)**
  - 해골 몬스터·보스에 Ragdoll Wizard
  - 죽는 순간: Animator·NavMeshAgent 끄기 → 뼈 Rigidbody 켜기 → 맞은 방향으로 힘
  - 도깨비불은 래그돌 없이 빛이 꺼지며 떨어짐
- **4-4. 오브젝트 풀링 (04)**
  - 파이어볼, 적 마법구, 보스 탄막, 폭발 효과를 풀로
  - 보스 소환(도깨비불 런타임 생성)도 같은 구조로
- **4-5. 보스 (28·37)**
  - 상태머신에 소환·보호막·약점 노출 추가
  - 약점: 몸통 콜라이더와 **별도로 눈·가슴 약점 콜라이더**, 노출 중에만 2배
  - 약점 빛: **Emission을 코드로 켜고 끄기**
  - 보호막: 반투명 구, 피해 무시
  - 장판 경고: **Decal Projector** 등
- **4-6. 에셋 교체 계획**
  - 던전: KayKit Dungeon (아직 안 받음)
  - Claude Code로 따로 만들 모델: 도깨비불, 열쇠, 파이어볼·적 투사체, 보스 보호막
    - .obj + .mtl, 1unit = 1m, Y 위, 앞 +Z
    - KayKit 색상표 텍스처(예: `mage_texture.png`)로 UV 매핑해서 그림체 맞추기
  - 에셋 출처 정리법 (보고서용)
- **4-7. 작업 순서(6장) 다시 짜기**
  - 기본 도형으로 먼저 돌아가게 → 모델·애니 교체 순서는 유지
  - 래그돌·Animation Event처럼 모델이 필요한 스킬이 **언제 들어가는지** 분명히
  - 각 단계에 완료 기준
- **4-8. 새 장: 스킬 증빙 준비표**
  - 칸: 번호 / 스킬 / 이 게임에서 / 스크립트·오브젝트 / 시연 방법
  - 각 스킬에 **"가져온 기능이 아니라 내가 짠 코드로 보이려면 무엇을 직접 만들어야 하는지"** 한 줄
  - 대상: 04, 12, 13, 17, 18, 21, 23, 27, 28, 30, 31, 32, 33, 34, 36, 37, 38, 41, 50 (21·23은 Cinemachine 선택으로 "사용 안 함" 표시)

## 7. Unity 환경과 에셋
- **Unity 6000.6.0f1**, Universal 3D 템플릿
- Active Input Handling = **Both** (새 Input System만 사용)
- 확정된 도구
  - 새 Input System
  - **Cinemachine** (카메라)
  - **CharacterController** (플레이어 이동)
  - 종류별 **ScriptableObject** (수치)
  - **UGUI** (HUD)
- 씬은 하나 (방 1 + 복도 + 방 4)
- **에셋** (이전 PC의 Downloads에 있었다 → **새 PC에서 다시 받아야 함**)
  - **KayKit Adventurers 2.0 FREE**
    - 플레이어 `Characters/fbx/Mage.fbx`
    - 지팡이 `Assets/fbx(unity)/staff.fbx`
    - 텍스처 `mage_texture.png`
  - **KayKit Skeletons 1.1 FREE**: Skeleton_Mage / Minion / Rogue / Warrior.fbx, `skeleton_texture.png`
  - 두 팩 모두 애니메이션은 `Animations/fbx/Rig_Medium/`에 있고 내용이 같다.
    - `Rig_Medium_General`: Death_A/B, Hit_A/B, Idle_A/B, Interact, PickUp, Spawn_Air/Ground, **Throw**, Use_Item
    - `Rig_Medium_MovementBasic`: Jump_Full_Long/Short, Jump_Idle/Land/Start, Running_A/B, Walking_A/B/C
    - → **옆걸음·뒷걸음·지팡이 공격 애니가 없다.** 추가 애니 팩: https://kaylousberg.itch.io/kaykit-character-animations
  - KayKit Dungeon: **Dungeon Pack 1.0**을 받음 (Remastered 아님. 텍스처 없이 색 머티리얼 `Stone`/`StoneDark`)
- **2026-11-26 에셋 확인 결과와 결정 (사용자 확정)** — 자세한 표는 `unity_guide.md` 맨 앞 "에셋을 받아 확인한 뒤 정한 것"
  - 받은 zip 4개 (노트북): `C:\Users\Administrator\.claude\uploads\823dceff-a435-4d2a-a75f-551ec8e277b1\` 아래 Skeletons 1.1 FREE / Dungeon Pack 1.0 / Adventurers 2.0 FREE / Character Animations 1.1. **데스크톱으로 옮겨야 함**
  - 라이선스: 네 팩 모두 CC0
  - **던전 에셋을 1단계부터** 쓴다. 충돌은 보이지 않는 큐브(Mesh Renderer 끔)
  - 크기: 던전 FBX Scale Factor **1.25** (타일 5m, 벽 5m), 캐릭터·애니 FBX Scale Factor **0.8**
  - **보스방을 원형 → 네모 30×30**으로 바꿈 (프로토타입 `index.html`은 아직 원형 그대로)
  - Rig는 **Generic** (Character Animations 팩에 옆걸음·뒷걸음·마법 공격·해골 깨어남·포효 등이 있음). 약점 노출 "숨 고르기"만 딱 맞는 클립 없음
  - 1.25배 실측: 문 구멍 폭 2.5 × 높이 3.2, 기둥 2.0, 벽 두께 1.875, 벽 횃불 불꽃은 원점에서 위 1.0·앞 0.76
- **작업 방식**: 지금은 노트북에서 remote-control로 진행, **실제 Unity 작업은 데스크톱**. 사용자에게 Unity 단계를 하나씩 안내하고 "완료" 보고를 받으며 진행 중. Unity 프로젝트 위치: `C:/DungeonProto/DungeonEscape` (권장). 에셋 zip은 데스크톱 바탕화면에 받아 둠

### 7-1. Unity 진행 상황 (2026-12-03 기준: 0~21-A + 방 확장 E1~E7 + 일시정지·설정 메뉴 + 소리(임시) 코드 완료)
- 교수님께 중간 진행 상태 제출 완료 (2026-11-28). 10-B 완료.
- 10-B에서 정한 것: `EnemyOrbData`(speed 10, damage 10, range 40; 지름은 프리팹 0.5 + Hit Radius 0.25), 프리팹 EnemyOrb(Hit Mask Environment+Player)·EnemyOrbHit(보라 `A050FF`), 풀 `enemyOrb`(15)·`enemyOrbHit`(10), GroundEnemy에 orbData·firePoint(0,1.3,0.6)·environmentMask, 시작 타이머 0~interval×0.5 무작위, `EnemyHealthBar`(World Space Canvas, 항상 보임, 빨강 `E03030`, localScale 방식, 2.2m 위, 1m×0.12m). Test 과녁은 12단계에서 지움
- 12단계 완료: Room1Manager(Enemies 아래 EnemyBase 셈, Key 켜기), KeyPickup(Trigger 1.2), Door(Update+MoveTowards, KayKit door 모델 -1.25,0.26), GameManager(Playing/GameOver/Escaped, 떨어지면 Y<-10 게임오버, timeScale 0, 일시정지=커서 잠금 풀림, 1/클릭 0.5초/R 개발용, 씬 다시 불러오기 → Build Profiles 등록), RoomStatusUI·GameOverlay(Legacy Text). Test 과녁 삭제. 기존 스크립트는 안 고침(상태를 읽어 감)
- 겪은 문제: 체력바 Back Scale 100(World Space Canvas 자식 자동 보정) → 1로. Room1Manager 컴포넌트 빠뜨림
- 13단계 사용자 결정 (2026-11-29): **LevelBuilder 자동 배치 스크립트**(ContextMenu), 복도 폭 **5m**·천장 **5m**, 보스방 벽 **두 줄 쌓기**(천장 8). 좌표: 복도 z -16~-26, 보스방 z -27~-57 가운데 (0,0,-42) x ±15, 출구 복도 z -58~-63. 입구문 z -26.06(GateDoor startOpen, 닫힘 속도 3 제안), 출구문 z -57.94, BossRoomTrigger 상자 (0,4,-43.5) 크기 (30,8,27), Room4Spawn (0,0,-23) 회전 180. GameManager에 CurrentRoom·static startRoom·4 키·room1Enemies 끄기 추가. 횃불 TorchFlicker(±25%, 사인 3개). 보스방 NavMesh는 14단계에서 보스 에이전트로 Bake
- 14단계 완료: 기본 도형 해골 보스(Boss 루트 (0,0,-42) Enemy, Model 자식에 부품 11개 + BossLight, Capsule 0.8/4), BossData·BossGlow(Set(color, strength))·BossController(Sleep/Wake/Chase/Dead, 웅크림 0.6m·23°, 멈춤 2m, 직접 밀어내기 1.2+0.4, 즉시 회전, 죽으면 뒤로 쓰러짐), NavMesh Agent Type "Boss"(1.2/4) + Level_Room4 NavMeshSurface, 문 2개 NavMeshObstacle Carve, HUD BossBar(BossBarUI, 위 가운데), BossRoomTrigger가 boss.Wake()
- 15단계 안내에서 정한 것 (Claude): 장판 경고는 Decal 대신 AoeIndicator와 같은 방식(LineRenderer 테두리 + 납작한 원기둥, M_AoeFill 재사용), 팔 축 Shoulder_L/R(팔 앞으로 80°, 장판 때 위로 150°), 약점 콜라이더 = 눈·핵 구에 Trigger SphereCollider(WeakPoint 레이어, 반지름 2.5/1.5 로컬), F2 = 지금 약점 노출(개발용), 풀 bossOrb(20)·floorBlast(6)·floorBlastBoom(6)·weakSpark(5), BossData에 2페이즈 수치까지 미리 넣음(phase는 16단계에서 바뀜)
- 15단계 완료 (겪은 문제: FloorBlast 프리팹 안 Ring/Fill 연결 누락 → 장판 오류로 탄막만 나옴)
- 16단계 안내에서 정한 것 (Claude, 제안): 도깨비불 소환은 풀 `wisp`(FlyingEnemy 프리팹, 3) + `FlyingEnemy.ResetForSummon(center, halfSize(14,14), maxY 7)`, 죽은 소환체는 Destroy 대신 Release. 보스 죽으면 남은 소환체에 9999 피해. BossShield(자식 Sphere (0,2,0) Scale 5.2, Enemy 레이어 SphereCollider, URP Unlit Additive), 깨짐 효과 풀 shieldBreak(2). 포효 때 Boss의 CinemachineImpulseSource(1초). 탈출 = 출구 복도 EscapeTrigger (0,2,-60.5) 크기 (5,4,2). 보스 시체는 쓰러진 채 남음(19단계 래그돌). 체력바 색: 빨강 E03030 / 2페이즈 초록 / 보호막 하늘색. 테스트 키 F1 소환, F2 약점, F3 체력 50%(75% 소환 건너뜀). F4(보스 다시)는 R로 대신
- 16단계 완료 (기본 도형 게임 처음~끝 완성)
- 17단계 사용자 결정 (2026-11-29): 플레이어 **죽으면 1초 쓰러짐(Death_A) 뒤 게임 오버**(GameManager deathDelay), **맞으면 상체만 움찔**(Hit_A, 상체 레이어, 공격 중이면 생략), **앞 이동은 Running_A**
- 17단계 Claude가 정한 것: 클립 = Idle_A / Running_A / Walking_Backwards / Running_Strafe_Left·Right / Jump_Idle·Jump_Land(Jump_Start 생략, 0.1초 이상 공중이면 공중 애니) / Ranged_Magic_Shoot(0.933초, Speed 2.33, 이벤트 FireStaff 30% = 손이 가장 앞으로 나온 순간, 실제 0.12초) / Hit_A Speed 2 / Death_A. 애니 FBX는 Character Animations 1.1의 Rig_Medium General·MovementBasic·MovementAdvanced·CombatRanged. PlayerAttack에 SwingStarted 이벤트 추가·타이머 발사 제거(끝 안전장치는 유지), PlayerAnimator(루트), AnimationEventRelay(Model). Avatar Mask = spine 아래 전부. 지팡이 staff.fbx를 handslot.r에, StaffTip은 지팡이 위 끝(원본 y 1.25)
- 17단계 완료 (겪은 문제: GameManager Update 블록만 바꾸다 아래 함수까지 지움 → 앞으로 여러 곳 수정은 파일 전체로 안내)
- 18단계 사용자 결정 (2026-11-29): 래그돌 힘 **8**, 시체 **3초 뒤 뼛가루와 함께 사라짐**, 해골 이동 **Skeletons_Walking(재생 1.5배)**
- 18단계 Claude가 정한 것: 래그돌 Total Mass 20, Middle Spine = chest, 뼈 레이어 `Ragdoll`(Player·Enemy·WeakPoint와 충돌 끔). EnemyBase 번쩍임을 색 + Emission 흰색으로(텍스처 모델은 색만 흰색이면 안 보여서), `OnHit` 가상 함수 추가. 해골 공격: 타이머 → Attack 트리거 → 같은 클립 Ranged_Magic_Shoot의 **FireStaff 이벤트 재사용**(EnemyAnimEventRelay) → 발사, 0.6초 안전장치. 이동 애니 값은 위치 변화로 계산(agent.Move는 velocity를 안 바꿈). 옆걸음 클립은 Blend Tree에서 (±0.5, 0)에 둠. Skeleton_Staff를 handslot.r, FirePoint = 지팡이 끝. 체력바 높이 2.2 → 2.5. 풀 boneDust(3). SkeletonMageAnimator = PlayerAnimator 복제 후 점프·죽음 상태 삭제
- 18단계 완료 (프리팹 편집·루트 개념을 자세히 설명해 줌)
- 19단계 사용자 결정 (2026-11-29): 보스 시체 **4초 뒤 뼛가루로 사라짐**, 래그돌 힘 **30**(무게 80), 보스 **움찔 애니 없음**(번쩍임만)
- 19단계 Claude가 정한 것: Skeleton_Warrior Scale **1.9**(키 약 4m), 보스 Animator는 전환 화살표 없이 코드가 `CrossFadeInFixedTime(상태 이름)`으로 바꿈(Summon → Locomotion 하나만 Exit Time). 상태·클립: Sleep=Skeletons_Inactive_Floor_Pose, Wake=Skeletons_Awaken_Floor(속도 1.53), Locomotion=1D(Speed: Skeletons_Idle/Skeletons_Walking), Telegraph=Ranged_Magic_Spellcasting(루프), Shoot=Ranged_Magic_Shoot, Blast=Ranged_Magic_Raise(1.5), Weak=Skeletons_Inactive_Standing_Pose, Summon=Ranged_Magic_Summon(1.5), Roar=Skeletons_Taunt. 탄막 발사는 여전히 코드 시간(Shoot 클립의 FireStaff는 빈 함수 BossAnimEvents로 받음). 기존 Eye_L/R·Core를 head·chest 뼈로 옮기고 WeakPointSphere가 부모 크기와 상관없이 실제 크기(눈 지름 0.14/판정 0.35, 핵 0.4/0.6)로 맞춤. 번쩍임은 색+Emission, 빛 구는 제외. 팔 축·자세 코드 삭제. 시체 사라질 때 boneDust 3개(높이 0/1/2)
- 19단계 완료. 참고: 애니 FBX에 Root node가 없어 Bake Into Pose 칸이 안 보임 → 루트 모션 추출이 없어서 괜찮음(설정 불필요). 레이어 이름 Ragdoll은 Unity 6 경고("already registered")가 뜨지만 동작 문제 없음
- **Unity 프로젝트는 이 PC에 있다: `C:\DungeonProto\DungeonEscape\DungeonEscape`** (Assets 아래 스크립트를 직접 읽을 수 있음). 파일 이름 오타: `Player/PlayerAnimaotr.cs`(클래스 PlayerAnimator), `World/BossRommTrigger.cs`(클래스 BossRoomTrigger) — 지금 동작함, 고칠 때는 Unity Project 창에서 이름 바꾸기
- 20단계: 사용자 답 — **방 모양은 임시이고 훨씬 크게 늘릴 예정(미정)**, 장식은 막힘(충돌) + 자동 배치 스크립트. → 장식(20-B)은 방 확장 뒤로 미룸. 20-A(커스텀 모델)만 진행: `Assets/Models/Custom/`에 Wisp, Fireball, EnemyOrb, BossShieldMesh, Key (.obj/.mtl) + kaykit_palette.png(=mage_texture). 생성기 `C:\DungeonProto\genmodels.py`(색상표 8×4칸 UV, 세로 그라데이션). 크기: 투사체·보호막 지름 1(프리팹 Scale 그대로 메시만 교체), 도깨비불 폭 1·높이 1.3, 열쇠 높이 약 0.7
- 20-A 완료. OBJ 메시 이름이 default로 나와서 genmodels.py에 `g 이름` 줄 추가. 투사체 Trail은 Width 1·흰색 불투명이 원인이라 Width 0.3/0.35/0.4, 주황·보라 그라데이션(끝 알파 0), M_Trail(Particles/Unlit Additive) 안내. **20-B(장식)는 방 확장 뒤**, 사용자가 21단계를 먼저 하기로 함
- 21단계 사용자 결정 (2026-11-29): Bloom **은은하게**(Threshold 1, Intensity 0.8), **Vignette 0.3 + Tonemapping ACES**, **폭발 순간 조명 넣기**(모든 효과)
- 21-A Claude가 정한 것: Global Volume(Bloom scatter 0.7, Vignette smoothness 0.4), FlashLight.cs(효과 자식 Point Light, 켜질 때 최대 → (1-k)² 로 꺼짐) 값: FireballHit 주황 4/2/0.15, EnemyOrbHit 보라 3/1.5/0.15, AoeBlast 9/6/0.35, FloorBlastBoom 빨강 6/4/0.3, TeleportFlash 하늘 5/3/0.3, WeakSpark 노랑 4/3/0.2, ShieldBreak 10/5/0.4(색은 코드). 스킬 38 증빙: PooledEffect.SetColor(main.startColor + 조명색), BossShield.Break가 보스 조명 색(1페이즈 하얀 푸른빛, 2페이즈 초록)으로 깨짐 효과 색을 바꿈. 21-B = 스킬 증빙 문서(파일:줄)와 시연 영상 목록
- 21-A 완료. 겪은 문제: Shield의 Boss Light 칸 비움 → Break에서 오류 → 매 프레임 깨짐 효과(파티클 폭풍). 보스 머리가 너무 밝음 → BossLight (0,1.5,2.5), BossGlow Light 2·Emission 2로 해결
- **git 백업 (2026-11-29)**: 저장소 `C:\DungeonProto` (main, 첫 커밋 dc6626a, 720파일, .git 15MB). .gitignore = Library/Temp/Logs/UserSettings/Build/편집기 파일, 이 저장소만 core.autocrlf=false (Unity 줄바꿈 그대로). 원격(GitHub) 아직 없음 — GitHub Desktop이 설치돼 있어 Publish(Private) 방법을 안내함. 사용자 순서 결정: **백업 → … → 스킬 증빙 문서는 맨 마지막(8번쯤)**. 단계마다 커밋 권장
- **정리 완료 (2026-11-29)**: 파일명 PlayerAnimator.cs·BossRoomTrigger.cs로 수정(git mv, meta 유지), 스크립트 주석에서 ★ 단계 표시·지난 계획 주석 제거(코드 동일 확인), FireballData.fireDelay 삭제, 안 쓰는 것 삭제(TargetDummy, 머티리얼 7개, SampleScene·SampleSceneProfile, TutorialInfo·Readme). 빌드 테스트는 사용자가 필요 없다고 함. **앞으로 안내하는 코드에는 ★ 단계 표시를 넣지 않거나, 넣으면 다음 정리 때 지운다**
- **방 확장 명세 확정 (2026-11-29)**: `C:\DungeonProto\spec_expansion.md`. 방 1(20×30) → 방 2(30×30, 빠른 해골·가시) → 방 3(30×40, 단상·방패병·전부) → 복도 C 물약 → 보스방, 한 줄, 모든 방 "다 잡으면 열쇠", 입구 문 닫힘 + 체크포인트(죽으면 이 방 처음부터, 체력 가득, 클릭만), 물약 +40, 방 1도 LevelBuilder로 새로. 몬스터 체력 조금 더(빠른 60, 방패 140), 나머지 수치는 플레이 후 조정. 만드는 순서 E1~E8 (E8 = 20-B 장식), 그다음 안내서·보고서·증빙(맨 끝)
- **방 확장 진행 (2026-11-29~30, 모두 Editor 메뉴 `Dungeon/...`로 자동화)**
  - E1 LevelBuilder 방 목록 방식, E2 RoomManager(방마다)·RoomEntryTrigger·체크포인트(GameManager.GotoRoom, 개발용 R·2·3·4)·HealthPotion·HUD(방 N)·게임 오버 "클릭: 이 방 처음부터"(1 키 삭제), E3 빠른 해골 MeleeEnemy(Skeleton_Minion+Blade, Melee_1H_Attack_Chop의 MeleeHit 이벤트 58%, 공격 속도는 AttackSpeed 파라미터 = 0.62/windup), E4 바닥 가시 SpikeTrap(직접 만든 Spikes.obj, phase 0/0.5로 번갈아, 경고 2.5·솟음 2·내려감 3.5초, 깜빡임 1.5회/초), E5 방패병 ShieldEnemy(Rogue+Axe+Shield, 앞 ±60° 파이어볼 20%만, 상체 레이어 Shield, 1초 90° 회전), E6(LevelBuilder에 통합) 방 3 단상·계단(경사로 충돌)
  - 문 갇힘 문제: 복도에 NoMonsterZone(NavMeshModifierVolume Not Walkable, **Environment 레이어여야 굽기에 들어감**) + 입구 밖으로 되돌아 나가면 문 다시 열기(RoomManager·BossRoomTrigger)
  - 딱 붙어 쏘기: PlayerAttack 조준점이 1.5m 안·화면과 어긋나면 화면 정면, Projectile 첫 프레임 OverlapSphere
  - **E7 밸런스 (사용자 결정 2026-11-30)**: 첫 플레이 1분 57초·죽음 0 → 목표 **8~10분**. 방 길이 약 3배(방1 20×90, 방2 30×90, 방3 30×120, 보스 30×30; 30m 구역마다 몬스터 한 무리, 방1 9·방2 12·방3 16), 수치 중간 강화(몬스터 체력 1.5배·피해 1.3배, 파이어볼 0.55초·범위 7초·순간이동 4초, 플레이어 공격 애니 Speed 1.7), 보스 체력 1000 + 소환 도깨비불 3/4 + 빠른 해골 1/2(전부 잡아야 보호막 깨짐). 배치표는 Editor/DungeonSetupE7.cs. 플레이 기록 `[기록]`이 Editor.log에 남음(GameManager.Record, 에디터 전용)
  - 카메라 어깨 (1.0, 0.3, 0), 조준점 흰색+검은 테두리 30 굵게
  - **E7 재플레이(밸런스 확인)는 아직 안 함**
- **일시정지·설정 메뉴 (2026-12-03, 사용자 결정)**: ESC = 메뉴 열기/닫기(설정·확인 창에선 한 단계 뒤로), 계속하기/설정/게임 종료(확인 후 종료), 설정 = 마우스 감도(0.3~3배)·화면 밝기(Post Exposure -1~+1.5)·효과음·음악(0~1), PlayerPrefs 자동 저장. PauseMenu는 항상 켜진 바깥 오브젝트에, 화면은 자식 Menu. PlayerLook은 ESC 처리 안 함(메뉴가 닫혀 있을 때만 클릭으로 다시 잠금). 메뉴 Dungeon/일시정지·설정 메뉴 만들기
- **소리 (2026-12-03, 사용자 결정)**: 내 공격·몬스터·보스·환경/UI 효과음 전부 + 배경음악 2곡(던전·보스, 보스 깨면 끔) + 설정창 효과음·음악 따로. Kenney 다운로드는 사이트가 브라우저 확인 링크를 요구해 자동 다운로드가 보안 규칙에 막힘 → **임시 소리를 `tools/gensounds.py`로 합성**(Assets/Audio/Generated, 파일 이름 = SoundId). 진짜 소리는 나중에 사용자가 Kenney 팩을 받아 `Assets/Audio/Custom`에 같은 이름으로 넣고 메뉴 `Dungeon/소리 연결` 다시. 코드: Audio/SoundId·SoundLibrary·AudioManager(DontDestroyOnLoad, 목소리 24개 풀, 음악 2개 교차)·LoopSound(횃불). 2026-12-03 Kenney 4팩(CC0)을 받아 45개를 `Assets/Audio/Custom`에 넣음(원본 `downloads/`는 git 제외, 출처표 `sound_sources.md`). 나머지 효과음 10개·음악 2곡은 아직 합성 소리. **Custom 넣은 뒤 소리 연결 다시 누르기 + 들어 보기 대기**
- **시작 화면 (2026-12-03, 사용자 결정)**: 던전을 둘러보는 카메라(TitleCam, Cinemachine 우선순위 20 + TitleCameraOrbit) + "3D 던전 탈출!" + 부제목(제안) + 시작/설정/종료, 게임을 켤 때 + 탈출 뒤(GotoRoom(n, showTitle)). 같은 씬 위에 겹침, 시작 화면 동안 몬스터는 CanDetect로 못 알아챔, HUD 일부 숨김, 설정은 PauseMenu.OpenSettingsOnly 재사용. TitleScreen.ShowOnNextLoad는 RuntimeInitializeOnLoadMethod로 Play마다 초기화. 메뉴 Dungeon/시작 화면 만들기
- **E8 장식 (2026-12-03, 사용자 결정)**: 구역마다 벽을 따라 4~6개, 방별 테마(방1 서재·방2 창고·방3 무기고(단상 구역은 단상 위)·보스방 깃발만). 놓은 뒤 Renderer 경계로 벽·바닥에 맞춤, 바닥 장식은 Col 상자(Environment), Level/Decorations 아래 → NavMesh 다시 굽기(DungeonSetupE1.BakeAll). E7이 끝에서 E8도 자동 실행
- **보스 등장 연출**: 깨어날 때 이름 + "— 감옥을 지키는 해골 전사 —"(제안)가 0.6초 나타남·2초·1초 사라짐, 크게 시작해서 제자리로, 포효 흔들림을 0.5 세기로. 메뉴 Dungeon/보스 등장 연출 만들기
- **완성도 작업 (2026-12-03, 사용자 순서 1→5, 모두 코드만으로 실행 중 자동 생성, 메뉴 클릭 없음)**
  1. 타격감 HitFeedback: 피해 숫자(보통 흰·약점 노랑 크게·막힘 회색/"막힘"), 조준점 X(처치 빨강·약점 노랑), 히트스톱 0.03/0.06초(GameManager가 HitFeedback.HitStopUntil 동안 timeScale 0.05), 맞은 몬스터 0.3m 밀림(EnemyBase.Knockback, 방패에 막히면 없음)
  2. 길 안내 ObjectiveUI(GameManager.Start에서 Create): 화면 위 가운데 목표 문구(사용자 선택, 남은 수 포함, 보스바 있으면 아래로), 금색 화살표 + 거리(열쇠·출구 문·다음 방 입구·탈출), 입장 카드 "방 N — 이름" + "체크포인트 저장"(방 이름 마법사의 서재/창고/무기고 = 제안). **오른쪽 위 RoomStatus는 사용자가 임시라고 해서 실행 중 끔**
  3. 시작 화면에 "게임 방법" 창(조작 + 규칙) — DungeonTitleSetup에 포함
  4. 탈출 결과 화면: 걸린 시간(GameManager.playTime, 시작 화면·일시정지 제외), 죽은 횟수, 등급 S/A/B/C(제안 기준: S 8분·0회, A 12분·2회 이하, B 18분 또는 5회 이하)
  5. 화면 전환 ScreenFader(DontDestroyOnLoad 캔버스, sortingOrder 1000): 켤 때 검은 화면에서 밝아짐, GotoRoom = 0.4초 어두워짐 → 불러오기 → 0.6초 밝아짐
- **동굴 던전으로 개편 (2026-12-07, 사용자 결정)**: 직선 감옥 → **휘어진 동굴**. 구역마다 좌우로 번갈아 반타원처럼 휨(구역1 왼쪽 14m, 2 오른쪽 16m, 3 왼쪽 18m), 30m 칸마다 넓은 동굴 방(반폭 11/13/14) ↔ 좁은 목(반폭 4.5), 구역 사이 곧은 통로, 끝은 **둥근 보스 동굴(반지름 16, 가운데 z -337)** + 출구 통로. **열쇠·구역 사이 문 없음, 막힘 없이 자유 진행**(구역 다 잡으면 물약만), 체크포인트 4곳 그대로, 길 안내 그대로(화살표는 동굴 길을 따라 20m 앞을 가리킴), 배치 고정, 목표 8~10분 유지. 보스 동굴 입구·출구는 **바위 문**(Kenney gate-rock, GateDoor 그대로)
  - 에셋(CC0): **Kenney Modular Cave Kit**(벽·바닥·종유석·바위 문, 색은 **푸른 회색 variation-a**, 1.25배) + **KayKit Forest Nature Pack FREE**(바위 기둥·벽가 바위·자갈). 원본 zip은 `downloads/`(git 제외), 쓰는 것만 `Assets/Models/Cave`·`Assets/Models/Rocks`. 천장은 직접 만든 둥근 바위 메시(`Models/Generated/CaveCeiling.asset`, 어두운 색, 충돌 있음)
  - 코드: `LevelBuilder.cs` = 모양 계산만(CenterX/HalfWidth/CeilingAt/Inside/Forward/ZonePoint), 메뉴 **`Dungeon/동굴 던전 만들기`**(Editor/DungeonCaveSetup.cs + DungeonCaveLayout(몬스터 표) + DungeonCaveDecor(장식))가 전부 다시 만듦(시작 화면 포함, NavMesh 굽기, 저장). 옛 E1·E2·E4·E7·E8 메뉴 삭제. 벽은 테두리 선을 3.6m마다 따라 Kenney 벽(폭 5m)을 세움 + 충돌 상자, 기둥은 바위(충돌 0.6배), 횃불은 바닥에 세운 TorchStand 프리팹(KayKit torch + 기존 빛)
  - 장식 테마: 구역1 서재 / 2 창고 / 3 무기고(단상 칸 제외), 깃발 없음. 구역 이름(제안): 동굴 입구의 서재 / 버려진 창고 / 해골들의 무기고. 방 3 단상 = 솟은 바위(높이 2.5, 길이 10) + KayKit 계단 경사로 4m
  - BossController 장판 위치 검사를 원형으로, roomHalfSize = 반지름 16. 게임 오버 문구 "이 구역 처음부터"
  - **아직 Unity에서 한 번도 안 돌림** → 메뉴 실행 후 로그·모습 확인 필요
- **과제 제출 완료 (2026-12-07~08)**: 유튜브 영상(https://youtu.be/FyLdyTiG9nY, 동굴 전 버전 df1e1b7 = 브랜치 `video`) + 영어 설명 PDF(`submission/`, git 제외). 앞으로 할 일(PDF에 적은 것): 소리 마무리, 동굴 던전, 동굴 꾸미기·조명, 보스 패턴 추가, 영어 버전, 시작 화면 다듬기, 밸런스. **노트북에서는 Unity 테스트 불가** → 코드만으로 되는 일부터: 보스 돌진 → 영어 버전 → 시작 화면 → 소리
- **보스 돌진 패턴 (2026-12-08, 사용자 결정, Unity 테스트 전)**: 예고선 + 직선 돌진, 처음부터 장판·탄막·돌진 3개 무작위(3연속 금지), 벽에 부딪히면 약점 노출(아니면 바로 추격), 피해 25 + 밀려남. Claude가 정한 것: 예고 시간 = 탄막 예고와 같음(1초 / 2페이즈 0.7초), 방향은 예고 시작 때 고정, 빠르기 14·최대 14m, 벽 판정 = 보스 에이전트로 NavMesh.Raycast, 예고선 = 실행 중 만드는 LineRenderer 2개(흐린 빨강 바탕 + 차오르는 진한 빨강, 폭 2.4, 장판 테두리 재질 빌림), 달릴 때 Locomotion 애니 2.5배, 출발 소리 BossRoar·부딪힘 BossBlastBoom+floorBlastBoom 효과+흔들림 0.5(전용 소리 없음), 부딪힌 뒤 플레이어 쪽으로 돌아섬(약점이 앞에 있어서), 밀려남 = 옆 + 조금 앞 3m/0.3초(PlayerController.Push), 테스트 키 F4 = 지금 돌진. 수치는 BossData '돌진' 칸
- **영어 버전 (2026-12-08, 사용자 결정, Unity 테스트 전)**: 설정 창에 '언어' 줄(한국어 ↔ English 버튼), 기본은 항상 한국어(PlayerPrefs `settings.language`), 이름은 PDF와 같게(3D Dungeon Escape! / Prison Guardian). 코드: `UI/Loc.cs`(한국어 문장 → 영어 표, `Loc.T`·`Loc.F`, 여러 줄은 줄마다, 씬을 불러올 때 표에 있는 Text에 LocalizedText 자동 부착) + `UI/LocalizedText.cs`(언어 바뀌면 다시 씀, 다른 코드가 바꾼 글자는 안 건드림, Best Fit 켬). 언어 줄은 PauseMenu.BuildLanguageRow가 실행 중 '음악' 줄·'기본값으로' 버튼을 복사해서 만듦(메뉴 다시 누를 필요 없음, 아래 버튼 25 내림). 새 글자를 넣을 때는 Loc 표에 한 줄 추가. .meta 2개는 Claude가 직접 만듦(Unity 6 짧은 형식). 영어 문장은 Claude가 정함
- **시작 화면 다듬기 (2026-12-08, 사용자 결정, Unity 테스트 전)**: **왼쪽 정렬**(로고·부제목·버튼 4개 왼쪽 세로, 왼쪽만 어두운 가로 그라데이션 막), **그림 로고**(`tools/genlogo.py` → `Assets/UI/Title/logo_ko.png`·`logo_en.png`·`title_shade.png`, 돌 질감 글자 + 갈색 테두리 + 주황 불빛 + 주황 선, TitleScreen이 언어에 따라 바꿈), **버튼에 마우스 올리면 8% 커짐 + 왼쪽 주황 >**(MenuButtonFx, 소리 없음 — 전용 효과음 없어서), **창이 부드럽게 열림/닫힘**(PanelPop 0.15초, 85%→100% + 투명도; 게임 방법·일시정지 메인·설정·종료 확인 창. 메뉴 전체를 닫을 때는 바로 닫힘). 사용자 지적: 옛 둘러보기 카메라가 천장 위에서 돌아서 외곽선만 보였음 → TitleCameraOrbit를 **동굴 맨 앞 안쪽(높이 2.4, 길 가운데에서 오른쪽 2m)에서 첫 넓은 방(z -8)을 바라보며 좌우 6° 흔들림 + 1.5m 앞뒤**로 바꿈, 메뉴를 피하려 12° 왼쪽으로 돌림(제안, 실제로 보고 조정). 레이아웃은 DungeonTitleSetup(= 동굴 던전 만들기에 포함)이 만듦 → **메뉴를 다시 눌러야 보임**. PNG·폴더 .meta는 Unity가 처음 열 때 만듦 → 그때 커밋
- **소리 교체 (2026-12-08)**: 사용자가 받은 CC0 팩(Kenney Music Jingles, 80 CC0 creature SFX, Fire crackling, Dungeon Ambience; 원본 `downloads/`)에서 Claude가 숫자 분석(길이·높낮이 흐름)으로 골라 `tools/make_custom_sounds.py`로 `Assets/Audio/Custom`에 11개(보스 깨어남·포효·소환·죽음은 0.65~0.8배 느리고 낮게, 게임 오버 = 내려가는 징글 STEEL01, 탈출 = 올라가는 STEEL02, 경고 2개는 Kenney Interface, 횃불은 이음매 없는 반복, 던전 음악은 크기 키움). 보스 음악 = MintoDog Heavy Dungeon(CC0, 크기 줄임) → **이제 합성 소리 없음**. 데스크톱에서 메뉴 `Dungeon/소리 연결` 다시 눌러야 적용, .ogg .meta는 그때 커밋. 출처 `sound_sources.md`
- **공격 소리 교체 (2026-12-08, 사용자 선택)**: 쏘기 = thrusterFire_001(높이 1/0.92/1.08), 맞기 = impactSoft_heavy + fire-1 타닥, 방패 = impactMetal_heavy (make_custom_sounds.py의 attack_sounds). 방패에 막히면 맞는 소리 30%(ShieldEnemy.BlockedFrame)
- **동굴 넓히기·몬스터 무리 (2026-12-08, 사용자 결정)**: 방 폭 1.5배 + 칸 길이 30→40m, 보스 동굴 반지름 21(가운데 z -442), 몬스터는 칸마다 3~4마리 한 무리(칸 가운데, 사이 3m, 마릿수 그대로). Claude가 정한 것: 천장 +1m(7.5/7.5/9, 보스 10), 휘는 정도 1.3배, 넓어지는 구간 6m, 단상 위 해골 없앰(단상은 빈 언덕), 가시는 무리 앞 7~12m, 무리 앞줄 근접·뒷줄 원거리. 구역 사이 몬스터 금지 구역 삭제(보스 통로·출구만), 제자리 35m 넘게 멀어지면 귀환, 한 번 맞으면 끝까지 추격(EnemyBase)
- **난이도 (2026-12-08, 사용자 결정)**: 설정 창 "난이도 [보통/어려움]", 어려움 = 해골 체력 1.3배(도깨비불 제외)·보스 1.5배·피해 그대로. GameSettings.Hard, 게임 중 바꾸면 체력 비율 유지
- **구역 보상 강화 (2026-12-08, 사용자 결정)**: 구역을 다 잡으면 물약 옆에 마법서(UpgradeBook, 코드로 만든 상자 책) → 주우면 게임 멈추고 카드 3장 중 1장(UpgradeScreen, 코드로 만듦). 후보 6개: 갈래·관통·화상·터지는 파이어볼·불바다·연쇄 번개. 수치(제안)는 Combat/Upgrades.cs 한곳: 갈래 양옆 2발 10° 피해 50%, 관통 2마리, 화상 3초 0.5초마다 3, 터짐 반지름 2.5 피해 50%, 불바다 3초 0.5초마다 5, 번개 6m 2마리 피해 40%. 체크포인트로 다시 시작해도 강화 유지(static), 처음부터면 지움. 안 줍고 지나가도 뒤 구역에서 다시 시작하면 마법서가 다시 나옴. 작은 피해는 DamageInfo.quiet(밀림·소리·멈칫 없음, 주황 작은 숫자). 오른쪽 가운데에 가진 강화 목록. 개발용 F5 = 지금 강화 고르기
- **강화 2차 (2026-12-08, 사용자 결정)**: 마법서는 무리(칸)마다(한 판 10번, 마지막으로 쓰러진 자리, RoomManager가 처음 z로 칸 계산). 겹침 = 연발(2→3→4연발, 0.12초 간격, 두 번째부터 70%)·갈래(2→3→4갈래)·연쇄 번개(2→3→4마리)·화상(3→5→7), 최대 3단계, 나머지(관통·터짐·불바다·유도)는 한 번. 새 카드 유도(앞 30° 안 20m, 1초 90° 꺾임). Claude가 정한 것: 갈래는 가운데 1발 + 오른쪽·왼쪽 번갈아 10°(2갈래 = 가운데+오른쪽), 강화는 시작 화면으로 돌아갈 때만 지움(구역 1에서 죽어도 남음), 마법서가 겹치면 차례로 열림(OnTriggerStay)
- **난이도 4단계 (2026-12-08, 사용자 결정, 앞의 보통/어려움 2단계를 대체)**: 쉬움/보통/어려움/매우 어려움 = 몬스터 체력 0.7/1.2/1.6/2.2(도깨비불 포함), 받는 피해 0.6/1.0/1.3/1.7(PlayerHealth에서 곱함 = 몬스터·보스·가시 모두), 보스 체력 0.7/1.3/1.8/2.5. 기본 보통(PlayerPrefs settings.difficulty4). 시작 화면 "시작" → 난이도 버튼 4개 + 뒤로(시작 버튼 복사, 지금 난이도는 주황), 설정 창 버튼은 누를 때마다 다음 단계. 금색 화살표는 마법서가 있을 때만 가장 가까운 마법서를 가리킴(목표 문구는 그대로)
- **균형·성능 조정 (2026-12-08, 매우 어려움 플레이 후)**: 사용자 결정 = 강화 수치 낮춤(연발 뒤 발 50%, 갈래 옆 35%, 번개 30%, 화상 2/4/6), 뒤 구역 몬스터 체력↑, 보스 체력 1000→5000(데이터). Claude가 정한 것(제안): 구역 체력 배율 1.0/1.3/1.6(RoomManager.AreaHealth, 난이도와 곱함). 성능: 번쩍 조명 동시 8개까지(FlashLight), 피해 숫자 따로 Canvas + 최대 24개, 멈칫 0.15초에 한 번, 번개 선 한 프레임 6줄까지, 번개·터짐 피해는 quiet
- **조준 섞기·새 몬스터·강화 5단계 (2026-12-08, 사용자 결정)**: 몬스터 마법구는 쏠 때마다 앞을 내다보기 / 흩뿌리기 / 직선을 확률로(EnemyAim, 제안 40/25/35%, 흩뿌리기 3~8°, 내다보기 최대 1.2초; 원거리 해골·강령술사·도깨비불). 새 몬스터 3종(제안 수치는 각 스크립트 public 칸): **자폭 해골** BomberEnemy(빠른 해골 물려받음, 빠르기 1.35배·체력 0.5배, 2.5m에서 0.9초 깜빡+빨간 원 → 반지름 3.5 폭발, 나 30·몬스터 40, 죽을 때도 터짐), **저격 해골** SniperEnemy(원거리 물려받음, 13~22m, 4초마다 빨간 예고선 1.2초(마지막 0.3초 고정) → 빠르기 32·피해 25), **강령술사** NecromancerEnemy(원거리 물려받음, 3~4m 더 뒤, 5초마다 12m 안 다친 몬스터 최대 체력 25% 회복, 보라→초록 빛줄기, 체력 1.2배). 프리팹은 GroundEnemy/MeleeEnemy 프리팹 텍스트를 복사해 스크립트 guid만 바꿈. 몸 색은 EnemyBase.Tint(푸른/보라/붉은) + 작은 조명. 배치: 구역1 3/3/4(칸2에 자폭), 구역2 FFFF / FF저격R / 자폭F R강령, 구역3 SSFF / F자폭R저격 / SF강령W / S자폭저격강령. 강화: **모든 강화 최대 5단계** + 새 카드 마력 강화(피해 +15%/단계)·빠른 손(쿨타임 ÷(1+0.12×단계)). 연발 2~6(뒤 발 60%, 다 쏘는 데 0.3초 안), 갈래 2~6(옆 45%, 사용자 요청으로 한 칸 20°, 오른쪽·왼쪽 번갈아 20·20·40·40·60°), 관통 2~6, 화상 3×단계, 터짐 반지름 2.5+0.4·피해 50+10%, 불바다 3+0.5초·5+3, 번개 2~6마리 40%, 유도는 사용자 요청으로 약하게(앞 20+2.5°/단계 안, 1초에 40+10°/단계 꺾임 → 조준이 많이 빗나가면 못 맞힘). 구역 체력 배율 1.0/1.5/2.0. 보스 체력은 그대로(5000). **메뉴 `Dungeon/동굴 던전 만들기` 다시 눌러야 새 배치**
- **고친 것 (2026-12-14, 사용자 지적)**: 게임 방법 규칙을 4줄로 줄임(보스 쓰러뜨리고 탈출 / 무리 잡으면 마법서 / 빨간 바닥·선 피하기 / 죽으면 그 구역 처음부터), 조작에서 "누른 채 왼쪽 클릭 = 취소" 줄 삭제 → 메뉴 `동굴 던전 만들기`를 다시 눌러야 적용. 보스 보호막에 맞은 파이어볼은 화상·번개·터짐·관통 없음, 보호막 켠 보스는 번개·터짐·불바다 대상에서 뺌(UpgradeEffects.IsAlive). 마법서는 쓰러진 자리 아래 실제 바닥(Environment 레이캐스트) + 3m 안 NavMesh로 (전에는 높이 0 고정이라 단상 위에서 잡으면 바위 속에 묻힘)
- **긴장감 올리기 (2026-12-14, 매우 어려움 4분 51초·죽음 0 뒤 사용자 결정)**: 목표 시간은 5분도 괜찮고 긴장감만. 무리 3~4 → 5~6마리(구역1 5/5/5 — 맨 처음 무리는 원거리 5마리, 도깨비불 없음(사용자 요청), 구역2 5/6/6, 구역3 6×4 = 56마리, 앞줄 = 절반 올림, 3m 간격). 보스는 "걸리는 시간은 비슷, 기믹(약점)을 잘 하면 좋게": 체력 5000→7000, 공격 간격 2.5/1.6→2.0/1.3, 약점 배율 2→3 (Claude 계산: 지난 판 약점 피해 약 45%). 메뉴 `동굴 던전 만들기` 다시
- **난이도 불러오기 버그 (2026-12-14)**: 저장된 난이도를 PauseMenu.Awake에서만 불러와서, 보스·몬스터 Awake가 먼저 돌면 "보통" 체력으로 시작(보스는 바가 52%로 보이고 첫 타에 75% 소환) → GameSettings에 BeforeSceneLoad로 값 먼저 읽기. 그 전의 매우 어려움 기록은 몬스터 체력이 보통 기준이었을 수 있음
- **자폭·보스 패턴 조정 (2026-12-14, 사용자 결정)**: 자폭 해골은 잡히면 쓰러진 자리에 빨간 원 + 1초 깜빡인 뒤 폭발(deathFuseTime), 스스로 불붙어 터질 때만 바로. 보스 돌진 예고 1.6초(2페이즈 1.2초, BossData.chargeTelegraph), 앞 60%는 플레이어를 따라 방향을 다시 정하고 그 뒤 고정(선이 진해짐) → 벽 유도. 장판 경고 1.2/0.9 → 1.8/1.4초, 터질 때 높이 4m 주황빛 불기둥(FloorBlast가 안쪽 원기둥을 복사해 세움, fadeTime 0.45) — 판정은 원래부터 높이 무시(점프로 못 피함)
- **전용 소리 8개 (2026-12-14, Claude가 고름)**: SoundId 맨 뒤에 SniperAim·SniperShot·BomberFuse·BomberBoom·NecroHeal·ChainZap·BossChargeHit·BookPickup 추가(번호 밀림 방지). `python tools/make_custom_sounds.py new`로 이 8개만 만듦(출처 sound_sources.md). 번개 소리는 0.08초에 한 번. 메뉴 `Dungeon/소리 연결` 다시 눌러야 들림, .ogg.meta는 그 뒤 커밋
- **원거리 해골 공격 우선 (2026-12-14, 사용자 요청)**: 공격 동작(저격은 조준) 중에는 거리가 벗어나도 끝까지 쏘고 이동(GroundEnemy.Busy). 거리 맞추러 가는 중에도 공격 타이머가 돌고, 쏠 때가 됐고 보이고 유지 거리 + 6m 안이면 멈춰서 쏨(원거리·저격·강령술사 모두)
- **마법서 모델 (2026-12-14)**: `tools/genspellbook.py` → `Assets/Resources/Spellbook/Spellbook.obj`(+mtl, 색상표 복사본). 닫힌 두꺼운 책: 진홍 표지·크림 종이·어두운 보라 책등·금 모서리/띠/걸쇠·앞표지 주황 보석, 폭 0.52 × 깊이 0.42 × 두께 0.15 (게임에서 1.2배). UpgradeBook이 Resources.Load로 불러 URP Lit + 색상표 + 은은한 Emission 재질을 코드로 입힘, 못 찾으면 옛 상자. obj·폴더 .meta는 Unity가 열 때 만듦 → 그때 커밋
- **동굴 꾸미기·조명 (2026-12-14, 사용자 결정 = 구역마다 다른 색 / 빛나는 수정 + 버섯(직접 만든 모델) / 조금 더 어둡게 + 빛 대비 / 떠다니는 먼지·불티 + 횃불 불티)**: `tools/gencavedeco.py` → `Models/Generated/Crystal.obj`(육각 수정 7개 덩어리, CrystalMat)·`Mushroom.obj`(버섯 6개, StemMat/CapMat). `Editor/DungeonCaveGlow.cs`(동굴 던전 만들기가 부름): 칸마다 양쪽 벽가에 큰 수정(조명 세기 3·거리 8, 충돌 0.6배) + 작은 수정, 버섯 무리 3(조명 없음), 단상 칸은 버섯만, 보스 동굴 수정 4·버섯 4. 구역별 머티리얼 M_Crystal_1~4·M_MushroomCap_1~4(Emission, Cull Off). 횃불 빛 = 구역 색·세기 5→6, TorchStand에 불티 파티클(M_Trail). `Scripts/World/CaveAmbience.cs`(씬 루트 CaveAmbience): 구역 색표 Themes 한곳(구역1 따뜻한 주황·청록 수정 / 2 차가운 파랑 / 3 보라 수정·초록 버섯 / 보스 빨강), 플레이어 위치로 주변광·안개를 천천히 바꿈(주변광 예전 0.39,0.33,0.26 → 약 0.27,0.22,0.17), 플레이어 둘레 26×7×26m 먼지·불티 파티클. 모든 수치 (제안). **메뉴 `동굴 던전 만들기` 다시 눌러야 보임**, OBJ·머티리얼 .meta는 그 뒤 커밋
- **테스트 대기 중인 메뉴 순서**: 소리 연결 → 시작 화면 만들기 → 보스 등장 연출 만들기 → E8 장식 배치 (그다음 E7 밸런스 재플레이)
- 남은 일 목록(2026-11-29 사용자에게 안내): 백업(git), 21-B 증빙 문서, 빌드 테스트, 정리(파일명 오타), 방 확장 설계 → LevelBuilder·NavMesh·조명 → 20-B 장식, unity_guide.md 갱신, 보고서(에셋 출처)
- 11단계 안내에서 정한 것 (제안): 도깨비불마다 Point Light 하나(33FFE0, 세기 3, 거리 9), 위치 (0,4,-9), 날 수 있는 범위는 컴포넌트 칸(roomCenter, roomHalfSize (9,14), maxY 4.55), 벽은 SphereCast 후 X·Z 따로 미끄러짐, 체력바 0.8 위 폭 60
- 안내 방식: 단계마다 클릭 위치·코드 전체·확인 체크리스트·"잘 안 될 때" 표. 스크립트는 **파일 전체를 바꿔 넣게** 안내 (사용자가 저장을 잊은 적 있음 → "저장" 강조)
- 지금 씬 구성: `Room1`(Collision 큐브 + Visual KayKit, NavMeshSurface: Current Object Hierarchy / Environment / Physics Colliders), `Player`(Tag Player, CharacterController, Body/Nose/CameraTarget/Staff/StaffTip, PlayerController·PlayerLook·PlayerFader·PlayerAttack·PlayerHealth·ImpulseSource), `PlayerCam`(Cinemachine 3 Third Person Follow + Impulse Listener), `HUD`(Canvas), `Pools`, `AoeIndicator`, `Enemies`(GroundEnemy ×2 at (±5,0,-10)), `Test`(과녁 3개, 나중에 삭제)
- 스크립트: Player/ PlayerController, PlayerLook, PlayerFader, PlayerAttack, PlayerHealth, PlayerData, CameraData · Combat/ DamageInfo(+IDamageable), FireballData, AoeData, Projectile, TargetDummy, AoeIndicator · Pool/ SimplePool, PooledObject, PoolManager, PooledEffect · UI/ HUD, SkillSlotUI · Enemies/ EnemyBase, GroundEnemy, GroundEnemyData
- 안내서(unity_guide.md)와 달라진 점 (Claude가 정함, 안내서는 아직 안 고침)
  - 몸 방향은 Camera.main 대신 `PlayerLook.Yaw`를 읽음 (PlayerLook은 `[DefaultExecutionOrder(-100)]`, CameraTarget 회전은 LateUpdate). `PlayerLook.CanAct` = 마우스 잠근 그 클릭은 공격으로 안 침
  - 반투명: 머티리얼 두 개 바꿔 끼우기 (`M_Player_Faded`, A 80)
  - 풀 이름: fireball, fireballHit, teleportFlash, aoeBlast (안내서의 smallExplosion 등과 다름). `Projectile.Launch(dir, speed, damage, range, hitEffectPool)` — 효과 풀을 쏘는 쪽이 넘김. SimplePool이 PooledObject 자동 부착, 확인용 Total/Active Count 표시
  - 효과 파티클: Stop Action = Callback + PooledEffect
  - 범위 폭발: 원 테두리 LineRenderer(코드로 cos/sin), 안쪽 납작한 Cylinder(Unlit 투명). 방 밖 방지는 "아래로 레이 → 바닥 없으면 플레이어 쪽으로 1m씩 당김". 4m 높이는 OverlapCapsule 후 bounds.min.y로 거름
  - HUD: Legacy Text (TMP 기본 글꼴은 한글 없음), 막대·덮개는 localScale(Pivot 0), 가장자리 빨강 그림은 코드로 생성(MakeVignetteSprite). 테스트 키 K(10 피해)·L(회복), 에디터 전용
  - 카메라 흔들림(Impulse)을 10단계가 아니라 9단계에 넣음: Rumble, 0.25초, Default Velocity (0.15, 0.15, 0) (제안)
  - 몬스터 번쩍임은 머티리얼 색 직접 변경 (MaterialPropertyBlock 아님). 죽음은 지금 옆으로 쓰러짐 + 2초 뒤 Destroy (18단계에서 래그돌)
  - 임시 지팡이 Cylinder (0.55, 0.85, 0.25) 회전 X 20, StaffTip (0.55, 1.46, 0.47). 휘두르는 동작 없음
  - 순간이동 효과의 번쩍 빛, 범위 폭발 바닥 고리·빛, 파이어볼 꼬리는 21단계로 미룸
- 사용자가 겪은 문제: 투명 충돌 큐브 숫자 오타(Mesh Renderer 잠깐 켜서 찾음), 스크립트 저장 안 함, 인스펙터 칸 비움(UnassignedReference), 프리팹 이름이 `OriginalPrefab`으로 저장됨, Projectile Hit Mask를 Nothing으로 둠, HDR 색 창에는 Hex 칸이 없음(RGB로 입력)

## 8. 테스트 방법 (프로토타입)
- node는 PATH에 없다. Bash에서 `export PATH="/c/Program Files/nodejs:$PATH"` 후 사용. 크롬은 `C:\Program Files\Google\Chrome\Application\chrome.exe`
- 문법 검사: `<script type="module">` 내용을 뽑아서 `node --check`
- 로직 테스트는 렌더링 없이 `animate` 대신 고정 dt로 게임 갱신만 돌리는 `sim(초)` 함수를 쓰면 빠르고 결과가 일정하다 (헤드리스는 그리기가 느려서 게임 시간이 실제보다 덜 흐름)
- 자동 동작 테스트: 크롬 헤드리스
  - 테스트용 **복사본**을 scratchpad에 만든다. `animate();` 줄 뒤에 테스트 스크립트를 끼우고, 아래처럼 바꾼다.
    - `Input.isLocked = () => true`
    - `setTimeout`으로 상황을 만들고 상태를 기록
    - `requestAnimationFrame(animate)` → `setTimeout(animate, 16)` (헤드리스에서는 rAF가 안 돎)
  - 실행
    ```
    chrome --headless=new --use-angle=swiftshader --enable-unsafe-swiftshader --virtual-time-budget=<ms> --dump-dom
    ```
    결과는 `<pre>`로 출력해서 확인한다.
  - 스크린샷은 rAF를 그대로 두고, 상황 설정 코드를 `animate();` **앞에** 넣어서 `--screenshot`으로 찍는다.
  - 조명이 많아서 헤드리스는 느리다 (실제 시간 1~3분). 타임아웃을 넉넉히, 또는 백그라운드로 실행한다.
- **조작감은 자동 테스트로 확인할 수 없다.** 사용자에게 직접 플레이를 요청한다.

## 9. 알려진 주의점
- Windows에서 Shift 5번 연속 → 고정 키 창이 뜬다 (윈도우 설정에서 끄기).
- ESC 직후 바로 클릭하면 크롬이 마우스 잠금을 거절할 수 있다 (1초 뒤 다시 클릭).
- 프로토타입 조명이 16개라 느린 PC에서는 끊길 수 있다.
  - Unity에서는 URP Rendering Path를 **Forward+**로.
