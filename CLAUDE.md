# 프로젝트 개요
- 프로젝트명: allike
- **1인칭 슈터 + 동전·상점 성장**. 스테이지 3개를 차례로 깨는 한 바퀴(런) 동안 적을 잡아 동전을 모으고, 타이틀 화면의 상점에서 더 좋은 총을 사서 다음 바퀴를 더 강하게 시작한다
- 흐름: 디아블로형 ARPG 슬라이스(2026-11-30 완료) → 쿼터뷰 탑다운 슈터(2026-12-01) → 1인칭 확정·쿼터뷰 삭제 + 동전·상점 방향 결정(2026-12-03). 지금 문서는 1인칭 슈터 기준이고, 탑다운·ARPG 시절 내용은 지웠다 (필요하면 git 기록 참고)
- Unity 6000.6.1f1 / URP 17.6, MacBook Air (Apple Silicon) 개발. 칩 내장 GPU이고 팬이 없어 열이 쌓이면 성능이 떨어진다 → 그래픽 설정은 가볍게 유지 (60fps 상한, SSAO 끔, 그림자 2단계 30m)
- 1인 개발, 바이브코딩으로 진행 중

# 게임 방향 (2026-12-03 확정)
## 한 바퀴의 흐름
1. 타이틀 화면: START / **SHOP** / QUIT. 시작 전에 상점에서 총을 사고 고를 수 있다
2. Stage1 → Stage2 → Stage3. 적을 잡으면 동전이 떨어진다. 죽으면 그 스테이지만 다시 (HP·탄약 가득)
3. 다 깨면 GAME CLEAR → 타이틀로 돌아옴 → 모은 동전으로 상점 → 다시 START
- 상점은 **타이틀 화면에만** 있다. 스테이지 도중·사이에는 없다 (죽어도 타이틀로 가지 않으므로 한 바퀴 안에서는 장비가 바뀌지 않음)

## 동전
- 적을 처치하면 그 자리 바닥에 동전이 떨어지고, 플레이어가 가까이 가면 빨려 들어온다
- 개수는 **막타가 맞은 부위**로 정한다: 머리 2개 / 몸통·다리·근접 1개
- 구현 (커밋 30): 적의 `CoinDropper`가 `Health.OnDied`에서 `Health.LastHit`을 보고 `CoinSettings.GetCoinCount`만큼 `Coin` 프리팹을 만든다. 동전은 죽은 자리 둘레 0.42~0.7m의 NavMesh 위로 포물선을 그리며 튀고(0.45초), 바닥 0.25m 위에서 돌며 떠 있다가, 플레이어 가슴이 3m 안에 오면 가속하며 날아와(4m/s에서 시작, 30m/s², 최고 25m/s) 0.35m 안에 닿으면 `Wallet`에 들어간다. 콜라이더가 없어 사격·이동 판정에 끼지 않는다
- **스테이지를 깨는 순간 바닥에 남은 동전은 바로 지갑에 들어간다** (`Coin.CollectAllRemaining`, `StageDirector`가 부름). 2~3초 뒤 씬이 바뀌어 주우러 갈 시간이 없기 때문. 날아오는 모습만 보여주고 씬이 바뀌면 사라진다. `CoinDropper`는 OnEnable에서, `StageDirector`는 Start에서 `OnDied`를 구독해서 마지막 적의 동전도 이 목록에 들어 있다
- `Wallet`(static)은 확정 몫(`BankedCoins` = 저장 파일의 coins)과 이번 스테이지 미확정 몫(`PendingCoins`)을 나눈다. 화면엔 둘의 합(`Coins`). 줍기 → 미확정, 클리어(`StageDirector`) → `ConfirmStage`로 확정·저장, 사망 → `DiscardPending`. 스테이지 `Awake`에서도 미확정을 한 번 더 비운다. 죽은 뒤엔 동전이 빨려 오지 않는다 (버린 뒤 또 들어오지 않게)
- 한 바퀴에 적이 7 + 10 + 15 = 32마리라 동전은 32개(전부 몸통) ~ 64개(전부 머리)

## 무기 칸
- 2칸만 쓴다: **1번 = 주무기**(소총·저격총 등), **2번 = 보조무기**(권총류). 3번 칼은 만들지 않는다 (스페이스 근접 할퀴기가 그 역할)
- **처음엔 권총만** 준다 (1번 칸은 비어 있음). 소총 `Gun_Rifle`은 상점에서 사는 주무기가 된다
- 한 칸에 하나만 장착. 상점에서 산 총 중 무엇을 들고 나갈지 고른다
- 구현 (커밋 32):
  - `GunData`에 `gunId`(저장용 고정 ID — 바꾸지 말 것: rifle / pistol / enemy_pistol), `slot`(`WeaponSlot` Primary/Secondary), `viewModelPrefab`(1인칭 모델), `equipDuration`(꺼내는 시간: 소총 1.0 · 권총 0.75초, 발로란트 근사)
  - `GunCatalog`(SO, `Data/Skills/GunCatalog.asset`) = 플레이어용 총 목록 [Rifle, Pistol] + 시작 권총(Pistol). 저장 ID → GunData 찾기. 상점도 이 목록을 쓴다
  - `Loadout`(Economy, static)이 저장 파일의 장착 ID를 읽는다. 비었거나 / 목록에 없거나 / 칸이 안 맞거나 / 갖지 않은 총이면 1번 = 없음, 2번 = 시작 권총. 시작 권총은 항상 가진 것으로 친다. `Equip`(가진 총만, 바로 저장)
  - `PlayerGunner`가 스테이지 시작(Awake) 때 두 칸을 가득 장전해 들고, 주무기가 있으면 주무기부터 든다. 칸마다 탄을 따로 기억. 숫자키 1·2(`SelectPrimary`/`SelectSecondary` 액션) → `TrySwitchTo`: 빈 칸·같은 칸이면 무시, 재장전 취소, 꺼내는 동안 쏘기·재장전 불가, 연사 퍼짐 처음부터, 이동 배율 새 총 기준. `OnWeaponChanged(GunData)` 발행
  - `WeaponHolder`가 처음 드는 총의 모델을 `Weapon/Mount` 아래 만들어 두고 바꿔 들면 켜고 끈다. 총마다 자세는 모델 프리팹 루트의 위치·회전. 바꿔 들면 꺼내는 시간의 60% 동안 아래 15cm·총구 30° 숙인 자세에서 올라온다. 예광선은 지금 모델의 `Muzzle`(`WeaponHolder.Muzzle`)에서
  - HUD: 탄약 위에 `1  RIFLE` / `2  PISTOL` (`WeaponNameLabel`, `AmmoHud.weaponLabel`). GunData 이름은 영어 (TMP 한글 없음)
  - 동전 없이 소총 시험: 메뉴 **Allike → Save → Give All Guns (Equip Best)** (다음 스테이지 시작부터 적용). 되돌리려면 Reset Save (동전도 0이 됨)

