# 프로젝트 개요
- 프로젝트명: allike
- 쿼터뷰 탑다운 슈터 (디아블로형 ARPG로 시작해 2026-12-01 슈터 조작으로 전환)
- Unity 6000.6.1f1 / URP 17.6, MacBook Air (Apple Silicon) 개발. 칩 내장 GPU이고 팬이 없어 열이 쌓이면 성능이 떨어진다 → 그래픽 설정은 가볍게 유지 (60fps 상한, SSAO 끔, 그림자 2단계 30m)
- 1인 개발, 바이브코딩으로 진행 중

# 환경
- 입력: Input System (신형) 사용 — 레거시 `Input` 클래스 사용 금지
- 카메라: 슬라이스 단계에서는 자체 `TopDownCameraFollow` 스크립트 사용. Cinemachine은 슬라이스 완성 후 교체 검토
- 이동: NavMesh (AI Navigation 패키지) 기반, CharacterController 미사용
  - 몬스터: NavMeshAgent 경로 추적
  - 플레이어: WASD 직접 이동 (`NavMeshAgent.Move`). 벽은 NavMesh 경계가 막고, 몬스터와의 몸 충돌은 `SphereCast`로 처리. 몸은 항상 커서 방향
- 에디터 조작: Unity MCP 서버로 Claude가 에디터를 직접 조작
- UI: TextMeshPro (Essentials 임포트 완료, `Assets/TextMesh Pro/`). 기본 폰트 LiberationSans에 **한글 글리프가 없어 UI 문구는 영어로** 쓴다 (한글 쓰면 □로 나옴)

## 조작 (InputSystem_Actions의 Player 맵)
| 액션 | 바인딩 | 동작 |
|---|---|---|
| Move | WASD / 방향키 / 패드 왼쪽 스틱 | 카메라 기준 직접 이동 (W = 화면 위쪽) |
| PointerPosition | 마우스 위치 | 조준. 캐릭터가 항상 이쪽을 바라봄 |
| FireGun | 좌클릭 (누르고 있으면 연사) | 히트스캔 사격. 자동 소총은 누르는 동안 9.75발/초 |
| MeleeAttack | 스페이스 | 근접 범위 공격 |
| Reload | R | 재장전 |
| Look | 마우스 이동량 | [1인칭] 좌우 = 몸 회전, 위아래 = 고개 (±85°) (템플릿 액션 재사용, 패드 스틱 감도는 미조정) |
| ToggleView | V | [1인칭 시험판] 쿼터뷰 ↔ 1인칭 전환 |
| Walk | 왼쪽 Shift (누르는 동안) / 패드 왼쪽 스틱 누르기 | 걷기 (4.1m/s). 걷기 퍼짐이 적용됨 |

- 템플릿에 원래 있던 `Attack`(좌클릭)·`Jump`(스페이스)·`Sprint`(Shift) 액션은 같은 키를 쓰지만 코드에서 읽지 않으므로 무시해도 됨

# 폴더 구조
```
Assets/
├── Scripts/
│   ├── Core/       Health, IDamageable, FrameRateLimiter(static, 60fps 상한)
│   ├── Player/     PlayerInputReader, PlayerMover, PlayerSkillCaster,
│   │               PlayerGunner, PlayerStats(SO), PointerPicker(static), PlayerViewMode, WeaponHolder
│   ├── Combat/     SkillData(SO), SkillExecutor, GunData(SO), HitscanShooter(static), HitscanTracer, HitZone(부위 표시 + BodyPart enum)
│   ├── Enemy/      EnemyStats(SO), EnemyBrain, EnemyAttacker, EnemyGunner, SightCone(static)
│   ├── Camera/     TopDownCameraFollow, FirstPersonCameraFollow
│   ├── Stage/      StageDirector, StageOrder(static, 빌드 순서 상수)
│   └── UI/         AmmoHud, StageHud, HealthHud, TitleMenu, CrosshairHud
├── Data/           SO 인스턴스(.asset) — Player/, Enemy/, Skills/
├── Prefabs/        Player, Enemy_Grunt, MainCamera, UI, StageDirector (뒤 셋은 모든 스테이지 공용)
│                   Player·Enemy_Grunt는 자식 `Tracer`(LineRenderer + HitscanTracer)에 예광선을 둔다
│                   Player는 자식 `Weapon`(기준점) > `Rifle`(프리미티브 소총, 판정·그림자 없음) > `Muzzle`(총구 끝)
│                   Enemy_Grunt·Player 몸은 루트에 메시·콜라이더 없이 자식 Head(구)·Body(상자)·Leg_L/R(상자), 각각 HitZone. 적만 판정 없는 Eye_L/R (2026-12-03)
├── Scenes/         Title, Stage1, Stage2, Stage3 (빌드 설정 0번 = 타이틀, 1번부터 스테이지 순서). 스테이지는 같은 이름 폴더에 각자의 NavMesh 에셋
├── Settings/       URP 설정 (PC_RPAsset·PC_Renderer. 2026-12-03 발열 줄이기: SSAO 끔, 그림자 4단계 50m → 2단계 30m)
├── Input/          InputSystem_Actions.inputactions
├── Materials/      구분용 단색 머티리얼 (M_Tracer·M_TracerEnemy·M_EnemyEye는 URP Unlit, 적 예광선은 붉은색, 적 눈은 노랑, M_Gun은 어두운 회색 Lit)
├── TextMesh Pro/   TMP Essentials (자동 생성, 직접 편집 금지)
├── Editor/TemporaryGeneratedScripts/   임시 에디터 스크립트 전용
└── Plugins/        MCP 플러그인
```
- 네임스페이스는 Scripts 하위 폴더와 1:1 대응: `Allike.Core`, `Allike.Player`, `Allike.Combat`, `Allike.Enemy`, `Allike.CameraSystem`, `Allike.Stage`, `Allike.UI` (`Allike.Camera`는 `UnityEngine.Camera`와 충돌하므로 사용 금지)
- Assembly Definition은 슬라이스 단계에서 사용하지 않음