## 상점 (커밋 33)
- 타이틀 화면 START / **SHOP** / QUIT. SHOP을 누르면 메인 메뉴 묶음(`MainMenu`)을 숨기고 상점 화면(`ShopPanel`)을 연다. BACK 버튼 또는 Esc·패드 B(UI 입력 모듈의 Cancel 액션)로 닫으면 메인 메뉴로 돌아오고 SHOP이 선택된다. 우상단 `COINS n`(`CoinHud` 재사용)은 두 화면 공통
- 가격은 `GunData.price`(동전 수). 소총 80 = 권총으로 두 바퀴쯤 돌면 삼 (2026-12-08 사용자 결정, 한 바퀴 32~64개), 권총은 시작 총이라 0. 총을 더 넣으면(커밋 35) 다시 조정
- 줄은 `GunCatalog` 순서대로 `ShopMenu`가 숨겨 둔 견본 줄(`RowTemplate`, `ShopRow`)을 복제해 만든다 → 새 총은 카탈로그에 넣기만 하면 상점에 뜬다. 한 줄 = 이름 · 칸(SLOT 1 PRIMARY / SLOT 2 SECONDARY) · 부위별 데미지·연사 방식·초당 발수·탄창·총 탄약 · 가격 · 버튼
- 버튼 상태(`ShopRowState`): BUY(돈 있음, 가격 노랑) / BUY 꺼짐(돈 모자람, 가격 빨강) / EQUIP(가졌지만 안 든 총) / EQUIPPED(꺼짐, 노랑). 가진 총은 가격 대신 OWNED, 시작 권총은 STARTER. 장착 해제는 없다 (한 칸에 하나)
- 구매 규칙은 `GunShop.TryBuy`(Economy, static)가 스스로 검사: 목록에 없음 / 이미 가짐 / 동전 모자람 → 아무것도 안 바뀜. 사면 `Wallet.TrySpend`(확정 동전에서만, 저장은 안 함) → 산 총 목록에 추가 → `Loadout.Equip`으로 그 칸에 바로 장착하며 한 번에 저장
- 누른 버튼이 꺼지면(EQUIPPED) 선택을 다음 누를 수 있는 버튼(없으면 BACK)으로 옮겨 키보드·패드 조작이 끊기지 않게 한다

## 저장 (게임을 껐다 켜도 유지)
- 저장하는 것: 동전 수, 산 총 목록, 1·2번 칸에 장착한 총. 스테이지 진행은 저장하지 않는다 (켜면 항상 타이틀 → 1스테이지부터)
- 방식 (커밋 31): `SaveFile`(static)이 `Application.persistentDataPath/save.json` 하나를 `JsonUtility`로 읽고 쓴다 (이 Mac에선 `~/Library/Application Support/DefaultCompany/allike/save.json`). 내용은 `SaveData`: version, coins, ownedGunIds, primaryGunId, secondaryGunId (총 칸은 커밋 32·33에서 채움). 총은 `GunData`의 고정 ID로 저장할 예정 (에셋 이름이 바뀌어도 깨지지 않게)
  - 처음 `SaveFile.Current`를 읽을 때 불러오고, `Save()` 때만 쓴다. 임시 파일에 쓴 뒤 바꿔 끼워 쓰는 도중 꺼져도 이전 저장이 안 깨짐. 읽기 실패하면 원본을 `save.json.corrupt`로 남기고 새로 시작
  - Play를 시작할 때마다 캐시를 비워 파일에서 다시 읽는다 (껐다 켠 것과 같게. Play 들어갈 때 도메인을 다시 불러오지 않는 설정이라 필요)
  - 테스트 메뉴 **Allike → Save**: Log Save Contents / Reveal Save File / Add 100 Coins / Reset Save (Delete File, 확인 창 있음). `Assets/Scripts/Editor/SaveDataMenu.cs`(`Allike.EditorTools`, 에디터 전용)
- 동전 확정 시점: 스테이지 안에서 주운 동전은 **그 스테이지를 깨야 확정·저장**된다. 죽으면 그 스테이지에서 주운 동전은 사라진다 (죽고 다시 잡기로 무한히 버는 것 방지). 스테이지 도중에 게임을 끄면 그 스테이지 몫만 사라진다
- 상점에서 사거나 장착을 바꾸면 바로 저장 (구매는 동전·산 총·장착을 한 번에 씀)
- 알려진 허점: 1스테이지만 깨고 끄기를 반복해도 동전이 쌓인다. 정상 플레이와 버는 속도가 같아서 막지 않는다

## 넣지 않는 것
- 레벨·경험치·스킬 트리. 성장은 돈 + 총 구매뿐
- 한 바퀴 도중 탄약 보충 (스테이지마다 씬을 새로 불러와서 탄약은 스테이지 시작 때 가득)
- 애니메이션 (프리미티브 도형으로 진행), 오디오, VFX (SkillData에 이펙트 프리팹 슬롯만 비워둠)
- 게임 매니저 싱글톤, 오브젝트 풀링, 스포너 (몬스터는 씬에 직접 배치)
- 앉기·점프 (평평한 맵)

# 환경
- 입력: Input System (신형) 사용 — 레거시 `Input` 클래스 사용 금지
- 카메라: 자체 `FirstPersonCameraFollow`가 플레이어 눈 위치·시선에 붙는다
- 이동: NavMesh (AI Navigation 패키지) 기반, CharacterController 미사용
  - 몬스터: NavMeshAgent 경로 추적
  - 플레이어: WASD 직접 이동 (`NavMeshAgent.Move`). 벽은 NavMesh 경계가 막고, 몬스터와의 몸 충돌은 `SphereCast`로 처리. 몸은 마우스 좌우로 돌림
- 에디터 조작: Unity MCP 서버로 Claude가 에디터를 직접 조작
- UI: TextMeshPro (Essentials 임포트 완료, `Assets/TextMesh Pro/`). 기본 폰트 LiberationSans에 **한글 글리프가 없어 UI 문구는 영어로** 쓴다 (한글 쓰면 □로 나옴)

## 조작 (InputSystem_Actions의 Player 맵)
| 액션 | 바인딩 | 동작 |
|---|---|---|
| Move | WASD / 방향키 / 패드 왼쪽 스틱 | 몸 기준 직접 이동 (W = 정면) |
| Look | 마우스 이동량 | 좌우 = 몸 회전, 위아래 = 고개 (±85°) (템플릿 액션 재사용, 패드 스틱 감도는 미조정) |
| FireGun | 좌클릭 (누르고 있으면 연사) | 히트스캔 사격. 자동 소총은 누르는 동안 9.75발/초 |
| MeleeAttack | 스페이스 | 근접 범위 공격 (할퀴기) |
| Reload | R | 재장전 |
| Walk | 왼쪽 Shift (누르는 동안) / 패드 왼쪽 스틱 누르기 | 걷기 (빈손 4.1m/s × 총 이동 배율). 걷기 퍼짐이 적용됨 |
| SelectPrimary / SelectSecondary | 1 / 2 | 1번 칸(주무기) / 2번 칸(권총)으로 바꿔 들기. 빈 칸이면 무시 |
- 템플릿에 원래 있던 `Attack`(좌클릭)·`Jump`(스페이스)·`Sprint`(Shift) 액션은 같은 키를 쓰지만 코드에서 읽지 않으므로 무시해도 됨