## 레이어
| # | 이름 | 용도 |
|---|---|---|
| 8 | Enemy | 몬스터. 플레이어 스킬·탄의 타격 대상. 몬스터 탄은 통과 (아군 사격 없음) |
| 9 | Player | 플레이어. 몬스터 공격·탄의 타격 대상이자 자기 레이캐스트에서는 제외 |
| 10 | Weapon | 손에 든 총 모델(보여주기 전용, 콜라이더 없음). 1인칭에선 무기 카메라만 그림 |

# 코딩 컨벤션
- C# 네이밍은 Unity 표준 컨벤션 따르기 (PascalCase 클래스/메서드, camelCase 필드)
- 네임스페이스: `Allike.<기능>` (예: Allike.Player, Allike.Combat)
- MonoBehaviour는 얇게, 로직은 일반 C# 클래스/ScriptableObject로 분리
- 아이템/스킬/몬스터 스탯 등은 하드코딩 대신 ScriptableObject로 분리
- 매직 넘버 대신 상수나 설정값으로 관리

# 설계 원칙
- **ScriptableObject**: 인스턴스 간 공유되는 정의/튜닝값 (최대 HP, 속도, 데미지, 쿨다운, 탄약 등)
- **MonoBehaviour**: 씬 오브젝트에 붙어야 하거나 Unity 라이프사이클이 필요한 것 (입력, 이동, NavMeshAgent 조작, 현재 HP·탄약 등 인스턴스 상태)
- **일반 C# 클래스**: Unity 오브젝트 없이 동작하는 로직 (예: `SkillExecutor`, `HitscanShooter`, `PointerPicker`)
- 데미지는 `IDamageable` 인터페이스를 통해서만 전달. `Health`는 HP 보관 + `OnDamaged`/`OnDied` 이벤트만 발행하고 사망 처리는 구독자가 결정
- 공격 방식은 두 가지
  - **범위 근접**: 시전자 주변 원형 히트 (`Physics.OverlapSphere`). `SkillData` + `SkillExecutor`. 플레이어 근접과 몬스터 공격이 같은 코드를 공유
  - **히트스캔 사격**: 3D 레이캐스트 (2026-12-03부터). 쿼터뷰 플레이어·몬스터는 몸 중심 높이에서 수평으로 조준하고, 1인칭 플레이어는 눈(카메라)에서 시선 방향(고개 위아래 포함)으로 쏜다. 쏘는 점은 호출하는 쪽이 정해 `HitscanShooter.Fire`에 넘긴다 (보통 `MuzzlePosition`). `GunData` + `HitscanShooter`(퍼짐·판정·예광선). 플레이어(`PlayerGunner`, 커서 방향)와 몬스터(`EnemyGunner`, 플레이어 방향)가 같은 코드를 공유. 벽·장애물에 막히고 `HitscanTracer`가 예광선을 보여줌
  - **플레이어 총 = 소총 `Gun_Rifle`** (2026-12-02, 발로란트 밴달 근사. 이름은 원작 고유명 대신 Rifle): `GunData.IsAutomatic`이면 누르는 동안 연사. 연사 속도가 프레임 경계에 깎이지 않게 쿨다운 넘친 시간(최대 1프레임)을 다음 발로 넘김 (실측 9.69발/초, 넘기지 않으면 8.6)
  - **연사 퍼짐**: `PlayerGunner`가 이번 연사 발수(`shotsInSpray`)를 세고 `GunData.GetSprayExtraAngle`이 추가 퍼짐을 정함. 1~3발은 첫 발 정확도(0.25°), 4발째부터 +0.4°씩, 최대 +2.5° (2026-12-03 반동 도입으로 +1°/최대 6° → 축소). 이동 퍼짐에 더해진다. 마지막 발 뒤 '발사 간격 × 1.5'(0.15초)가 지나면 회복 시작, 최대에서 0.4초 만에 0으로 → 놓으면 곧 첫 발 정확도로 돌아온다
  - **반동** (2026-12-03, 1인칭 전용): `GunData.recoilPattern`(연사 n번째 발 직후 시선이 튀는 양, x = 오른쪽 / y = 위)대로 매번 같은 모양으로 튄다. `PlayerGunner`가 쏠 때마다 `PlayerMover.AddRecoil`, 마우스 시선과 따로 `recoilOffset`에 쌓이고 `LookRotation`에 더해져 화면과 다음 탄이 같이 올라감 → 마우스를 내려 잡는 연습. 놓으면 연사 퍼짐과 같은 때(마지막 발 + 0.15초)부터 `recoilRecoverySpeed`(20°/초)로 반동만 0으로 돌아옴 (잡느라 내린 마우스는 그대로라 화면이 그만큼 아래로 감 — CS·발로란트와 같음). 패턴 인덱스는 `shotsInSpray`라 짧게 끊어 쏘면 앞쪽으로 돌아감. 쿼터뷰에선 반동 없음
  - 소총 패턴(근사, 발로란트 패턴 수치 미공개 — 글로 된 설명 "처음 몇 발은 위로, 이후 좌우(왼쪽 먼저)"에 맞춤): 1발 정확 → 2~9발 위로 누적 약 6° → 10~17발 왼쪽으로 서서히 -3.5°까지 → 18~25발 오른쪽으로 +1.0°까지 (위로는 거의 안 감), 25발 누적 약 (1.0°, 7°). 좌우 폭은 2026-12-03 "좌우 길이를 조금 더" 요청으로 1.5배 (-2.3° → -3.5°). 좌우는 한 방향 8발(약 0.8초)씩 가속했다 감속하며 넘어감 (2026-12-03 "좌우 전환이 너무 빠르다" 피드백으로 4발마다 꺾이던 것을 늘림)
  - **부위별 데미지** (2026-12-03): 적은 머리·몸통·다리 콜라이더가 따로 있고 각각 `HitZone`이 부위를 표시. `HitscanShooter`가 맞은 콜라이더의 부위로 `GunData.GetDamage`(머리 `headDamage` / 몸통 `damage` / 다리 `legDamage`)를 고름. `HitZone`이 없는 콜라이더(플레이어 캡슐)는 몸통. Health는 루트에 있고 `GetComponentInParent`로 찾음. 근접(`SkillExecutor`)은 콜라이더가 여러 개여도 대상당 한 번만 때리고, 버퍼는 대상 수 × 4로 잡음
  - **적 몸 치수** (발로란트 수치 미공개라 사람 비율 근사, 루트 = 바닥 +1m): 키 1.83m, 다리 0~0.85m(두 다리 각 0.18×0.22), 몸통 0.85~1.53m(폭 0.5 × 두께 0.3), 머리 지름 0.3m(중심 1.68m). 1인칭 눈높이(+0.7m = 머리 속 눈 위치)라 수평 조준이 곧 머리 높이, 쿼터뷰 사격(바닥 1m)은 몸통. 머리 정면에 노란 Unlit 눈 2개(판정 없음, 그림자 없음)로 보는 방향 표시 — 1인칭에선 잘 보이고 쿼터뷰에선 거의 안 보임
  - **플레이어 몸도 같은 치수** (2026-12-03): 부위별 `HitZone`도 달려 있지만 몬스터 총은 부위 무관 10이라 지금은 차이 없음. 눈은 없음. 1인칭에서 숨기는 몸은 `PlayerViewMode.bodyRenderers`에 네 부위를 넣어 둠 (루트엔 렌더러 없음)
  - **이동 반지름 0.3** (2026-12-03, 0.5 → 0.3): NavMesh 굽기용 에이전트 타입 Humanoid(`ProjectSettings/NavMeshAreas.asset`)와 Player·Enemy_Grunt의 NavMeshAgent 반지름이 모두 0.3. 스테이지 3개 다시 구움 → 벽에서 0.3~0.4m까지 붙는다. 플레이어 몸 막기 SphereCast도 이 반지름이라 적과 중심 0.5m까지 붙음. 굽기 높이·경사는 그대로(2m, 45°)
  - 몬스터 총은 연사 퍼짐 없음 (`EnemyGunner`가 추가 퍼짐 0을 넘김). `Gun_Pistol`은 지금 안 쓰지만 되돌릴 때를 위해 남겨 둠
  - **이동 중 탄 퍼짐** (2026-12-02 발로란트식 3단계로 변경): 속도 비율(`PlayerMover`/`EnemyBrain.NormalizedSpeed`, 달리기 최고 속도 기준)로 `GunData.GetSpreadAngle`이 구간을 고르고, 그 각도를 반지름으로 하는 원뿔 안에서 위아래·좌우 고르게 무작위로 틀어짐 (2026-12-03 좌우만 → 원뿔. `Random.insideUnitCircle`). 27.5% 이하 = 정지 퍼짐(완전히 서지 않아도 정확), 65% 이하 = 걷기 퍼짐, 그 위 = 달리기 퍼짐. 플레이어 0°/3°/15°, 몬스터 4°/12°/25° (몬스터 순찰 1.6m/s는 걷기 구간)
  - **몬스터 사격**: Chase·Attack 상태에서 쏜다 (가까우면 근접과 병행). 탄은 `GunData.StartingTotalAmmo`(5발)뿐이고 재장전·보충 없음. 교전 시작 후 첫 발은 쿨다운의 50~100% 무작위 지연(일제 사격 방지), Patrol 동안은 쿨다운이 흐르지 않음. 퍼짐 없이 쏜 레이가 플레이어에 닿을 때만 쏜다 (벽 너머로 탄 낭비 방지)
- 몬스터 AI는 `EnemyBrain` 단일 상태 머신: Patrol → Chase → Attack → Dead
  - **순찰(Patrol)**: 무작위 방향으로 `PatrolLegDuration`(2초)씩 느리게 걷고 방향을 바꾸기를 반복 (멈춤 없음). 목적지는 '순찰 속도 × 2초' 앞이고 `NavMesh.Raycast`로 벽 앞까지 자름. 벽에 바로 막히는 방향은 최대 8번 다시 뽑음. 배치 위치(`Start`에서 NavMesh 위로 잡음)에서 `PatrolLeashRadius`(6m)보다 멀어지면 다음 방향은 배치 위치 쪽 ±60° 안에서 뽑음 → 방 밖으로 흩어지지 않음 (실측 평균 4.3m, 최대 8.4m). 첫 구간 길이는 무작위라 모두 같은 박자로 돌지 않음. 추적을 포기하면 순찰로 복귀해 서서히 배치 위치로 돌아옴
  - **발견**: 눈앞 부채꼴 시야만 (`SightCone`: 거리 20m + 시야각 135° + 벽에 가리지 않음). 순찰 중엔 걷는 방향이 시선이라 등 뒤로 몰래 접근 가능 (2초마다 방향이 바뀌니 타이밍 싸움). 시선은 `EnemyStats.SightMask`(Default+Player)로 판정해서 다른 몬스터 뒤의 플레이어도 보임
  - **추적**: 일단 발견하면 거리만 봄 (포기 25m). 모퉁이로 숨어도 쫓아오고 우회는 NavMesh가 처리
  - Attack(멈추는 거리)은 탄에 따라 바뀜: 탄이 남았으면 `ShootRange`(10m) 안 + `EnemyGunner.HasLineOfFire()`일 때 멈춰서 사격, 다 쓰면 `AttackRange`(2m)까지 다가가 근접. 사격 중 플레이어가 기둥 뒤로 숨으면 다시 Chase
  - **맞으면 시야·거리와 무관하게 경계**되어 끝까지 추적 (없으면 등 뒤·시야 밖에서 일방적 저격이 가능해짐)
  - **각 지키는 적** (2026-12-02, 각 쪼개기 연습용): `EnemyBrain.holdsAngle`(배치별 체크박스)을 켜면 절대 움직이지 않는다. 씬에 놓인 회전(파란 화살표)이 지키는 각이고, 같은 부채꼴 시야로 발견한다
    - 발견하면 제자리에서 돌아서 쏜다 (상태 머신·사격 규칙은 그대로, 이동만 없음). 정지 상태라 퍼짐은 항상 최소(±4°)
    - 시야에서 사라지면 **마지막으로 본 곳을 계속 겨눔** (벽 너머로 따라 돌지 않음 → 같은 각 재피크는 불리). 맞으면 쏜 쪽으로 돌아섬. 25m 밖으로 멀어지면 원래 각으로 돌아섬
    - 탄 5발을 다 쓰면 2.5m 안에 붙은 플레이어만 근접으로 때린다. 회피 우선순위 0이라 다른 몬스터가 비켜 가서 자리에서 밀리지 않음
    - 배치 유형: **완전 코너**(문 바로 옆 벽에 붙어 문을 겨눔 — 문 밖에선 안 보이고 들어서면 3m 앞) / **엇각**(기둥·엄폐물 뒤, 방 구석 벽을 따라 10m 이상 옆 등 입구에서 기본으로 안 보는 자리)