# 폴더 구조
```
Assets/
├── Scripts/
│   ├── Core/       Health, IDamageable, DamageInfo(데미지량 + 부위 + 총/근접, BodyPart·DamageKind enum), FrameRateLimiter(static, 60fps 상한)
│   ├── Player/     PlayerInputReader, PlayerMover, PlayerSkillCaster,
│   │               PlayerGunner, PlayerStats(SO), PlayerFirstPersonView, WeaponHolder
│   ├── Combat/     SkillData(SO), SkillExecutor, GunData(SO), GunCatalog(SO), WeaponSlot(enum), HitscanShooter(static), HitscanTracer, HitZone(콜라이더의 부위 표시)
│   ├── Enemy/      EnemyStats(SO), EnemyBrain, EnemyAttacker, EnemyGunner, SightCone(static)
│   ├── Camera/     FirstPersonCameraFollow
│   ├── Stage/      StageDirector, StageOrder(static, 빌드 순서 상수)
│   ├── Economy/    Wallet(static), SaveFile(static), SaveData, Loadout(static, 장착 총 읽기·쓰기), GunShop(static, 구매 규칙), CoinSettings(SO), Coin, CoinDropper(적에 붙음)
│   ├── Editor/     SaveDataMenu (에디터 전용 메뉴, `Allike.EditorTools`)
│   └── UI/         AmmoHud, StageHud, HealthHud, CoinHud, TitleMenu, ShopMenu, ShopRow (조준점은 UI 프리팹의 항상 켜진 `Crosshair` 오브젝트)
├── Data/           SO 인스턴스(.asset) — Player/, Enemy/, Skills/(스킬·총), Economy/(CoinSettings)
├── Prefabs/        Player, Enemy_Grunt, MainCamera, UI, StageDirector (뒤 셋은 모든 스테이지 공용), Coin(루트에 Coin, 자식 Visual = 콜라이더 없는 원기둥 0.3m 동전, 그림자 없음)
│                   Player·Enemy_Grunt는 자식 `Tracer`(LineRenderer + HitscanTracer)에 예광선을 둔다
│                   Player는 자식 `Weapon`(기준점) > `Mount`(받침, 실행 중 총 모델이 여기 생김)
│                   Weapons/VM_Rifle·VM_Pistol: 1인칭 총 모델 (Weapon 레이어, 콜라이더·그림자 없음, 자식 `Muzzle` = 총구 끝)
│                   Enemy_Grunt·Player 몸은 루트에 메시·콜라이더 없이 자식 Head(구)·Body(상자)·Leg_L/R(상자), 각각 HitZone. 적만 판정 없는 Eye_L/R
├── Scenes/         Title, Stage1, Stage2, Stage3 (빌드 설정 0번 = 타이틀, 1번부터 스테이지 순서). 스테이지는 같은 이름 폴더에 각자의 NavMesh 에셋
├── Settings/       URP 설정 (PC_RPAsset·PC_Renderer. SSAO 끔, 그림자 2단계 30m)
├── Input/          InputSystem_Actions.inputactions
├── Materials/      구분용 단색 머티리얼 (M_Tracer·M_TracerEnemy·M_EnemyEye는 URP Unlit, 적 예광선은 붉은색, 적 눈은 노랑, M_Gun은 어두운 회색 Lit, M_Coin은 금색 Lit + 발광)
├── TextMesh Pro/   TMP Essentials (자동 생성, 직접 편집 금지)
├── Editor/TemporaryGeneratedScripts/   임시 에디터 스크립트 전용
└── Plugins/        MCP 플러그인
```
- 네임스페이스는 Scripts 하위 폴더와 1:1 대응: `Allike.Core`, `Allike.Player`, `Allike.Combat`, `Allike.Enemy`, `Allike.CameraSystem`, `Allike.Stage`, `Allike.UI` (`Allike.Camera`는 `UnityEngine.Camera`와 충돌하므로 사용 금지)
  - 동전·지갑·저장·장착은 `Scripts/Economy/` + `Allike.Economy`. Economy는 Core·Combat만 참조하고, Stage·UI·Player가 Economy를 참조한다
- Assembly Definition은 사용하지 않음

## 레이어
| # | 이름 | 용도 |
|---|---|---|
| 8 | Enemy | 몬스터. 플레이어 근접·탄의 타격 대상. 몬스터 탄은 통과 (아군 사격 없음) |
| 9 | Player | 플레이어. 몬스터 공격·탄의 타격 대상이자 자기 레이캐스트에서는 제외 |
| 10 | Weapon | 손에 든 총 모델(보여주기 전용, 콜라이더 없음). 무기 카메라만 그림 |

# 코딩 컨벤션
- C# 네이밍은 Unity 표준 컨벤션 따르기 (PascalCase 클래스/메서드, camelCase 필드)
- 네임스페이스: `Allike.<기능>` (예: Allike.Player, Allike.Combat)
- MonoBehaviour는 얇게, 로직은 일반 C# 클래스/ScriptableObject로 분리
- 총·스킬·몬스터 스탯·가격 등은 하드코딩 대신 ScriptableObject로 분리
- 매직 넘버 대신 상수나 설정값으로 관리

# 설계 원칙
- **ScriptableObject**: 인스턴스 간 공유되는 정의/튜닝값 (최대 HP, 속도, 데미지, 쿨다운, 탄약, 가격 등)
- **MonoBehaviour**: 씬 오브젝트에 붙어야 하거나 Unity 라이프사이클이 필요한 것 (입력, 이동, NavMeshAgent 조작, 현재 HP·탄약 등 인스턴스 상태)
- **일반 C# 클래스**: Unity 오브젝트 없이 동작하는 로직 (예: `SkillExecutor`, `HitscanShooter`)
- 씬을 넘어 살아야 하는 상태(지갑·장착 총)는 싱글톤 MonoBehaviour 대신 static 또는 일반 C# 클래스로 두고 저장 파일에서 불러온다
- 데미지는 `IDamageable.TakeDamage(DamageInfo)`로만 전달. `DamageInfo` = 데미지량 + 맞은 부위(`BodyPart`) + 총/근접(`DamageKind`). 둘 다 Core에 있음 (Core가 Combat을 참조하지 않게). `Health`는 HP 보관 + `OnDamaged`/`OnDied` 이벤트만 발행하고 사망 처리는 구독자가 결정
  - `Health.LastHit`에 마지막으로 들어간 공격이 남는다. `OnDied`를 받는 시점엔 막타라서 처치 보상(머리 2 / 그 외 1)을 여기서 읽는다. 근접(`SkillExecutor`)은 부위를 가리지 않아 몸통 + `Melee`로 넘긴다
  - 적이 죽으면 콘솔에 `막타: Head / Body / Legs / Melee`만 찍힌다 (`DamageInfo.HitLabel`, 데미지 숫자는 띄우지 않기로 함 — 2026-12-03 사용자 요청)
- UI는 폴링하지 않고 이벤트 구독으로 갱신 (`OnAmmoChanged`, `Health.OnDamaged` 등). 초기 표시는 `Awake` 순서가 보장되지 않으므로 `Start`에서 맞춤
- 자원을 소모하는 메서드는 호출자를 믿지 말고 스스로 검사 (예: `PlayerGunner.Fire`의 탄약 가드. 동전 쓰기도 같은 원칙)