- 플레이어 몸의 회전은 `PlayerMover`만 건드린다 (커서 조준). `PlayerGunner`는 발사 방향만 계산
- 플레이어 이동은 발로란트 근사 (2026-12-02): 가속과 감속을 나눈다. 입력 방향 성분만 `Acceleration`으로 올리고, 옆·뒤로 남은 관성과 키를 뗐을 때는 `Deceleration`으로 죽인다 (`PlayerMover.StepVelocity`)
  - 맞춘 것: 달리다 서기 0.167초(발로란트 측정 0.17), 정확해지기 0.117초(0.10~0.11), 걷기 = 달리기의 약 61%. 출처는 Riot 개발자 측정값을 인용한 3자 글이라 원문 미확인
  - 정한 것(수치 미공개): 달리기 6.75m/s(흔히 도는 값), 출발 0→최고 0.1초. 좌↔우 완전 전환 0.27초. 반대 키로 멈추기(카운터 스트레이핑)가 키 떼기보다 0.01초 빠른 차이는 재현하지 않음
  - 앉기·점프는 제외 (평평한 맵 + 수평 히트스캔 구조와 안 맞음)
- **1인칭 시험판** (2026-12-02, 채택 여부 미정): V로 쿼터뷰 ↔ 1인칭 전환. 고른 시점은 static으로 기억해 스테이지 이동·재시작에도 유지 (게임을 새로 켜면 쿼터뷰)
  - `PlayerViewMode`(Player)가 현재 시점을 갖고 `OnViewModeChanged`를 발행. 직접 하는 일은 커서 잠금과 몸 숨기기(`ShadowsOnly`, 그림자는 남김)뿐. 예광선이 Player 레이어라 카메라 cullingMask로 숨기지 않음
  - 1인칭이면 `PlayerMover`는 마우스 이동량 × `PlayerStats.FirstPersonLookSensitivity`(0.12°/px)로 좌우는 몸을, 위아래는 고개(`lookPitch`, ±85°)를 돌린다. 몸은 기울이지 않고 `LookRotation`/`LookDirection`/`EyePosition`으로만 알린다. WASD는 몸 기준. 쿼터뷰로 가면 고개는 0
  - `FirstPersonCameraFollow`(MainCamera)가 `PlayerMover.EyePosition`·`LookRotation`에 붙고 FOV 75°. 눈높이는 `PlayerStats.FirstPersonEyeHeight`(기준점 +0.7m = 바닥에서 약 1.75m, 머리 속 눈 위치. 2026-12-03 0.6 → 0.7). 쿼터뷰로 돌아가면 `TopDownCameraFollow`를 다시 켜고 FOV를 되돌림 (`TopDownCameraFollow`는 OnEnable마다 각도·위치를 다시 잡음)
  - 카메라와 `PlayerGunner`가 같은 눈 위치·시선을 읽으므로 화면 중앙 = 탄 방향. `CrosshairHud`(UI)가 1인칭일 때만 중앙 조준점 표시. 판정은 눈, 예광선은 손에 든 총의 `Muzzle`에서 그린다 (`PlayerGunner.muzzle`. 쿼터뷰도 같음)
  - **들고 있는 총** (2026-12-03): `WeaponHolder`(Player)가 LateUpdate마다 `Weapon` 기준점을 옮긴다. 1인칭 = 눈 위치·`LookRotation`(고개·반동 포함)을 따라가고 총은 눈 기준 (0.15, -0.19, 0.42)m, 총구가 화면 중앙 쪽으로 살짝 향하게 (-2°, -3°) 기울임. 쿼터뷰 = 몸 앞 가슴 높이 (0.2, 0.3, 0.2)m. 보여주기 전용이라 몸 숨기기(`bodyRenderers`)엔 넣지 않음
  - **쏠 때 총이 튀는 모션** (2026-12-03): `PlayerGunner.OnFired`(한 발마다)를 `WeaponHolder`가 받아 총 모델에 킥을 더한다. 한 발에 뒤로 3.5cm·위로 0.6cm, 총구 2.5° 들림, 좌우 ±0.8°·기울기 ±2° 무작위. 연사로 쌓여도 최대 8cm·8°. 목표 킥이 빠르기 12로 0을 향해 줄고 실제 자세는 빠르기 30으로 목표를 따라감 → 탁 튀었다 스르르 복귀 (연사 중 약 2~3cm·1.4~2.2° 사이를 오감, 놓으면 0.5초에 원위치). 모델만 움직이고 탄 방향·화면 반동과는 무관. 값은 Player 프리팹 WeaponHolder Inspector. 쿼터뷰에도 적용되지만 거의 안 보임
  - **무기 카메라** (2026-12-03): MainCamera 자식 `WeaponCamera`(URP Overlay, cullingMask = Weapon, 근평면 0.01m, 그림자 끔)가 MainCamera의 Camera Stack에 들어 있다. 1인칭이면 `FirstPersonCameraFollow`가 MainCamera cullingMask에서 Weapon을 빼고 무기 카메라를 켜서 총을 맨 위에 덧그림 → 벽에 붙어도 총이 파묻히지 않음. 쿼터뷰면 무기 카메라를 끄고 Weapon을 다시 넣어 총이 월드와 같이 그려짐(벽에 가려짐). 무기 카메라 FOV는 1인칭 FOV(75°)에 맞춤. 1인칭 MainCamera 근평면은 0.1m (총은 무기 카메라가 그리므로 벽만 안 잘리면 됨)
  - 근접(원형 3m)·몬스터 AI·밸런스는 그대로. 채택하면 피격 방향 표시, 근접 부채꼴화, 난이도 재조정이 필요
- UI는 폴링하지 않고 이벤트 구독으로 갱신 (`OnAmmoChanged`, `Health.OnDamaged` 등). 초기 표시는 `Awake` 순서가 보장되지 않으므로 `Start`에서 맞춤
- HUD 배치 (UI 프리팹, 1920×1080 기준): 좌상단 스테이지·남은 적 / 우상단 HP 숫자 + 막대 (50% 이하 노랑, 25% 이하 빨강) / 우하단 탄약 / 중앙 클리어·사망 배너. HP 막대는 스프라이트 없이 채움 RectTransform의 `anchorMax.x`를 HP 비율로 줄임
- 자원을 소모하는 메서드는 호출자를 믿지 말고 스스로 검사 (예: `PlayerGunner.Fire`의 탄약 가드)
- 스테이지 진행은 씬마다 하나 있는 `StageDirector`가 맡는다 (씬을 넘어 살아남는 싱글톤 아님)
  - 씬 시작 시의 `EnemyBrain` 전부를 추적, 모두 죽으면 빌드 설정의 다음 씬 로드. 다음 씬이 없으면 GAME CLEAR 문구를 3초(`returnToTitleDelay`) 보여준 뒤 타이틀 씬으로 돌아감
  - 플레이어 사망 시 현재 씬 재로드. 씬을 새로 불러오므로 HP·탄약은 자연히 가득 찬 상태로 시작 (스테이지 간 상태 전달 없음)
  - 스테이지 번호 = `buildIndex - StageOrder.FirstStageBuildIndex + 1` (빌드 0번은 타이틀). 새 스테이지는 씬을 만들고 빌드 설정 끝에 순서대로 추가하면 됨
- **타이틀 화면**(`Title` 씬, 빌드 0번): `TitleMenu`가 START(→ 1스테이지)·QUIT 버튼을 코드에서 연결. 시작 시 START를 선택해 두어 Enter·패드로도 시작. 하단에 조작 안내. 씬 전용 UI라 프리팹화하지 않음
  - UI 버튼을 쓰는 씬엔 EventSystem + `InputSystemUIInputModule`(패키지의 DefaultInputActions 참조)이 필요하다. 스테이지 씬에도 같은 구성의 EventSystem이 있다
- 카메라·UI·StageDirector는 공용 프리팹. 씬 오브젝트를 가리키는 참조(카메라→플레이어, HUD→플레이어/StageDirector)는 프리팹에 저장할 수 없어 비워두고, 각 스크립트가 Awake에서 태그·타입으로 찾는다
- 새 스테이지 만드는 법: 기존 스테이지 씬 복사 → **NavMeshSurface의 navMeshData를 먼저 null로 끊고** 굽기 (끊지 않으면 Bake가 원본 스테이지의 NavMesh 에셋을 지울 수 있음) → 빌드 설정에 추가
  - 굽기 설정(에이전트 반지름 등)을 바꿔 기존 스테이지를 다시 구울 땐 MCP로 `surface.BuildNavMesh()` 후 같은 경로에 `AssetDatabase.CreateAsset` (기존 에셋 삭제 후). 같은 경로라 GUID가 유지돼 씬 참조가 안 바뀐다 (2026-12-03 실제로 한 방법)