## 공격
- **범위 근접**: 시전자 주변 원형 히트 (`Physics.OverlapSphere`). `SkillData` + `SkillExecutor`. 플레이어 근접(할퀴기)과 몬스터 공격이 같은 코드를 공유. 콜라이더가 여러 개여도 대상당 한 번만 때리고, 버퍼는 대상 수 × 4로 잡음
- **히트스캔 사격**: 3D 레이캐스트. 플레이어는 눈(`PlayerMover.EyePosition`)에서 시선 방향(고개 위아래·반동 포함 = 화면 중앙)으로, 몬스터는 몸 중심 높이 총구(`HitscanShooter.MuzzlePosition`)에서 수평으로 쏜다. `GunData` + `HitscanShooter`(퍼짐·판정·예광선)를 플레이어(`PlayerGunner`)와 몬스터(`EnemyGunner`)가 공유. 벽·장애물에 막히고 `HitscanTracer`가 예광선을 보여줌
  - **사거리 제한 없음** (2026-12-09 사용자 결정): 판정 레이 길이가 무한(`HitscanShooter.MaxShotDistance`)이라 탄은 벽·적·플레이어 등 무언가에 닿을 때까지 날아간다. `GunData.range`는 지웠다. 아무것도 안 맞으면(하늘) 예광선만 200m(`MissTracerLength`)까지 그린다. 씬 뷰 기즈모 선은 20m(`PlayerGunner.GizmoRayLength`)
- **부위별 데미지**: 적은 머리·몸통·다리 콜라이더가 따로 있고 각각 `HitZone`이 부위를 표시. `HitscanShooter`가 맞은 콜라이더의 부위로 `GunData.GetDamage`(머리 `headDamage` / 몸통 `damage` / 다리 `legDamage`)를 고름. `HitZone`이 없는 콜라이더는 몸통. Health는 루트에 있고 `GetComponentInParent`로 찾음
- **자동 연사**: `GunData.IsAutomatic`이면 누르는 동안 연사. 연사 속도가 프레임 경계에 깎이지 않게 쿨다운 넘친 시간(최대 1프레임)을 다음 발로 넘김 (실측 9.69발/초, 넘기지 않으면 8.6)
- **연사 퍼짐**: `PlayerGunner`가 이번 연사 발수(`shotsInSpray`)를 세고 `GunData.GetSprayExtraAngle`이 추가 퍼짐을 정함. 소총은 1~3발 첫 발 정확도(0.25°), 4발째부터 +0.4°씩, 최대 +2.5°. 이동 퍼짐에 더해진다. 마지막 발 뒤 '발사 간격 × 1.5'(0.15초)가 지나면 회복 시작, 최대에서 0.4초 만에 0
- **반동**: `GunData.recoilPattern`(연사 n번째 발 직후 시선이 튀는 양, x = 오른쪽 / y = 위)대로 매번 같은 모양으로 튄다. `PlayerGunner`가 쏠 때마다 `PlayerMover.AddRecoil` → 마우스 시선과 따로 `recoilOffset`에 쌓이고 `LookRotation`에 더해져 화면과 다음 탄이 같이 올라감 → 마우스를 내려 잡는 연습. 한 프레임에 튀지 않고 부드럽게 실린다 (아래 '반동 부드러움'). 놓으면 연사 퍼짐과 같은 때부터 `recoilRecoverySpeed`로 반동만 0으로 돌아옴 (잡느라 내린 마우스는 그대로). 패턴 인덱스는 `shotsInSpray`라 짧게 끊어 쏘면 앞쪽으로 돌아감
  - **반동 부드러움** (2026-12-08, 사용자 피드백 "화면이 순간이동하듯 튐"): `PlayerMover`가 반동을 목표(`recoilTarget`, 쏠 때 바로 더하고 회복 때 0으로 줄임)와 실제 시선(`recoilOffset`)으로 나누고, 실제 시선이 `Vector2.SmoothDamp`(임계 감쇠, 넘치지 않음)로 목표를 따라간다. 화면·탄 방향·총 모델 기준점 모두 실제 시선을 쓴다. 부드러움은 `GunData.recoilSmoothTime`(소총·권총 0.05초 → 약 50ms에 60%, 100ms에 90%; 0이면 예전처럼 한 프레임에 튐)을 `PlayerGunner`가 총을 들 때 `SetRecoilSmoothTime`으로 넘긴다. 연사 중엔 스프링 속도가 이어져 계단 없이 쭉 올라가고, 다음 발을 쏠 때 남은 차이는 0.1~0.15°라 패턴·총 상승량(소총 약 6.2°)은 그대로
  - 소총 패턴(근사, 원작 수치 미공개 — "처음 몇 발은 위로, 이후 좌우(왼쪽 먼저)"에 맞춤): 1발 정확 → 2~9발 위로 누적 약 6° → 10~17발 왼쪽으로 서서히 -3.5°까지 → 18~25발 오른쪽으로 +1.0°까지. 좌우는 한 방향 8발(약 0.8초)씩 가속했다 감속하며 넘어감 (사용자 피드백으로 폭 1.5배, 전환 느리게 조정한 값)
- **이동 중 탄 퍼짐** (발로란트식 3단계): 속도 비율(`PlayerMover`/`EnemyBrain.NormalizedSpeed`, 달리기 최고 속도 기준)로 `GunData.GetSpreadAngle`이 구간을 고르고, 그 각도를 반지름으로 하는 원뿔 안에서 무작위로 틀어짐 (`Random.insideUnitCircle`). 27.5% 이하 = 정지 퍼짐, 65% 이하 = 걷기 퍼짐, 그 위 = 달리기 퍼짐
- **몬스터 사격**: Chase·Attack 상태에서 쏜다 (가까우면 근접과 병행). 플레이어가 `EnemyStats.FireRange`(12m) 안에 있어야 방아쇠를 당긴다 — 탄 자체는 사거리 제한이 없지만, 멀리서 달리며 쏘면 퍼짐(±25°)으로 5발을 허공에 버리므로 예전 총 사거리 12m를 그대로 옮겨 둠 (`EnemyGunner.TryGetLineOfFire`가 이 거리로 레이를 쏨). 연사 퍼짐 없음 (`EnemyGunner`가 추가 퍼짐 0을 넘김). 탄은 `GunData.StartingTotalAmmo`(5발)뿐이고 재장전·보충 없음. 교전 시작 후 첫 발은 쿨다운의 50~100% 무작위 지연(일제 사격 방지), Patrol 동안은 쿨다운이 흐르지 않음. 퍼짐 없이 쏜 레이가 플레이어에 닿을 때만 쏜다 (벽 너머로 탄 낭비 방지)