# 현재 튜닝값
| 대상 | 값 |
|---|---|
| PlayerStats | HP 100, 달리기 6.75 · 걷기 4.1, 가속 67.5 · 감속 42, 회전 1080°/s (StoppingDistance는 직접 이동 전환 후 미사용). 출발 0.1초, 정지 0.167초, 좌↔우 전환 0.27초 |
| EnemyStats_Grunt | HP 150 (2026-12-02 40 → 150, 발로란트 캐릭터 HP. 소총 몸통 4발, 근접 10번), 추적 속도 4.3, 순찰 1.6m/s · 2초마다 무작위 방향 · 배회 반경 6m, 시야 20m · 135° / 포기 25m / 사격 정지 10m / 근접 정지 2m, 경로갱신 0.2초, 소멸 0.4초 |
| Skill_Swing (플레이어 근접) | 데미지 15, 반경 3m, 쿨다운 0.6초 |
| Skill_EnemyClaw (몬스터) | 데미지 8, 반경 2.2m, 쿨다운 1.2초 |
| Gun_Rifle (플레이어) | 반동 패턴 24발분(위 약 6° 후 왼쪽 8발 → 오른쪽 8발), 회복 20°/초, 연사 무작위 퍼짐 +0.4°/발 최대 +2.5°. 데미지 머리 160 / 몸통 40 / 다리 34 (머리 1발, 몸통 4발, 다리 5발), 사거리 20m, 자동 9.75발/초(간격 0.1026초), 탄창 25발, 총 75발, 재장전 2.5초, 퍼짐 정지 0.25° / 걷기 ±3° / 달리기 ±15° (구간 27.5% / 65%), 연사 퍼짐 회복 0.4초. 데미지·연사·탄창·재장전은 출처 확인, 퍼짐 수치는 공개 자료가 없어 근사 |
| Gun_Pistol (미사용) | 데미지 20 (부위 무관), 사거리 20m, 쿨다운 1초, 탄창 8발, 총 24발, 재장전 1.2초, 퍼짐 정지 0° / 걷기 ±3° / 달리기 ±15° (구간 27.5% / 65%) |
| Gun_EnemyPistol (몬스터) | 데미지 10 (부위 무관 — 플레이어는 부위를 나누지 않음), 사거리 12m, 쿨다운 2초, 탄 5발(재장전 없음), 퍼짐 정지 ±4° / 걷기 ±12° / 달리기 ±25° (구간 27.5% / 65%), hitMask Default+Player |
| Stage1 | 허브형. 60×60m, 방 5개(시작·허브·서·동·북) + 4m 복도 4개. 몬스터 7마리 (서 2 / 동 2 / 북 3). 각 지키기 4: C 서쪽 방 문 북쪽 코너, F 동쪽 방 가림벽 북쪽 끝 뒤, A 북쪽 방 문 서쪽 코너, E 북쪽 방 남동 구석(입구에서 11m 옆) |
| Stage2 | 일직선형. 시작(남서) → 서쪽 방 → 기둥 4개 아레나 → 마지막 방(북동). 몬스터 10마리 (서 2 / 아레나 4 / 마지막 4). 각 지키기 5: C 서쪽 방 문 동쪽 코너, F 아레나 입구 남쪽 코너, D 아레나 북서 기둥 뒤, G 마지막 방 문 서쪽 코너, H 마지막 방 남쪽 벽(입구에서 11m 옆) |
| Stage3 | 순환 회랑형. 시작(남) → 남쪽 회랑 → 서·동 회랑 중 선택 → 북쪽 회랑 → 가운데 핵심 방(북쪽 입구 하나, 기둥 4개). 몬스터 15마리 (남 2 / 서 3 / 동 3 / 북 2 / 핵심 5). 몬스터 1마리 = 소총 4발이라 15마리면 60발 필요, 75발 중 빗나가도 되는 건 15발뿐 (부족하면 근접). 각 지키기 7: B 남쪽 회랑 입구 동쪽 코너, D 서 회랑 입구 서쪽 코너, G 동 회랑 동쪽 벽(복도에서 비스듬히 보임), I 북쪽 회랑 엄폐물 서쪽 끝(서쪽에서 올 때만 보임), L 핵심 방 입구 서쪽 코너, M 핵심 방 북동 기둥 뒤, O 핵심 방 남동 구석 |

# 의도적으로 제외한 것
- 인벤토리/아이템, 레벨/경험치, 스킬 트리
- 탄약 보충 수단 (75발 소진 시 근접만 남음)
- 애니메이션 (캡슐/구/큐브 프리미티브로 진행), 오디오, VFX (SkillData에 이펙트 프리팹 슬롯만 비워둠)
- 세이브/로드, 게임 매니저 싱글톤, 오브젝트 풀링, 스포너 (몬스터는 씬에 직접 배치)
- (씬 전환은 2026-12-01 스테이지 시스템으로 도입됨)

# 작업 규칙
- 프리팹/GameObject 생성·수정은 MCP 명령을 사용하고, .unity/.prefab YAML 파일을 직접 편집하지 않는다
- 임시로 만드는 에디터 스크립트는 Editor/TemporaryGeneratedScripts 폴더에 두고 작업 후 삭제한다
- .meta 파일은 Unity가 자동 생성하므로 직접 만들지 않는다
- 스크립트 작성 후 컴파일 에러는 MCP 콘솔 조회 또는 ~/Library/Logs/Unity/Editor.log로 확인
- 한 번에 한 커밋씩만 진행하고, 사용자가 Play로 확인한 뒤 다음 커밋으로 넘어간다
- 기능을 끝내면 사용자가 직접 실행할 커밋 명령어(`git add` 대상 파일 명시 + `git commit -m`)를 함께 제시한다. 무관한 변경(예: MCP 플러그인이 바꾼 ProjectSettings)은 빼고, 에디터에서만 바뀌고 저장 안 된 에셋이 없는지 먼저 확인
- 씬을 수정했으면 사용자가 커밋하기 전에 알린다 (커밋 4에 몬스터 배치가 섞여 들어간 전례 있음)