## 몸 치수 (사람 비율 근사, 루트 = 바닥 +1m)
- 적·플레이어 같음: 키 1.83m, 다리 0~0.85m(두 다리 각 0.18×0.22), 몸통 0.85~1.53m(폭 0.5 × 두께 0.3), 머리 지름 0.3m(중심 1.68m)
- 눈높이(기준점 +0.7m = 바닥 약 1.75m)라 수평 조준이 곧 적 머리 높이
- 적 머리 정면에 노란 Unlit 눈 2개(판정·그림자 없음)로 보는 방향 표시. 플레이어는 눈 없음
- 플레이어 몸에도 부위별 `HitZone`이 있지만 몬스터 총은 부위 무관 10이라 지금은 차이 없음
- **이동 반지름 0.3**: NavMesh 굽기용 에이전트 타입 Humanoid(`ProjectSettings/NavMeshAreas.asset`)와 Player·Enemy_Grunt의 NavMeshAgent 반지름이 모두 0.3. 벽에서 0.3~0.4m까지 붙고, 플레이어 몸 막기 SphereCast도 이 반지름이라 적과 중심 0.5m까지 붙음. 굽기 높이·경사는 2m, 45°

## 몬스터 AI
- `EnemyBrain` 단일 상태 머신: Patrol → Chase → Attack → Dead
- **순찰(Patrol)**: 무작위 방향으로 `PatrolLegDuration`(2초)씩 느리게 걷고 방향을 바꾸기를 반복 (멈춤 없음). 목적지는 '순찰 속도 × 2초' 앞이고 `NavMesh.Raycast`로 벽 앞까지 자름. 벽에 바로 막히는 방향은 최대 8번 다시 뽑음. 배치 위치(`Start`에서 NavMesh 위로 잡음)에서 `PatrolLeashRadius`(6m)보다 멀어지면 다음 방향은 배치 위치 쪽 ±60° 안에서 뽑음 (실측 평균 4.3m, 최대 8.4m). 첫 구간 길이는 무작위라 모두 같은 박자로 돌지 않음. 추적을 포기하면 순찰로 복귀해 서서히 배치 위치로 돌아옴
- **발견**: 눈앞 부채꼴 시야만 (`SightCone`: 거리 20m + 시야각 135° + 벽에 가리지 않음). 순찰 중엔 걷는 방향이 시선이라 등 뒤로 몰래 접근 가능. 시선은 `EnemyStats.SightMask`(Default+Player)로 판정해서 다른 몬스터 뒤의 플레이어도 보임
- **추적**: 일단 발견하면 거리만 봄 (포기 25m). 모퉁이로 숨어도 쫓아오고 우회는 NavMesh가 처리
- Attack(멈추는 거리)은 탄에 따라 바뀜: 탄이 남았으면 `ShootRange`(10m) 안 + `EnemyGunner.HasLineOfFire()`일 때 멈춰서 사격, 다 쓰면 `AttackRange`(2m)까지 다가가 근접. 사격 중 플레이어가 기둥 뒤로 숨으면 다시 Chase
- **맞으면 시야·거리와 무관하게 경계**되어 끝까지 추적 (없으면 등 뒤·시야 밖에서 일방적 저격이 가능해짐)
- **각 지키는 적** (각 쪼개기 연습용, 발로란트식): `EnemyBrain.holdsAngle`(배치별 체크박스)을 켜면 절대 움직이지 않는다. 씬에 놓인 회전(파란 화살표)이 지키는 각이고, 같은 부채꼴 시야로 발견한다
  - 발견하면 제자리에서 돌아서 쏜다 (상태 머신·사격 규칙은 그대로, 이동만 없음). 정지 상태라 퍼짐은 항상 최소(±4°)
  - 시야에서 사라지면 **마지막으로 본 곳을 계속 겨눔** (같은 각 재피크는 불리). 맞으면 쏜 쪽으로 돌아섬. 25m 밖으로 멀어지면 원래 각으로 돌아섬
  - 탄 5발을 다 쓰면 2.5m 안에 붙은 플레이어만 근접으로 때린다. 회피 우선순위 0이라 다른 몬스터가 비켜 가서 자리에서 밀리지 않음
  - 배치 유형: **완전 코너**(문 바로 옆 벽에 붙어 문을 겨눔 — 문 밖에선 안 보이고 들어서면 3m 앞) / **엇각**(기둥·엄폐물 뒤, 방 구석 벽을 따라 10m 이상 옆 등 입구에서 기본으로 안 보는 자리)

## 플레이어 (1인칭)
- 몸의 회전은 `PlayerMover`만 건드린다 (마우스 좌우). `PlayerGunner`는 발사 방향만 계산
- `PlayerMover`는 마우스 이동량 × `PlayerStats.FirstPersonLookSensitivity`(0.12°/px)로 좌우는 몸을, 위아래는 고개(`lookPitch`, ±85°)를 돌린다. 몸은 기울이지 않고 `LookRotation`/`LookDirection`/`EyePosition`으로만 알린다. WASD는 몸 기준
- **이동은 발로란트 근사**: 가속과 감속을 나눈다. 입력 방향 성분만 `Acceleration`으로 올리고, 옆·뒤로 남은 관성과 키를 뗐을 때는 `Deceleration`으로 죽인다 (`PlayerMover.StepVelocity`)
  - 맞춘 것: 달리다 서기 0.167초(측정 0.17), 정확해지기 0.117초(0.10~0.11), 걷기 = 달리기의 약 61%. 출처는 개발자 측정값을 인용한 3자 글이라 원문 미확인
  - 정한 것(수치 미공개): 달리기 6.75m/s, 출발 0→최고 0.1초, 좌↔우 완전 전환 0.27초. 이 값들은 **빈손·칼 기준**
- **총 무게에 따른 이동 속도** (2026-12-08, 칼 100% / 소총 80%(발로란트 근사) / 권총 85%(사용자 결정)): `GunData.moveSpeedMultiplier`를 `PlayerGunner`가 총을 들 때 `PlayerMover.SetSpeedMultiplier`로 넘기고, 달리기·걷기 최고 속도에 둘 다 곱한다. 이동 코드는 총을 모르고 배율만 안다. 소총이면 달리기 5.40 · 걷기 3.28m/s (실측)
  - 탄 퍼짐 구간(`NormalizedSpeed`)은 지금 든 총의 최고 속도 기준이라 소총으로 끝까지 달리면 달리기 퍼짐, 걸으면 0.61로 걷기 퍼짐 — 구간은 그대로
  - 가속·감속(67.5 · 42m/s²)은 그대로라 소총은 출발 0.08초 · 정지 0.13초로 칼보다 조금 빨리 서고 출발한다 (발로란트 수치 미공개라 두었음)
  - 정조준(발로란트 소총 76%)은 정조준 기능이 없어 넣지 않음
- `PlayerFirstPersonView`(Player)가 커서 잠금과 몸 숨기기(`ShadowsOnly`, 그림자는 남김)를 한다. 숨기는 몸은 `bodyRenderers`의 네 부위 (루트엔 렌더러 없음). 예광선이 Player 레이어라 카메라 cullingMask로 숨기지 않음
- `FirstPersonCameraFollow`(MainCamera)가 `EyePosition`·`LookRotation`에 붙는다. FOV 75°·근평면 0.1m는 MainCamera 프리팹의 Camera에 직접 들어 있음
- 카메라와 `PlayerGunner`가 같은 눈 위치·시선을 읽으므로 화면 중앙 = 탄 방향. UI 프리팹의 `Crosshair`가 항상 중앙 조준점 표시. 판정은 눈, 예광선은 손에 든 총의 `Muzzle`에서 그린다 (`PlayerGunner.muzzle`)
- **들고 있는 총**: `WeaponHolder`(Player)가 LateUpdate마다 `Weapon` 기준점을 눈 위치·`LookRotation`(고개·반동 포함)에 맞춘다. 총은 눈 기준 (0.15, -0.19, 0.42)m, 총구가 화면 중앙 쪽으로 살짝 향하게 (-2°, -3°) 기울임. 보여주기 전용
- **쏠 때 총이 튀는 모션**: `PlayerGunner.OnFired`(한 발마다)를 `WeaponHolder`가 받아 총 모델에 킥을 더한다. 한 발에 뒤로 3.5cm·위로 0.6cm, 총구 2.5° 들림, 좌우 ±0.8°·기울기 ±2° 무작위. 연사로 쌓여도 최대 8cm·8°. 목표 킥이 빠르기 12로 0을 향해 줄고 실제 자세는 빠르기 30으로 목표를 따라감 → 탁 튀었다 스르르 복귀. 모델만 움직이고 탄 방향·화면 반동과는 무관. 값은 Player 프리팹 WeaponHolder Inspector
- **무기 카메라**: MainCamera 자식 `WeaponCamera`(URP Overlay, cullingMask = Weapon, 근평면 0.01m, 그림자 끔, FOV 75°)가 MainCamera의 Camera Stack에 들어 있다. MainCamera cullingMask엔 Weapon이 빠져 있어 총은 무기 카메라만 맨 위에 덧그림 → 벽에 붙어도 총이 파묻히지 않음. 프리팹 고정값이고 코드로 바꾸지 않음
- 총 모델은 총마다 `GunData.viewModelPrefab` (지금 VM_Rifle, VM_Pistol). 위의 오프셋 (0.15, -0.19, 0.42)은 받침(`Mount`) 위치이고, 소총 기울기 (-2°, -3°)와 권총 자세(받침에서 (-0.02, 0.03, -0.06), 기울기 (-2°, -4°))는 각 프리팹 루트에 있다

## 스테이지·씬
- 스테이지 진행은 씬마다 하나 있는 `StageDirector`가 맡는다 (씬을 넘어 살아남는 싱글톤 아님)
  - 씬 시작 시의 `EnemyBrain` 전부를 추적, 모두 죽으면 빌드 설정의 다음 씬 로드. 다음 씬이 없으면 GAME CLEAR 문구를 3초(`returnToTitleDelay`) 보여준 뒤 타이틀 씬으로 돌아감
  - 플레이어 사망 시 현재 씬 재로드. 씬을 새로 불러오므로 HP·탄약은 가득 찬 상태로 시작. 스테이지 사이에 넘어가는 건 지갑·장착 총뿐 (둘 다 저장 파일. 장착은 스테이지마다 Awake에서 다시 읽음)
  - 스테이지 번호 = `buildIndex - StageOrder.FirstStageBuildIndex + 1` (빌드 0번은 타이틀). 새 스테이지는 씬을 만들고 빌드 설정 끝에 순서대로 추가하면 됨
- **타이틀 화면**(`Title` 씬, 빌드 0번): `TitleMenu`가 START(→ 1스테이지)·SHOP(→ 상점 화면)·QUIT 버튼을 코드에서 연결. 시작 시 START를 선택해 두어 Enter·패드로도 시작. 하단에 조작 안내. 씬 전용 UI라 프리팹화하지 않음
  - 구조: `TitleUI`(Canvas, TitleMenu) > `MainMenu`(제목·버튼 3개·조작 안내) / `ShopPanel`(ShopMenu, 꺼진 채 저장, `RowList` > `RowTemplate`(꺼짐) + `BackButton`) / `CoinLabel`
  - UI 버튼을 쓰는 씬엔 EventSystem + `InputSystemUIInputModule`(패키지의 DefaultInputActions 참조)이 필요하다. 스테이지 씬에도 같은 구성의 EventSystem이 있다
- HUD 배치 (UI 프리팹, 1920×1080 기준): 좌상단 스테이지·남은 적 / 우상단 HP 숫자 + 막대 (50% 이하 노랑, 25% 이하 빨강) / 우하단 탄약 / 중앙 조준점·클리어·사망 배너. HP 막대는 스프라이트 없이 채움 RectTransform의 `anchorMax.x`를 HP 비율로 줄임. 우상단 HP 막대 아래 `COINS n`(노랑, `CoinLabel` + `CoinHud`, 늘 때 0.15초 동안 1.25배로 커졌다 돌아옴)
- 카메라·UI·StageDirector는 공용 프리팹. 씬 오브젝트를 가리키는 참조(카메라→플레이어, HUD→플레이어/StageDirector)는 프리팹에 저장할 수 없어 비워두고, 각 스크립트가 Awake에서 태그·타입으로 찾는다
- 새 스테이지 만드는 법: 기존 스테이지 씬 복사 → **NavMeshSurface의 navMeshData를 먼저 null로 끊고** 굽기 (끊지 않으면 Bake가 원본 스테이지의 NavMesh 에셋을 지울 수 있음) → 빌드 설정에 추가
  - 굽기 설정(에이전트 반지름 등)을 바꿔 기존 스테이지를 다시 구울 땐 MCP로 `surface.BuildNavMesh()` 후 같은 경로에 `AssetDatabase.CreateAsset` (기존 에셋 삭제 후). 같은 경로라 GUID가 유지돼 씬 참조가 안 바뀐다