# 진행 상황
- 버티컬 슬라이스 목표: 캐릭터 1명 + 스킬 1개 + 몬스터 1종 + 작은 맵 1개
- 설계 확정 2026-09-18, **슬라이스 완료 2026-11-30**

| # | 커밋 | 상태 |
|---|---|---|
| 0 | chore: 폴더 구조 정리 | [👌] |
| 1 | feat: 샌드박스 맵 및 NavMesh 베이크 | [👌] |
| 2 | feat: Health 및 IDamageable | [👌] |
| 3 | feat: 플레이어 클릭 이동 | [👌] |
| 4 | feat: 탑다운 카메라 추적 | [👌] |
| 5 | feat: 몬스터 추적 AI | [👌] |
| 6 | feat: 스킬 시전 및 몬스터 사망 | [👌] |
| 7 | feat: 몬스터 공격 및 플레이어 사망 | [👌] |
| 8 | chore: 스탯 튜닝 및 슬라이스 마무리 | [👌] |
| 9 | feat: 히트스캔 총기 추가 및 피격 시 몬스터 경계 | [👌] *계획 외 추가* |
| 10 | feat: 탄약 시스템 및 탄약 HUD | [👌] *계획 외 추가* |
| 11 | feat: 몬스터 사격 (10m 정지 사격, 탄 5발 소진 후 근접, HitscanShooter 공용화) | [👌] *계획 외 추가* |
| 12 | feat: 플레이어 HP HUD (우상단) | [👌] *계획 외 추가* |
| 13 | feat: 몬스터 무작위 순찰 및 부채꼴 시야 발견 | [👌] *계획 외 추가* |
| 14 | feat: 타이틀 화면 (START / QUIT) 및 게임 클리어 후 타이틀 복귀 | [👌] *계획 외 추가* |
| 15 | feat: 1인칭 시점 시험판 (V로 전환) | [ ] *계획 외 추가* |
| 16 | feat: 각 지키는 적 (몬스터 절반 정지, 코너·엇각 배치) | [ ] *계획 외 추가* |
| 17 | feat: 발로란트식 이동 (걷기, 감속 분리, 3단계 정확도) | [ ] *계획 외 추가* |
| 18 | feat: 플레이어 총을 자동 소총으로 교체 (연사, 연사 퍼짐, 몬스터 HP 150) | [ ] *계획 외 추가* |
| 19 | feat: 1인칭 고개 위아래 조준 및 원뿔 탄 퍼짐 (헤드샷 1/3) | [ ] *계획 외 추가* |
| 20 | feat: 적 머리·몸통·다리 부위별 데미지 및 눈 (헤드샷 2/3) | [ ] *계획 외 추가* |
| 21 | feat: 플레이어 몸 사람 비율 및 이동 반지름 0.3으로 NavMesh 재굽기 | [ ] *계획 외 추가* |
| 22 | feat: 1인칭 소총 반동 패턴 (화면이 튀고 마우스로 잡기) | [ ] *계획 외 추가* |
| 23 | feat: 손에 든 소총 모델 및 총구에서 나가는 예광선 | [ ] *계획 외 추가* |
| 24 | feat: 1인칭 무기 전용 카메라 (벽에 총이 파묻히지 않음) | [ ] *계획 외 추가* |
| 25 | chore: SSAO 끄고 그림자 2단계 30m로 (발열 감소) | [ ] *계획 외 추가* |
| 26 | feat: 쏠 때 손에 든 총이 튀는 모션 | [ ] *계획 외 추가* |

- 다음 작업: 헤드샷 (2026-12-03 결정, A안 = 1인칭에서 헤드샷, 쿼터뷰는 몸통 높이 사격 유지). 3커밋으로 나눔
  - [x] 19. 1인칭 고개 위아래 + 눈에서 3D 사격 + 원뿔 퍼짐 (사용자가 위아래 퍼짐도 요청)
  - [x] 20. 적 머리·몸통·다리 판정 분리 + 부위별 데미지(머리 160 / 몸통 40 / 다리 34) + 사람 비율 몸(키 1.83m, 폭 0.5m, 머리 0.3m) + 보는 방향 표시용 눈
  - [x] 21. 플레이어 몸도 같은 비율 + 이동 반지름 0.3 + 스테이지 3개 NavMesh 재굽기
  - [ ] 27. 몬스터 조준 규칙 (머리/몸통 중 어디를 노릴지) 및 난이도 재조정
- (완료) 스테이지 3개 만들기 (2026-12-01 결정 — HP·탄약 매번 가득, 사망 시 현재 스테이지 재시작, 마지막엔 GAME CLEAR 후 멈춤 → 2026-12-02 타이틀 복귀로 변경)
  - [x] 스테이지 진행 시스템 (StageDirector, StageHud, Sandbox → Stage1 이름 변경)
  - [x] 2스테이지 맵 (공용 오브젝트 프리팹화 포함)
  - [x] 3스테이지 맵