# 현재 튜닝값
| 대상 | 값 |
|---|---|
| PlayerStats | HP 100, 달리기 6.75 · 걷기 4.1 (빈손 기준, 들고 있는 총의 이동 배율을 곱함), 가속 67.5 · 감속 42, 눈높이 +0.7m, 마우스 감도 0.12°/px. 출발 0.1초, 정지 0.167초, 좌↔우 전환 0.27초 (회전 속도 1080°/s는 NavMeshAgent에만 넣고 실제 몸 회전엔 안 씀. StoppingDistance는 미사용) |
| EnemyStats_Grunt | HP 150 (소총 몸통 4발, 근접 10번), 추적 속도 4.3, 순찰 1.6m/s · 2초마다 무작위 방향 · 배회 반경 6m, 시야 20m · 135° / 포기 25m / 사격 정지 10m / 사격 시작 12m(`fireRange`) / 근접 정지 2m, 경로갱신 0.2초, 소멸 0.4초 |
| CoinSettings | 머리 처치 2개 / 그 외·근접 1개, 동전 1개 = 1, 흩어짐 0.7m, 끌림 3m, 줍기 0.35m, 클리어 때 날아오는 가속 80m/s² |
| Skill_Swing (플레이어 근접) | 데미지 15, 반경 3m, 쿨다운 0.6초 |
| Skill_EnemyClaw (몬스터) | 데미지 8, 반경 2.2m, 쿨다운 1.2초 |
| Gun_Rifle (1번 칸, 상점에서 삼) | 발로란트 밴달 근사(이름은 Rifle). 가격 80. 이동 속도 80% (달리기 5.4 · 걷기 3.28), 꺼내기 1.0초. 데미지 머리 160 / 몸통 40 / 다리 34 (머리 1발, 몸통 4발, 다리 5발), 사거리 제한 없음, 자동 9.75발/초(간격 0.1026초), 탄창 25발, 총 75발, 재장전 2.5초, 퍼짐 정지 0.25° / 걷기 ±3° / 달리기 ±15° (구간 27.5% / 65%), 반동 패턴 24발분 · 부드러움 0.05초 · 회복 20°/초, 연사 퍼짐 +0.4°/발 최대 +2.5° · 회복 0.4초. 데미지·연사·탄창·재장전은 출처 확인, 퍼짐 수치는 근사 |
| Gun_Pistol (2번 칸 시작 권총) | 발로란트 클래식 근사(2026-12-08, 수치는 공개 자료 기억값 + 근사). 반자동(누를 때마다 1발), 6.75발/초. 데미지 머리 78 / 몸통 26 / 다리 22 (머리 2발, 몸통 6발, 다리 7발), 사거리 제한 없음(거리 감쇠도 없음), 탄창 12발, **총 48발**(12 + 예비 36, 원작과 같음. 2026-12-08 사용자 "권총 한 바퀴 쉬웠다"로 120에서 줄임. Stage3 15마리를 권총만으로 깨려면 적당 평균 3.2발 → 머리 2발 위주 + 근접으로 메워야 함), 재장전 1.75초, 꺼내기 0.75초, 이동 85% (달리기 5.74 · 걷기 3.49, 2026-12-08 사용자 요청). 퍼짐 정지 0.4° / 걷기 1.5° / 달리기 3° (권총이라 이동 중에도 관대), 연사 퍼짐 첫 발 뒤부터 +0.5°/발 최대 +2.5° · 회복 0.3초, 반동 매 발 (오른쪽 0.15°, 위 0.9°) · 부드러움 0.05초 · 회복 25°/초 |
| Gun_EnemyPistol (몬스터) | 데미지 10 (부위 무관), 사거리 제한 없음 (쏘기 시작하는 거리는 EnemyStats 12m), 쿨다운 2초, 탄 5발(재장전 없음), 퍼짐 정지 ±4° / 걷기 ±12° / 달리기 ±25° (구간 27.5% / 65%), hitMask Default+Player |
| Stage1 | 허브형. 60×60m, 방 5개(시작·허브·서·동·북) + 4m 복도 4개. 몬스터 7마리 (서 2 / 동 2 / 북 3). 각 지키기 4: C 서쪽 방 문 북쪽 코너, F 동쪽 방 가림벽 북쪽 끝 뒤, A 북쪽 방 문 서쪽 코너, E 북쪽 방 남동 구석(입구에서 11m 옆) |
| Stage2 | 일직선형. 시작(남서) → 서쪽 방 → 기둥 4개 아레나 → 마지막 방(북동). 몬스터 10마리 (서 2 / 아레나 4 / 마지막 4). 각 지키기 5: C 서쪽 방 문 동쪽 코너, F 아레나 입구 남쪽 코너, D 아레나 북서 기둥 뒤, G 마지막 방 문 서쪽 코너, H 마지막 방 남쪽 벽(입구에서 11m 옆) |
| Stage3 | 순환 회랑형. 시작(남) → 남쪽 회랑 → 서·동 회랑 중 선택 → 북쪽 회랑 → 가운데 핵심 방(북쪽 입구 하나, 기둥 4개). 몬스터 15마리 (남 2 / 서 3 / 동 3 / 북 2 / 핵심 5). 소총으로 몸통만 쏘면 60발 필요 / 75발. 각 지키기 7: B 남쪽 회랑 입구 동쪽 코너, D 서 회랑 입구 서쪽 코너, G 동 회랑 동쪽 벽(복도에서 비스듬히 보임), I 북쪽 회랑 엄폐물 서쪽 끝(서쪽에서 올 때만 보임), L 핵심 방 입구 서쪽 코너, M 핵심 방 북동 기둥 뒤, O 핵심 방 남동 구석 |

# 작업 규칙
- 프리팹/GameObject 생성·수정은 MCP 명령을 사용하고, .unity/.prefab YAML 파일을 직접 편집하지 않는다
- 임시로 만드는 에디터 스크립트는 Editor/TemporaryGeneratedScripts 폴더에 두고 작업 후 삭제한다
- .meta 파일은 Unity가 자동 생성하므로 직접 만들지 않는다
- 스크립트 작성 후 컴파일 에러는 MCP 콘솔 조회 또는 ~/Library/Logs/Unity/Editor.log로 확인
- 한 번에 한 커밋씩만 진행하고, 사용자가 Play로 확인한 뒤 다음 커밋으로 넘어간다
- 기능을 끝내면 사용자가 직접 실행할 커밋 명령어(`git add` 대상 파일 명시 + `git commit -m`)를 함께 제시한다. 무관한 변경(예: MCP 플러그인이 바꾼 ProjectSettings, `.claude/skills/`)은 빼고, 에디터에서만 바뀌고 저장 안 된 에셋이 없는지 먼저 확인
- 씬을 수정했으면 사용자가 커밋하기 전에 알린다 (커밋 4에 몬스터 배치가 섞여 들어간 전례 있음)
- 다른 씬을 열기 전에 지금 씬에 저장 안 된 변경이 있으면 저장하지 말고 먼저 사용자에게 알린다 (2026-12-03 Stage1의 저장 안 된 몬스터 이동을 실수로 저장했다가 되돌린 전례)

# 진행 상황
- 커밋 0~26: ARPG 슬라이스(0~8, 2026-11-30 완료) → 슈터 전환(9~14) → 1인칭·발로란트식 사격(15~26). 자세한 내용은 `git log`
- 커밋 15~26은 커밋은 됐지만 사용자 Play 확인 표시(👌)를 아직 안 받았다

## 지금: 동전·상점 (2026-12-03 결정, 사용자 제안 "FPS형 RPG")
하나씩, Play 확인 후 다음으로.

| # | 커밋 | 상태 |
|---|---|---|
| 28 | refactor: 쿼터뷰 삭제, 1인칭 전용으로 정리 | [ ] 작업 완료, Play 확인 대기 |
| 29 | feat: 데미지에 부위 정보 싣기 (`IDamageable`) + 막타 부위 기록 | [ ] 작업 완료, Play 확인 대기 |
| 30 | feat: 동전 드롭 + 빨려 들어오는 줍기 + 지갑 + 동전 HUD | [ ] 작업 완료, Play 확인 대기 |
| 31 | feat: 지갑·보유 총 저장 (JSON 파일, 스테이지 클리어 시 확정, 사망 시 그 스테이지 몫 사라짐) | [ ] 작업 완료, Play 확인 대기 |
| 31.5 | feat: 총 무게에 따른 이동 속도 (소총 80%) | [ ] 작업 완료, Play 확인 대기 |
| 32 | feat: 무기 2칸 (1 주무기 / 2 권총, 숫자키 교체), 시작은 권총만, 권총 수치 다시 잡기, 총마다 모델 | [ ] 작업 완료, Play 확인 대기 |
| 33 | feat: 타이틀 화면 상점 (SHOP 버튼, 총 구매·장착, 바로 저장) | [x] 👌 |
| 33.5 | tune: 반동이 화면에 부드럽게 실리게 (한 프레임 순간이동 → 약 0.1초에 걸쳐) | [x] 👌 |
| 34 | chore: 밸런스 (소총 가격 80, 권총 탄 48발. 적 HP 150은 유지) | [ ] 작업 완료, Play 확인 대기 |
| 34.5 | feat: 총 사거리 제한 없앰 (벽에 막힐 때까지 날아감). 몬스터가 쏘기 시작하는 거리 12m는 EnemyStats로 옮겨 유지 | [ ] 작업 완료, Play 확인 대기 |
| 35 | feat: 상점 총 추가 (주무기·보조무기 종류) + 가격 다시 맞추기 | [ ] 34에서 분리 (사용자 결정) |
| 27 | feat: 몬스터 조준 규칙 (머리/몸통 중 어디를 노릴지) 및 난이도 재조정 | [ ] 총 구성이 바뀌므로 35 뒤로 미룸 |

## 열린 항목
- **상점에서 팔 총 목록과 가격** (커밋 35): 지금 있는 총은 소총·권총뿐이라 소총을 사면 동전 쓸 곳이 없다. 저격총·더 센 권총·기관단총 등 몇 개를 더 만들지 정하고, 가격은 한 바퀴 32~64개 기준으로 다시 맞춘다
- **권총 첫 바퀴 난이도**: 2026-12-08 사용자 "쉬웠다" (탄 120발 시절) → 커밋 34에서 탄 48발로 줄임. Stage3을 권총만으로 해 본 체감 대기. 너무 빡빡하면 탄을 60~72발로 되돌리거나 Stage3 적 수를 줄인다
- 피격 방향 표시, 근접을 원형 → 부채꼴로 (1인칭에서 뒤까지 맞는 게 어색함)
- 각 지키는 적의 반응속도: 아직 첫 발 지연(쿨다운 2초의 50~100% = 1~2초)을 그대로 씀 — 너무 느리면 홀더 전용 반응시간을 `EnemyStats`에 두는 것을 검토
- 난이도: 마지막 "쉽다" 피드백(2026-12-01)은 몬스터 사격·순찰·시야와 1인칭 이전 것이라 다시 봐야 함. 조절 손잡이: `Gun_EnemyPistol`(데미지·퍼짐·쿨다운·탄 수), `EnemyStats_Grunt`(시야·사격 거리·속도·HP), 몬스터 수, 플레이어 HP
- 몬스터는 탄이 남아 있어도 2m 안으로 붙으면 근접을 같이 한다 (사용자 이의 없음). '탄 소진 후에만 근접'으로 바꿀지는 미정
- 체감 피드백 대기 중: 몬스터 이동속도 4.3
- 모든 스테이지에 방 바깥이 벽에 갇힌 빈 바닥(NavMesh 섬)으로 남아 있음. 게임 진행엔 문제없고, 1인칭에선 안 보여서 우선순위 낮음

# 기타 참고사항
- 기능 하나씩 작게 요청하고 리뷰하는 방식 선호
- MCP 플러그인 토큰이 만료된 적 있음. 명령이 안 먹으면 AI Game Developer 창에서 재로그인
- Play 모드에서 에디터가 포커스를 잃으면 Input System이 마우스를 리셋해 입력 시뮬레이션이 씹힌다. 실제 키·마우스 입력 검증은 사용자가 직접 해야 함
- 물리 충돌체 위치는 다음 물리 스텝에 반영된다 (`autoSyncTransforms=false`). 테스트에서 `Warp`한 직후 같은 프레임에 레이/구체 검사를 하려면 `Physics.SyncTransforms()`를 먼저 불러야 함
- `NavMeshAgent.Warp` 직후엔 transform 높이가 NavMesh 높이(y≈0)라 몸 중심(y≈1)보다 1m 낮다 (baseOffset은 다음 프레임에 반영). 같은 프레임에 수평 레이(시야·사선) 판정을 테스트하면 빗나간다 → 눈높이에 임시 캡슐(Player 레이어)을 두고 판정한 뒤 지운다
- 검증 방법: `csharp-exec`에서 `await Task.Delay(ms)`를 쓰면 그동안 Play 모드 프레임이 돈다. 몬스터 상태·HP·탄을 시간별로 샘플링해 동작을 확인할 수 있음. 피격 테스트 때는 플레이어 `Health.Initialize(1000)`으로 죽지 않게 함. 사격은 `PlayerGunner`의 private `HandleTrigger(true)`를 리플렉션으로 부르거나, `HitscanShooter.Fire`에 적 `Head`·`Body` 위치를 직접 겨눠 확인할 수 있음
- 이 에디터는 Play를 누르면 타이틀 씬에서 시작할 때가 있다. 스테이지 시험은 Play 후 `SceneManager.LoadScene(1)`로 불러온다
- 화면 확인: MCP `screenshot-game-view`(Game 창 그대로, HUD 포함)와 `screenshot-scene-view`를 켜 둠. UI·연출 변경은 Play 모드에서 캡처해 눈으로 확인한다. 편집 모드 Game 뷰의 HUD는 프리팹의 자리표시 문구(STAGE 1 / 1 등)라 실제 값은 Play에서 봐야 함. `screenshot-camera`는 꺼져 있고, 켜도 Screen Space Overlay UI는 안 찍힘. 도구가 안 보이면 Window → AI Game Dev → Tools에서 켜져 있는지 확인
- Inspector에서 사용자가 바꾼 에셋 값은 저장(⌘S) 전까지 디스크에 안 써진다. 커밋 명령어 주기 전에 `EditorUtility.IsDirty` 확인, 필요하면 `AssetDatabase.SaveAssetIfDirty`
- SO에 새 필드를 추가하면 기존 .asset은 C# 초기값을 쓰지만, 의도한 값은 SerializedObject로 명시적으로 넣고 저장한다 (지운 필드는 저장할 때 YAML에서 정리됨)
- 스크립트 클래스 이름을 바꿀 땐 .cs와 .meta를 같이 `git mv`하면 GUID가 유지돼 프리팹 연결이 안 끊긴다 (`PlayerViewMode` → `PlayerFirstPersonView`에서 쓴 방법)
- `csharp-exec` 스니펫엔 UnityEditor가 using돼 있어 `BodyPart`가 `UnityEditor.BodyPart`와 겹친다 → `Allike.Core.BodyPart`로 쓴다
- `csharp-exec`에서 컴포넌트에 `??`를 쓰면 Unity의 가짜 null 때문에 오동작한다. `GetComponent<T>() != null`로 명시 비교
- URP 카메라의 `cullingMask`를 0(Nothing)으로 두면 Solid Color로도 화면이 지워지지 않아 이전 프레임 찌꺼기가 보인다. UI만 있는 씬이라도 Everything으로 둔다
- `InputSystemUIInputModule.actionsAsset`을 코드로 넣으면 InputActionReference 10개가 씬에 복사돼 박힌다. 대신 SerializedObject로 `m_PointAction` 등에 DefaultInputActions 에셋의 하위 참조를 직접 넣는다
- MCP 플러그인이 `ProjectSettings.asset`의 define 심볼(`UNITY_MCP_DEPS_xx`)을 스스로 바꾼다. 기능 커밋에 섞지 말고 별도 chore 커밋으로