## 열린 항목
- 1인칭 시점 채택 여부: 헤드샷을 1인칭에 넣기로 하면서(2026-12-03) 사실상 1인칭 중심으로 기움. 쿼터뷰는 남겨 두었음. 정식 채택하면 프로젝트 개요·설계 원칙을 다시 쓴다
- 각 쪼개기 연습 방향 (2026-12-02 사용자 제안, 발로란트식): 쿼터뷰에선 위에서 벽 너머가 보여 코너 홀더가 미리 보이므로 1인칭에서 체감이 제대로 난다. 홀더 반응속도는 아직 기존 첫 발 지연(쿨다운 2초의 50~100% = 1~2초)을 그대로 씀 — 너무 느리면 홀더 전용 반응시간을 `EnemyStats`에 두는 것을 검토
- 난이도: "쉽다" 피드백(2026-12-01, Stage2 기준)은 **몬스터 사격·순찰·시야가 생기기 전** 것이라 다시 봐야 함. 이후 사용자가 몬스터 총 데미지를 5 → 10으로 직접 올림 (2026-12-02). 조절 손잡이: `Gun_EnemyPistol`(데미지·퍼짐·쿨다운·탄 수), `EnemyStats_Grunt`(시야·사격 거리·속도), 몬스터 수, 플레이어 HP·총 쿨다운
- 몬스터는 탄이 남아 있어도 2m 안으로 붙으면 근접을 같이 한다 (2026-12-02 구현 시 선택, 사용자 이의 없음). '탄 소진 후에만 근접'으로 바꿀지는 미정
- 체감 피드백 대기 중: 몬스터 이동속도 4.3
- 몬스터 HP 150 (소총 4발)으로 올린 뒤 난이도 다시 봐야 함. 근접(15)은 10번 때려야 해서 사실상 마무리용. Stage3는 탄이 빠듯함 (60발 필요 / 75발)
- 탄약 보충 수단 (아이템 드롭? 리필 지점?) — 없으면 75발 후 근접만 남음
- 모든 스테이지에 방 바깥이 벽에 갇힌 빈 바닥(NavMesh 섬)으로 남아 있음. 게임 진행엔 문제없고 보기에만 어색함 (Stage2·3이 특히 넓음)
- Cinemachine 교체 검토 (슬라이스 완료했으므로 가능)

# 기타 참고사항
- 기능 하나씩 작게 요청하고 리뷰하는 방식 선호
- MCP 플러그인 토큰이 만료된 적 있음. 명령이 안 먹으면 AI Game Developer 창에서 재로그인
- Play 모드에서 에디터가 포커스를 잃으면 Input System이 마우스를 리셋해 입력 시뮬레이션이 씹힌다. 실제 키 입력 검증은 사용자가 직접 해야 함
- 물리 충돌체 위치는 다음 물리 스텝에 반영된다 (`autoSyncTransforms=false`). 테스트에서 `Warp`한 직후 같은 프레임에 레이/구체 검사를 하려면 `Physics.SyncTransforms()`를 먼저 불러야 함
- `NavMeshAgent.Warp` 직후엔 transform 높이가 NavMesh 높이(y≈0)라 캡슐 중심(y≈1)보다 1m 낮다 (baseOffset은 다음 프레임에 반영). 같은 프레임에 수평 레이(시야·사선) 판정을 테스트하면 빗나간다 → 눈높이에 임시 캡슐(Player 레이어)을 두고 판정한 뒤 지운다
- 검증 방법: `csharp-exec`에서 `await Task.Delay(ms)`를 쓰면 그동안 Play 모드 프레임이 돈다. 몬스터 상태·HP·탄을 시간별로 샘플링해 동작을 확인할 수 있음. 피격 테스트 때는 플레이어 `Health.Initialize(1000)`으로 죽지 않게 함
- 화면 확인: MCP `screenshot-game-view`(Game 창 그대로, HUD 포함)와 `screenshot-scene-view`를 켜 둠 (2026-12-02). UI·연출 변경은 Play 모드에서 캡처해 눈으로 확인한다. 편집 모드 Game 뷰의 HUD는 프리팹의 자리표시 문구(STAGE 1 / 1 등)라 실제 값은 Play에서 봐야 함. `screenshot-camera`는 꺼져 있고, 켜도 Screen Space Overlay UI는 안 찍힘. 도구가 안 보이면 Window → AI Game Dev → Tools에서 켜져 있는지 확인
- Inspector에서 사용자가 바꾼 에셋 값은 저장(⌘S) 전까지 디스크에 안 써진다. 커밋 명령어 주기 전에 `EditorUtility.IsDirty` 확인, 필요하면 `AssetDatabase.SaveAssetIfDirty`
- SO에 새 필드를 추가하면 기존 .asset은 C# 초기값을 쓰지만, 의도한 값은 SerializedObject로 명시적으로 넣고 저장한다 (지운 필드는 저장할 때 YAML에서 정리됨)
- `csharp-exec`에서 컴포넌트에 `??`를 쓰면 Unity의 가짜 null 때문에 오동작한다. `GetComponent<T>() != null`로 명시 비교
- URP 카메라의 `cullingMask`를 0(Nothing)으로 두면 Solid Color로도 화면이 지워지지 않아 이전 프레임 찌꺼기가 보인다. UI만 있는 씬이라도 Everything으로 둔다
- `InputSystemUIInputModule.actionsAsset`을 코드로 넣으면 InputActionReference 10개가 씬에 복사돼 박힌다. 대신 SerializedObject로 `m_PointAction` 등에 DefaultInputActions 에셋의 하위 참조를 직접 넣는다
- MCP 플러그인이 `ProjectSettings.asset`의 define 심볼(`UNITY_MCP_DEPS_xx`)을 스스로 바꾼다. 기능 커밋에 섞지 말고 별도 chore 커밋으로
