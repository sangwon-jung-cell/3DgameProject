# 프로젝트 개요
- 프로젝트명: allike
- **1인칭 슈터 + 동전·상점 성장**. 스테이지 3개를 차례로 깨는 한 바퀴(런) 동안 적을 잡아 동전을 모으고, 타이틀 화면의 상점에서 더 좋은 총을 사서 다음 바퀴를 더 강하게 시작한다
- 흐름: 디아블로형 ARPG 슬라이스(2026-11-30 완료) → 쿼터뷰 탑다운 슈터(2026-12-01) → 1인칭 확정·쿼터뷰 삭제 + 동전·상점 방향 결정(2026-12-03) → **스테이지 3개를 없애고 안개 낀 숲 맵 하나 + 10웨이브 생존으로 전환(2026-12-09)**. 지금 문서는 1인칭 슈터 기준이고, 탑다운·ARPG 시절 내용은 지웠다 (필요하면 git 기록 참고)
- Unity 6000.6.1f1 / URP 17.6, MacBook Air (Apple Silicon) 개발. 칩 내장 GPU이고 팬이 없어 열이 쌓이면 성능이 떨어진다 → 그래픽 설정은 가볍게 유지 (60fps 상한, SSAO 끔, 그림자 2단계 30m)
- 1인 개발, 바이브코딩으로 진행 중

# 게임 방향 (2026-12-03 동전·상점 확정 → 2026-12-09 숲 웨이브 생존으로 전환)
## 한 판의 흐름 (커밋 37, 2026-12-09 사용자 결정)
1. 타이틀 화면: START / **SHOP** / QUIT. 시작 전에 상점에서 총을 사고 고를 수 있다
2. START → 숲(`Forest`) 가운데 **지킬 집** 안에서 시작. 3초 뒤 1웨이브. 웨이브마다 숲 가장자리 아무 데서나 좀비(적)가 나와 **집으로 몰려가 벽을 두드리고**, 가까이서 보이는 플레이어는 쫓아와 할퀸다 (커밋 38). 적을 잡으면 동전이 떨어진다
3. 웨이브의 적을 다 잡으면 **탄약만 가득** 채우고 8초 쉰 뒤 다음 웨이브 (HP는 회복 없음)
4. **10웨이브를 다 깨면 승리** → 이번 판 동전 확정·저장 → 타이틀. **중간에 죽거나 집이 무너지면 이번 판 동전은 전부 사라지고** 타이틀로 (중간에 나가기는 없음 — 사용자 결정). 집 HP도 회복 없음
- 상점은 **타이틀 화면에만** 있다. 한 판 도중엔 장비가 바뀌지 않는다

## 동전
- 적을 처치하면 그 자리 바닥에 동전이 떨어지고, 플레이어가 가까이 가면 빨려 들어온다
- 개수는 **막타가 맞은 부위**로 정한다: 머리 2개 / 몸통·다리·근접 1개
- 구현 (커밋 30): 적의 `CoinDropper`가 `Health.OnDied`에서 `Health.LastHit`을 보고 `CoinSettings.GetCoinCount`만큼 `Coin` 프리팹을 만든다. 동전은 죽은 자리 둘레 0.42~0.7m의 NavMesh 위로 포물선을 그리며 튀고(0.45초), 바닥 0.25m 위에서 돌며 떠 있다가, 플레이어 가슴이 3m 안에 오면 가속하며 날아와(4m/s에서 시작, 30m/s², 최고 25m/s) 0.35m 안에 닿으면 `Wallet`에 들어간다. 콜라이더가 없어 사격·이동 판정에 끼지 않는다
- **웨이브를 깨는 순간 바닥에 남은 동전은 바로 지갑(미확정)에 들어간다** (`Coin.CollectAllRemaining`, `WaveDirector`가 부름). 줍느라 쉬는 시간을 다 쓰지 않게. `CoinDropper`는 OnEnable에서, `WaveDirector`는 적을 만든 직후 `OnDied`를 구독해서 마지막 적의 동전도 이 목록에 들어 있다
- `Wallet`(static)은 확정 몫(`BankedCoins` = 저장 파일의 coins)과 이번 판 미확정 몫(`PendingCoins`)을 나눈다. 화면엔 둘의 합(`Coins`). 줍기 → 미확정, 승리(10웨이브 클리어) → `ConfirmPending`으로 확정·저장, 사망 → `DiscardPending`. 숲 `WaveDirector.Awake`에서도 미확정을 한 번 비운다. 죽은 뒤엔 동전이 빨려 오지 않는다 (버린 뒤 또 들어오지 않게)
- 한 판(10웨이브)에 적이 4 + 6 + … + 22 = 130마리라 동전은 130개(전부 몸통) ~ 260개(전부 머리). 상점 가격(소총 80)은 스테이지 시절(한 바퀴 32~64개) 기준이라 다시 맞춰야 함

## 무기 칸
- 2칸만 쓴다: **1번 = 주무기**(소총·저격총 등), **2번 = 보조무기**(권총류). 3번 칼은 만들지 않는다 (V 근접 할퀴기가 그 역할. 원래 스페이스였는데 커밋 37.5에 스페이스가 점프가 되며 V로 옮김)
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
- 동전 확정 시점: 한 판에서 주운 동전은 **10웨이브를 다 깨야 확정·저장**된다. 죽거나 도중에 게임을 끄면 이번 판 몫은 전부 사라진다
- 상점에서 사거나 장착을 바꾸면 바로 저장 (구매는 동전·산 총·장착을 한 번에 씀)
- 알려진 허점: 1스테이지만 깨고 끄기를 반복해도 동전이 쌓인다. 정상 플레이와 버는 속도가 같아서 막지 않는다

## 넣지 않는 것
- 레벨·경험치·스킬 트리. 성장은 돈 + 총 구매뿐
- 싸우는 도중 탄약 보충 (탄은 웨이브 사이 쉬는 시간에만 가득 채움 — `PlayerGunner.RefillAllAmmo`). HP 회복도 없음
- 애니메이터·애니메이션 클립 (프리미티브 도형으로 진행. 움직임이 필요하면 코드로 짧게 — 총 킥 `WeaponHolder`, 좀비 공격 숙이기 `EnemyAttackMotion`), 오디오, VFX (SkillData에 이펙트 프리팹 슬롯만 비워둠)
- 게임 매니저 싱글톤, 오브젝트 풀링 (웨이브 적은 `WaveDirector`가 그때그때 Instantiate하고 죽으면 Destroy. 동시에 최대 8마리라 풀링 없이 충분)
- 앉기 (점프는 커밋 37.5에 넣음)

# 환경
- 입력: Input System (신형) 사용 — 레거시 `Input` 클래스 사용 금지
- 카메라: 자체 `FirstPersonCameraFollow`가 플레이어 눈 위치·시선에 붙는다
- 이동: NavMesh (AI Navigation 패키지) 기반, CharacterController 미사용
  - 몬스터: NavMeshAgent 경로 추적
  - 플레이어: WASD 직접 이동 (`NavMeshAgent.Move`). 벽은 NavMesh 경계가 막고, 몬스터와의 몸 충돌은 `SphereCast`로 처리. 몸은 마우스 좌우로 돌림. 점프 중엔 NavMesh를 떠나 물리 충돌로만 막힌다 (아래 '점프')
- 에디터 조작: Unity MCP 서버로 Claude가 에디터를 직접 조작
- UI: TextMeshPro (Essentials 임포트 완료, `Assets/TextMesh Pro/`). 기본 폰트 LiberationSans에 **한글 글리프가 없어 UI 문구는 영어로** 쓴다 (한글 쓰면 □로 나옴)

## 조작 (InputSystem_Actions의 Player 맵)
| 액션 | 바인딩 | 동작 |
|---|---|---|
| Move | WASD / 방향키 / 패드 왼쪽 스틱 | 몸 기준 직접 이동 (W = 정면) |
| Look | 마우스 이동량 | 좌우 = 몸 회전, 위아래 = 고개 (±85°) (템플릿 액션 재사용, 패드 스틱 감도는 미조정) |
| FireGun | 좌클릭 (누르고 있으면 연사) | 히트스캔 사격. 자동 소총은 누르는 동안 9.75발/초 |
| Jump | 스페이스 / 패드 A | 점프 (발로란트 근사, 아래 '점프'). 템플릿에 있던 액션을 그대로 씀 |
| MeleeAttack | V | 근접 범위 공격 (할퀴기). 2026-12-09 스페이스 → V (FPS에서 흔한 빠른 근접 키. 발로란트엔 빠른 근접 키가 없음) |
| Reload | R | 재장전 |
| Walk | 왼쪽 Shift (누르는 동안) / 패드 왼쪽 스틱 누르기 | 걷기 (빈손 4.1m/s × 총 이동 배율). 걷기 퍼짐이 적용됨 |
| SelectPrimary / SelectSecondary | 1 / 2 | 1번 칸(주무기) / 2번 칸(권총)으로 바꿔 들기. 빈 칸이면 무시 |
- 템플릿에 원래 있던 `Attack`(좌클릭)·`Sprint`(Shift) 액션은 같은 키를 쓰지만 코드에서 읽지 않으므로 무시해도 됨 (`Jump`는 커밋 37.5부터 씀)

# 폴더 구조
```
Assets/
├── Scripts/
│   ├── Core/       Health, IDamageable, DamageInfo(데미지량 + 부위 + 총/근접, BodyPart·DamageKind enum), FrameRateLimiter(static, 60fps 상한)
│   ├── Player/     PlayerInputReader, PlayerMover, PlayerSkillCaster,
│   │               PlayerGunner, PlayerStats(SO), PlayerFirstPersonView, WeaponHolder
│   ├── Combat/     SkillData(SO), SkillExecutor, GunData(SO), GunCatalog(SO), WeaponSlot(enum), HitscanShooter(static), HitscanTracer, HitZone(콜라이더의 부위 표시)
│   ├── Enemy/      EnemyStats(SO), EnemyBrain, EnemyAttacker, EnemyAttackMotion(공격 때 윗몸 숙이기), EnemyGunner(지금 Enemy_Grunt에선 꺼 둠), SightCone(static)
│   ├── Camera/     FirstPersonCameraFollow
│   ├── Stage/      WaveDirector(한 판 진행), WaveSettings(SO), EdgeSpawnPicker(static, 나올 자리), DefenseBase(지킬 집), StageOrder(static, 빌드 순서 상수). 폴더·네임스페이스 이름은 스테이지 시절 그대로 둠
│   ├── Economy/    Wallet(static), SaveFile(static), SaveData, Loadout(static, 장착 총 읽기·쓰기), GunShop(static, 구매 규칙), CoinSettings(SO), Coin, CoinDropper(적에 붙음)
│   ├── Editor/     SaveDataMenu (에디터 전용 메뉴, `Allike.EditorTools`)
│   └── UI/         AmmoHud, WaveHud, HealthHud, CoinHud, TitleMenu, ShopMenu, ShopRow (조준점은 UI 프리팹의 항상 켜진 `Crosshair` 오브젝트)
├── Data/           SO 인스턴스(.asset) — Player/, Enemy/, Skills/(스킬·총), Economy/(CoinSettings), Stage/(WaveSettings)
├── Prefabs/        Player, Enemy_Grunt(웨이브 적), MainCamera, UI, WaveDirector(커밋 37에 StageDirector에서 이름 바꿈, GUID 같음), House(지킬 집, 아래 '지킬 집'), Coin(루트에 Coin, 자식 Visual = 콜라이더 없는 원기둥 0.3m 동전, 그림자 없음)
│                   Forest/: 숲 프리팹 Tree_Pine·Tree_Broadleaf·Bush·Rock_Low·Rock_Tall·Log + Meshes/Mesh_Cone(침엽수 잎용 10각 원뿔, 밑면 반지름 1·높이 1)·Mesh_GableRoof(집 박공 지붕 삼각기둥, 1×1×1, 아랫면 = 천장)
│                   Player·Enemy_Grunt는 자식 `Tracer`(LineRenderer + HitscanTracer)에 예광선을 둔다 (Enemy_Grunt 것은 총과 함께 꺼 둠)
│                   Player는 자식 `Weapon`(기준점) > `Mount`(받침, 실행 중 총 모델이 여기 생김)
│                   Weapons/VM_Rifle·VM_Pistol: 1인칭 총 모델 (Weapon 레이어, 콜라이더·그림자 없음, 자식 `Muzzle` = 총구 끝)
│                   Enemy_Grunt·Player 몸은 루트에 메시·콜라이더 없이 자식 Head(구)·Body(상자)·Leg_L/R(상자), 각각 HitZone. 적만 판정 없는 Eye_L/R
│                   Enemy_Grunt는 Head·Body·Eye_L/R가 허리 축 `UpperBody`(루트 -0.15 = 바닥 0.85m, 다리 꼭대기) 아래에 있다 (커밋 39, 공격 모션용)
├── Scenes/         Title(빌드 0번), Forest(빌드 1번, 숲 맵. `Forest/NavMesh-Level.asset`). Stage1을 이름만 바꾼 것이라 GUID 같음. Stage2·3은 2026-12-09 삭제
├── Settings/       URP 설정 (PC_RPAsset·PC_Renderer. SSAO 끔, 그림자 2단계 30m)
├── Input/          InputSystem_Actions.inputactions
├── Materials/      구분용 단색 머티리얼 (M_Tracer·M_TracerEnemy·M_EnemyEye는 URP Unlit, 적 예광선은 붉은색, 적 눈은 노랑, M_Gun은 어두운 회색 Lit, M_Coin은 금색 Lit + 발광. 숲: M_Grass·M_Dirt·M_Bark·M_PineNeedles·M_Leaves·M_Bush·M_Rock, 집: M_HouseWall·M_HouseRoof·M_HouseFloor, 모두 Lit 거의 무광)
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
  - **벽 너머는 안 맞는다** (커밋 38): `SkillData.obstacleMask`(두 스킬 모두 Default)가 시전 중심 → 맞은 콜라이더 중심 사이를 막으면(`Physics.Linecast`) 그 콜라이더는 건너뜀. 같은 대상의 다른 부위가 보이면 그쪽으로 맞음. 집 창문으로는 닿고 막힌 벽으로는 안 닿음 (Play 확인)
- **히트스캔 사격**: 3D 레이캐스트. 플레이어는 눈(`PlayerMover.EyePosition`)에서 시선 방향(고개 위아래·반동 포함 = 화면 중앙)으로, 몬스터는 몸 중심 높이 총구(`HitscanShooter.MuzzlePosition`)에서 수평으로 쏜다. `GunData` + `HitscanShooter`(퍼짐·판정·예광선)를 플레이어(`PlayerGunner`)와 몬스터(`EnemyGunner`)가 공유. 벽·장애물에 막히고 `HitscanTracer`가 예광선을 보여줌
  - **사거리 제한 없음** (2026-12-09 사용자 결정): 판정 레이 길이가 무한(`HitscanShooter.MaxShotDistance`)이라 탄은 벽·적·플레이어 등 무언가에 닿을 때까지 날아간다. `GunData.range`는 지웠다. 아무것도 안 맞으면(하늘) 예광선만 200m(`MissTracerLength`)까지 그린다. 씬 뷰 기즈모 선은 20m(`PlayerGunner.GizmoRayLength`)
- **부위별 데미지**: 적은 머리·몸통·다리 콜라이더가 따로 있고 각각 `HitZone`이 부위를 표시. `HitscanShooter`가 맞은 콜라이더의 부위로 `GunData.GetDamage`(머리 `headDamage` / 몸통 `damage` / 다리 `legDamage`)를 고름. `HitZone`이 없는 콜라이더는 몸통. Health는 루트에 있고 `GetComponentInParent`로 찾음
- **자동 연사**: `GunData.IsAutomatic`이면 누르는 동안 연사. 연사 속도가 프레임 경계에 깎이지 않게 쿨다운 넘친 시간(최대 1프레임)을 다음 발로 넘김 (실측 9.69발/초, 넘기지 않으면 8.6)
- **연사 퍼짐**: `PlayerGunner`가 이번 연사 발수(`shotsInSpray`)를 세고 `GunData.GetSprayExtraAngle`이 추가 퍼짐을 정함. 소총은 1~3발 첫 발 정확도(0.25°), 4발째부터 +0.4°씩, 최대 +2.5°. 이동 퍼짐에 더해진다. 마지막 발 뒤 '발사 간격 × 1.5'(0.15초)가 지나면 회복 시작, 최대에서 0.4초 만에 0
- **반동**: `GunData.recoilPattern`(연사 n번째 발 직후 시선이 튀는 양, x = 오른쪽 / y = 위)대로 매번 같은 모양으로 튄다. `PlayerGunner`가 쏠 때마다 `PlayerMover.AddRecoil` → 마우스 시선과 따로 `recoilOffset`에 쌓이고 `LookRotation`에 더해져 화면과 다음 탄이 같이 올라감 → 마우스를 내려 잡는 연습. 한 프레임에 튀지 않고 부드럽게 실린다 (아래 '반동 부드러움'). 놓으면 연사 퍼짐과 같은 때부터 `recoilRecoverySpeed`로 반동만 0으로 돌아옴 (잡느라 내린 마우스는 그대로). 패턴 인덱스는 `shotsInSpray`라 짧게 끊어 쏘면 앞쪽으로 돌아감
  - **반동 부드러움** (2026-12-08, 사용자 피드백 "화면이 순간이동하듯 튐"): `PlayerMover`가 반동을 목표(`recoilTarget`, 쏠 때 바로 더하고 회복 때 0으로 줄임)와 실제 시선(`recoilOffset`)으로 나누고, 실제 시선이 `Vector2.SmoothDamp`(임계 감쇠, 넘치지 않음)로 목표를 따라간다. 화면·탄 방향·총 모델 기준점 모두 실제 시선을 쓴다. 부드러움은 `GunData.recoilSmoothTime`(소총·권총 0.05초 → 약 50ms에 60%, 100ms에 90%; 0이면 예전처럼 한 프레임에 튐)을 `PlayerGunner`가 총을 들 때 `SetRecoilSmoothTime`으로 넘긴다. 연사 중엔 스프링 속도가 이어져 계단 없이 쭉 올라가고, 다음 발을 쏠 때 남은 차이는 0.1~0.15°라 패턴·총 상승량(소총 약 6.2°)은 그대로
  - 소총 패턴(근사, 원작 수치 미공개 — "처음 몇 발은 위로, 이후 좌우(왼쪽 먼저)"에 맞춤): 1발 정확 → 2~9발 위로 누적 약 6° → 10~17발 왼쪽으로 서서히 -3.5°까지 → 18~25발 오른쪽으로 +1.0°까지. 좌우는 한 방향 8발(약 0.8초)씩 가속했다 감속하며 넘어감 (사용자 피드백으로 폭 1.5배, 전환 느리게 조정한 값)
- **이동 중 탄 퍼짐** (발로란트식 3단계): 속도 비율(`PlayerMover`/`EnemyBrain.NormalizedSpeed`, 달리기 최고 속도 기준)로 `GunData.GetSpreadAngle`이 구간을 고르고, 그 각도를 반지름으로 하는 원뿔 안에서 무작위로 틀어짐 (`Random.insideUnitCircle`). 27.5% 이하 = 정지 퍼짐, 65% 이하 = 걷기 퍼짐, 그 위 = 달리기 퍼짐
  - 쏘는 쪽이 퍼짐 각도를 구해 `HitscanShooter.Fire`에 넘긴다 (커밋 37.5에 속도 비율 대신 각도를 넘기게 바꿈). 몬스터는 `GetSpreadAngle(속도)`, 플레이어는 `GetSpreadAngle(속도, 공중인지, 착지 뒤 시간)`
- **점프 퍼짐** (플레이어만): 공중이면 `GunData.airborneSpreadAngle`(소총 15° · 권총 5°, 발로란트 수치 미공개라 근사 — 소총은 달리기 퍼짐과 같게), 착지하고 `landingSpreadDuration`(0.225초) 동안은 `landingSpreadAngle`(소총 7° = 발로란트 패치 1.09 값, 권총 3° 근사). 둘 다 이동 퍼짐과 비교해 큰 쪽. 연사 퍼짐은 그 위에 더해짐
- **몬스터 사격** (지금 꺼 둠 — 아래 '몬스터 AI'): Chase·Attack 상태에서 쏜다 (가까우면 근접과 병행). 플레이어가 `EnemyStats.FireRange`(12m) 안에 있어야 방아쇠를 당긴다 — 탄 자체는 사거리 제한이 없지만, 멀리서 달리며 쏘면 퍼짐(±25°)으로 5발을 허공에 버리므로 예전 총 사거리 12m를 그대로 옮겨 둠 (`EnemyGunner.TryGetLineOfFire`가 이 거리로 레이를 쏨). 연사 퍼짐 없음 (`EnemyGunner`가 추가 퍼짐 0을 넘김). 탄은 `GunData.StartingTotalAmmo`(5발)뿐이고 재장전·보충 없음. 교전 시작 후 첫 발은 쿨다운의 50~100% 무작위 지연(일제 사격 방지), Patrol 동안은 쿨다운이 흐르지 않음. 퍼짐 없이 쏜 레이가 플레이어에 닿을 때만 쏜다 (벽 너머로 탄 낭비 방지)

## 몸 치수 (사람 비율 근사, 루트 = 바닥 +1m)
- 적·플레이어 같음: 키 1.83m, 다리 0~0.85m(두 다리 각 0.18×0.22), 몸통 0.85~1.53m(폭 0.5 × 두께 0.3), 머리 지름 0.3m(중심 1.68m)
- 눈높이(기준점 +0.7m = 바닥 약 1.75m)라 수평 조준이 곧 적 머리 높이
- 적 머리 정면에 노란 Unlit 눈 2개(판정·그림자 없음)로 보는 방향 표시. 플레이어는 눈 없음
- 플레이어 몸에도 부위별 `HitZone`이 있지만 몬스터 총은 부위 무관 10이라 지금은 차이 없음
- **이동 반지름 0.3**: NavMesh 굽기용 에이전트 타입 Humanoid(`ProjectSettings/NavMeshAreas.asset`)와 Player·Enemy_Grunt의 NavMeshAgent 반지름이 모두 0.3. 벽에서 0.3~0.4m까지 붙고, 플레이어 몸 막기 SphereCast도 이 반지름이라 적과 중심 0.5m까지 붙음. 굽기 높이·경사는 2m, 45°

## 몬스터 AI
- **좀비는 집을 노린다** (커밋 38, 2026-12-12 사용자 결정 "집으로 가되 가까운 나는 공격"): `WaveDirector`가 좀비를 만들 때 `EnemyBrain.SetBaseTarget(집 Health, 두드리는 자리, 집 가운데)`를 부른다
  - 평소: `MoveToBase`(자리로 걸어감) → 자리에서 1.2m 안이면 `AttackBase`(멈춰서 집을 보고 `EnemyAttacker`가 1.2초마다 집 Health를 8씩 직접 깎음, 콜라이더 판정 없음). 1.8m 넘게 밀리면 다시 걸어감
  - 플레이어로 돌아서기: 플레이어가 `EnemyStats.playerAggroRange`(6m, 수평) 안이고 **벽에 가리지 않으면**(`SightCone` 360°) `Chase` → `Attack`. 한번 쫓으면 8m(6 + 2) 넘게 멀어져야 집으로 돌아감 (그동안은 벽에 가려져도 쫓음 → 창문으로 본 집 안 플레이어에겐 문으로 돌아 들어온다)
  - → 막힌 벽 앞의 좀비는 집 안 플레이어를 못 봐서 계속 벽을 두드린다. 집 안에만 숨어 있으면 집이 깎이므로 창문·문으로 쏘거나 나가서 처리해야 함
  - 근접 `Attack` 시작·유지에도 벽에 가리지 않아야 한다 (`HasMeleeLineOfSight`). 막혀 있으면 멈추지 않고 경로대로 계속 걸어감
  - 집이 없는 씬이면(`DefenseBase` 없음) 예전처럼 플레이어만 쫓는다
- **지금 몬스터는 근접만 한다** (2026-12-09 사용자 결정): `Enemy_Grunt` 프리팹의 `EnemyGunner` 컴포넌트와 자식 `Tracer`를 **꺼 두었다** (지우지 않음 — 나중에 총 쏘는 적 종류를 만들면 다시 켜면 된다). `EnemyBrain.IsRangedMode`가 false라 `AttackRange`(2m)까지 붙어 `EnemyAttacker`로 할퀸다 (`Skill_EnemyClaw` 8 데미지 · 반경 2.2m · 1.2초). 아래 사격 관련 설명은 총을 켠 몬스터 기준
- **공격 모션** (커밋 39, 사용자 요청 "간단하게"): `EnemyAttacker`가 휘두를 때마다(플레이어 할퀴기·집 두드리기, 빗나가도) `OnAttacked`를 발행하고, `EnemyAttackMotion`이 `UpperBody`를 허리 축으로 앞으로 35° 숙이고 0.12m 내민다. 0.08초에 확 숙이고(감속) 0.06초 멈췄다가 0.3초에 부드럽게 선다 (합 0.44초 < 공격 간격 1.2초). 데미지는 휘두르는 순간 이미 들어가고 모션은 그때 시작 (예고 동작 없음, 타이밍 그대로). 머리·몸통 콜라이더도 같이 움직여 숙인 동안 머리 판정이 앞으로 약 0.5m 나온다. 값은 Enemy_Grunt 프리팹 EnemyAttackMotion Inspector
  - Play 확인: 1웨이브 집 두드리기 8번 → 8번 다 35°까지 숙였다 0°로 돌아옴, 플레이어 할퀴기 4번(32 데미지) → 매번 숙임
- **몬스터는 씬에 배치하지 않고 웨이브로만 나온다** (`WaveDirector`가 `Enemy_Grunt`를 Instantiate). 나오자마자 `EnemyBrain.Alert()`로 맞았을 때와 같은 경계 상태가 되어 시야와 상관없이 끝까지 쫓아온다. 아래 순찰·발견·각 지키기는 코드엔 남아 있지만 웨이브 적은 쓰지 않는다
- `EnemyBrain` 단일 상태 머신: Patrol → Chase → Attack → Dead
- **순찰(Patrol)**: 무작위 방향으로 `PatrolLegDuration`(2초)씩 느리게 걷고 방향을 바꾸기를 반복 (멈춤 없음). 목적지는 '순찰 속도 × 2초' 앞이고 `NavMesh.Raycast`로 벽 앞까지 자름. 벽에 바로 막히는 방향은 최대 8번 다시 뽑음. 배치 위치(`Start`에서 NavMesh 위로 잡음)에서 `PatrolLeashRadius`(6m)보다 멀어지면 다음 방향은 배치 위치 쪽 ±60° 안에서 뽑음 (실측 평균 4.3m, 최대 8.4m). 첫 구간 길이는 무작위라 모두 같은 박자로 돌지 않음. 추적을 포기하면 순찰로 복귀해 서서히 배치 위치로 돌아옴
- **발견**: 눈앞 부채꼴 시야만 (`SightCone`: 거리 20m + 시야각 135° + 벽에 가리지 않음). 순찰 중엔 걷는 방향이 시선이라 등 뒤로 몰래 접근 가능. 시선은 `EnemyStats.SightMask`(Default+Player)로 판정해서 다른 몬스터 뒤의 플레이어도 보임
- **추적**: 일단 발견하면 거리만 봄 (포기 25m). 모퉁이로 숨어도 쫓아오고 우회는 NavMesh가 처리
- Attack(멈추는 거리)은 탄에 따라 바뀜 (총이 꺼져 있으면 항상 근접 쪽): 탄이 남았으면 `ShootRange`(10m) 안 + `EnemyGunner.HasLineOfFire()`일 때 멈춰서 사격, 다 쓰면 `AttackRange`(2m)까지 다가가 근접. 사격 중 플레이어가 기둥 뒤로 숨으면 다시 Chase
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
- **점프** (커밋 37.5, 발로란트 근사): 스페이스를 누른 순간 땅에 있으면 뛴다 (누르고 있어도 한 번, 이단 점프 없음)
  - 높이 1.15m · 체공 0.672초 → 중력 20.4m/s²(8h/t²) · 뛰는 속도 6.85m/s(4h/t). 출처: 발로란트 리플레이를 파싱한 커뮤니티 측정 (github.com/BuddyKang/Valo_Study_SlientJump, 수직 이동 115·체공 약 672ms. 단위가 적혀 있지 않아 언리얼 단위 = cm로 봄). 실측 체공 0.675초 · 최고 1.149m
  - **몸 위치는 `PlayerMover`가 직접 정한다** (커밋 38.5, `agent.updatePosition = false`): 땅에선 `agent.Move` 뒤 몸을 `agent.nextPosition`에 맞춘다 (**nextPosition은 NavMesh 높이 + baseOffset 1이 이미 더해진 몸 자리** — 또 더하면 1m 떠 있음). 공중에선 몸을 (뛴 자리 땅 높이 + 1 + 점프 높이)에 직접 두고, 포물선 식으로 옮겨 프레임 속도와 상관없이 같은 높이
  - **공중에선 NavMesh를 떠난다** (커밋 38.5, 사용자 요청 "바닥의 나무를 점프로 넘게"): 수평 이동을 지금 높이의 몸 캡슐(반지름 0.3, 키 = 에이전트 높이 2m, 발바닥 0.05m 띄움)로 `PlayerMover.airObstacleMask`(Default = 나무 줄기·바위·통나무·집 벽·천장) + `bodyBlockMask`(몬스터)에 `CapsuleCast`해 막고, 막히면 면을 따라 미끄러진다 (`ResolveAirCollisions`). 발이 장애물 위로 높으면 캡슐이 위로 지나가 넘어간다
    - 통나무(지름 0.7m): 발이 0.75m 넘는 시간 약 0.4초라 달리며(5.4m/s) 1.4~2.2m 앞에서 뛰면 넘음. 걸어서(3.3m/s) 1.5m 앞에서 뛰어도 넘음 (Play 확인). 뛰지 않거나 너무 일찍 뛰면 못 넘음
    - 낮은 바위(꼭대기 약 1.4m)·키 큰 바위·나무 줄기·집 벽은 못 넘음. 다만 기울어진 낮은 바위의 낮은 모서리(약 0.77m)엔 잠깐 얹혔다 미끄러질 수 있음
    - 올라가다 머리가 막히면(집 천장, 문틀 2.2m) 거기서 떨어지기 시작하고, 내려가다 발이 막히면(통나무 위) 그 높이에 얹힌다 (`IsBodyBlockedAt`, `CheckCapsule`, 몬스터는 안 봄). 얹혀서 0.5m/s보다 느리면 가장 가까운 NavMesh 쪽으로 1.5m/s로 미끄러뜨린다 (위에서 다시 뛸 수 없어 갇히지 않게)
    - 맵 끝: 착지할 NavMesh가 1m(`AirOffMeshTolerance`) 안에 없는 쪽으로는 공중에서도 안 나감 (통나무 위 한가운데는 NavMesh에서 0.65m라 괜찮음)
    - 착지: 발밑에서 2m 안의 가장 가까운 NavMesh 자리로 `agent.Warp` 후 몸을 맞춤. 장애물 바로 옆(NavMesh가 0.3m 깎인 곳)에 내리면 그만큼 살짝 밀려남
    - 공중 동안 에이전트 내부 자리는 뛴 자리에 남는다 (몬스터는 플레이어 transform을 쫓으므로 상관없음)
  - **공중에선 마찰이 없다**: 키를 떼도 뛴 순간 속도가 그대로 이어지고(달리다 뛰면 5.4m/s로 약 3.7m), 반대 키로도 바로 서지 못한다 (카운터 스트레이핑은 땅에서만). 입력 방향 성분만 `PlayerStats.airAcceleration`(5m/s², 발로란트 수치 미공개라 근사)로 올린다 → 제자리 점프 + W면 착지 때 3.3m/s, 달리다 공중에서 D면 약 33° 꺾임. 속력은 '뛸 때 속력'과 '지금 최고 속도' 중 큰 값을 넘지 않아 공중 좌우 흔들기로 빨라지지 않음 (`PlayerMover.StepAirVelocity`)
  - 착지하면 다시 땅 마찰(감속 42)이 걸린다. 착지 속도 감소 같은 벌칙은 없음
  - 공중에서 죽으면 가장 가까운 NavMesh 자리로 내려놓는다
  - 몬스터 추적은 점프 중에도 끊기지 않음 (공중 플레이어로 SetDestination해도 길이 잡힘, Play 확인). `EdgeSpawnPicker`는 플레이어 위치에서 NavMesh를 3m 안에서 찾는다 (점프 중에도 등장 자리 검사가 실패하지 않게)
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

## 숲 맵 (`Forest` 씬, 2026-12-09)
- 100×100m (x·z -50~50), 흐린 안개 낀 숲. 웨이브 생존을 염두에 둔 배치: **가운데 빈터**(반지름 13m 흙바닥, 가운데에 지킬 집 8×8m, 플레이어 시작점은 집 안 (0, 0, 1) 문(남쪽) 보기) + 빈터 엄폐물(키 큰 바위 2, 낮은 바위 2, 통나무 2) / **사방 오솔길 4개**(폭 3m 흙길, 양옆 3.5m는 나무 없음 — 나중에 적이 몰려올 길) / **안쪽 숲**(빈터~30m, 나무 간격 5.5m) / **바깥 숲**(30~50m, 간격 3.6m)
- 배치는 시드 20261209로 무작위 생성 (나무 391: 침엽수 246·활엽수 145, 바위 26, 통나무 5, 덤불 90). 생성 코드는 남기지 않았고 씬에 결과만 저장
- 계층: `Level`(NavMeshSurface, 자식 콜라이더로 굽기) > Ground(Plane ×10, M_Grass) · Paths(빈터·오솔길, 콜라이더 없음) · ClearingCover · Trees · Rocks · Logs · Bushes / `Backdrop`(Level 밖 → NavMesh에 안 들어감) > BackdropGround(Plane ×26, y -0.05) · Trees(맵 밖 50~63m 배경 나무 445그루, 그림자 끔)
- 맵 끝(50m)은 NavMesh가 끝나는 곳이라 걸어 나갈 수 없다. 바깥도 빽빽한 숲 + 안개라 벽이 보이지 않음
- 숲 프리팹 (모두 Batching Static, Default 레이어):
  - Tree_Pine: 줄기 원기둥(지름 0.35 · 높이 5m, 충돌 있음) + 원뿔 잎 3단(맨 아래 2.6m부터, 충돌 없음 — 0.8배로 작아도 2.08m라 눈높이 1.75m 위). 높이 약 8m
  - Tree_Broadleaf: 줄기(지름 0.45 · 3.6m, 충돌) + 구 잎 3개(바닥 약 2.9m, 충돌 없음)
  - 나무는 0.8~1.25배, 배경 나무는 0.9~1.35배로 무작위 크기·회전. **잎엔 충돌이 없어 탄이 통과**하고 줄기만 막는다
  - Bush: 납작한 구 3개, 충돌·그림자 없음 → 지나갈 수 있고 탄도 통과, 몸만 가려 줌
  - Rock_Low(높이 약 1.4m, 몸통을 가림) / Rock_Tall(약 2.5m, 몸 전체) / Log(길이 5.6m · 지름 0.7m): 상자·원기둥 조합, 충돌 있음, 루트에 `NavMeshModifier`(Not Walkable) — 없으면 바위 꼭대기에 걸을 수 있는 NavMesh 섬이 생김
- 분위기: 안개 Exponential Squared 밀도 0.03, 색 (0.52, 0.57, 0.55) → 20m에 약 30%, 40m에 약 76%, 55m면 거의 안 보임. 하늘 상자 없음(`RenderSettings.skybox = null`), 주변광 Trilight(하늘 (0.48,0.53,0.54) / 수평 (0.36,0.41,0.38) / 땅 (0.17,0.19,0.15)). 해 (0.86,0.89,0.92) 세기 0.75, 그림자 세기 0.55, 회전 (52, 30, 0)
  - MainCamera 프리팹: 배경 Solid Color = 안개색, 먼 평면 90m (안개에 다 묻히는 거리. 예전 1000m)
- 성능 (에디터 Play, 빈터 가운데): 58.8fps(60 상한), 가장 느린 프레임 24ms, 드로우콜 약 1640 · SetPass 36 · 그림자 캐스터 349
- 다시 굽기: MCP로 `surface.BuildNavMesh()` → 기존 `Assets/Scenes/Forest/NavMesh-Level.asset` 삭제 → 같은 경로에 `AssetDatabase.CreateAsset` → `surface.navMeshData`에 다시 넣고 씬 저장

## 지킬 집 (커밋 38, 2026-12-12 사용자 결정: 들어갈 수 있는 집, 무너지거나 내가 죽으면 패배, 회복 없음)
- `House` 프리팹(숲 씬 `Level/House`, 가운데 (0, 0, 0)). 바깥 8×8m · 벽 두께 0.25 · 높이 2.7m. 벽은 상자 조각(BoxCollider, Default 레이어 → 탄·근접·NavMesh를 막음) 33개
  - 남쪽 벽: 가운데 **문**(폭 1.6 · 높이 2.2) + 양옆 창문. 북쪽 창문 3개, 동·서 창문 2개씩. 창문은 폭 1.4 · 창턱 0.85m ~ 위 1.95m (눈높이 1.75에서 밖을 쏠 수 있고, 좀비 몸 중심(1.0m) 높이의 시선·할퀴기도 통과)
  - 지붕 `Roof`(Mesh_GableRoof, 8.8×1.8×8.8, 충돌 없음 → 지붕 위 NavMesh 없음), 마루 `Floor`(보여주기만, 충돌·그림자 없음)
  - 천장 `Ceiling`(커밋 38.5): 렌더러 없는 BoxCollider 8×0.1×8, 높이 2.7~2.8m, `NavMeshModifier` Not Walkable (없으면 천장 위에 걸을 곳이 구워짐). 집 안에서 뛰면 머리가 여기 막혀 최고 0.74m까지만 뜸 (눈 2.44m < 천장 2.7m) → 카메라가 지붕을 뚫고 나가지 않음
- HP는 콜라이더 없는 자식 `HouseCore`의 `Health`. **벽 콜라이더의 부모 줄에 두면 안 된다** — 플레이어 탄·근접이 벽에 맞을 때 `GetComponentInParent`로 집 Health를 찾아 집이 깎임
- 루트 `DefenseBase`: `Health`·`AttackSpots` 참조. `AttackSpots` 자식 17개 = 좀비가 서서 두드리는 자리 (벽 바깥 0.75m, 1.6m 간격, 남쪽 문 앞 |x| < 1.8은 비움). `PickAttackPoint(나온 자리)` = 가까운 4개 중 무작위 → 같은 쪽에서 온 좀비가 벽을 따라 퍼짐
- 최대 HP는 `WaveSettings.houseMaxHealth`(1500)를 `WaveDirector.Awake`가 넣는다. 회복 없음. 0이 되면 `OnHouseDestroyed(잃은 동전)` → 동전 버리고 3초 뒤 타이틀 (플레이어 사망과 같은 처리 `TryEnterDefeat`, 같은 프레임에 겹쳐도 한 번만)
- HUD: 위쪽 가운데 `HOUSE 1500 / 1500` + 막대 (UI 프리팹 `HousePanel`, `HealthHud`의 `source = House`, `labelPrefix = HOUSE`. 플레이어 HP와 같은 스크립트). 집이 없는 씬이면 스스로 숨음. 무너지면 중앙 알림 `HOUSE DESTROYED` + `WAVE n - N COINS LOST`(빨강)
- Play 확인 (1웨이브, 플레이어는 집 가운데에 가만히): 좀비 4마리 중 3마리가 벽을 두드려 27초에 집 1500 → 1140, 1마리는 문으로 본 플레이어를 쫓아 들어와 할큄. 할퀴기가 막힌 벽 너머 0 / 창문 너머 1 / 빈 땅 1번 맞음. 밖으로 나가 두드리던 좀비 뒤 3.5m에 서니 플레이어로 돌아섬
- NavMesh는 집을 놓고 다시 구웠다 (벽 위·지붕 위 걸을 곳 없음, 북쪽 (0, 20)에서 집 안까지 문으로 돌아 33.8m 길)

## 웨이브 진행 (커밋 37)
- 숲 씬의 `WaveDirector`(공용 프리팹, 씬을 넘어 살아남는 싱글톤 아님)가 한 판을 맡는다. 규칙 숫자는 `WaveSettings`(`Data/Stage/WaveSettings.asset`)
  - 단계(`Phase`): Starting(숲에 들어와 3초) → Fighting → Break(8초) → Fighting … → Victory / Defeated
  - Fighting: 웨이브 n의 적 수 = 4 + 2×(n-1) (1웨이브 4, 10웨이브 22). 1.5초마다 한 마리씩, 숲에 동시에 최대 8마리. 자리를 못 찾으면 쿨다운을 쓰지 않고 다음 프레임에 다시. 남은 적(`RemainingEnemies`) = 아직 안 나온 적 + 살아 있는 적
  - 웨이브 클리어: 바닥 동전 끌어오기 → 마지막 웨이브면 승리, 아니면 `PlayerGunner.RefillAllAmmo()`(두 칸 모두 처음처럼 가득, 재장전 취소) 후 Break
  - 승리: `Wallet.ConfirmPending()`으로 확정·저장 → 4초 뒤 타이틀. 사망·집 붕괴: `Wallet.DiscardPending()` → 3초 뒤 타이틀 (씬 재시작 아님)
  - 적은 `Enemies`(실행 중에 만드는 빈 오브젝트) 아래 `Enemy_Grunt_W{웨이브}_{번호}` 이름으로 생긴다
- **나올 자리** (`EdgeSpawnPicker`): 정사각형 맵(반폭 50m)의 네 변 중 하나에서 안쪽 1.5~6m 띠의 무작위 점 → NavMesh 위로 (반경 2m) → 플레이어에게서 30m 이상 → 플레이어가 보는 방향 ±50°는 25번째 시도까지 피함 → **플레이어까지 NavMesh 길이 이어져야**(PathComplete) 통과. 40번 시도. 길이 끊긴 나무 틈에서 나오면 갇혀서 웨이브가 영영 안 끝나기 때문
- 이벤트: `OnWaveStarted(n)`, `OnRemainingEnemiesChanged(n)`, `OnCountdownChanged(초)`(1초 단위, 0 = 끝), `OnWaveCleared(n)`, `OnVictory(확정 동전)`, `OnPlayerDied(잃은 동전)`, `OnHouseDestroyed(잃은 동전)`
- HUD (`WaveHud`, UI 프리팹 루트 — StageHud에서 이름만 바꿔 GUID 같음, 텍스트 오브젝트 이름은 아직 `StageStatusLabel`·`StageBannerLabel`):
  - 좌상단: 싸울 땐 `WAVE 3 / 10` + `ENEMIES 7`, 쉬는 동안엔 다음 웨이브 번호 + `STARTS IN 5`
  - 중앙 알림: `WAVE 3`(흰색 1.5초) / `WAVE 3 CLEAR` + 작게 `AMMO REFILLED`(초록 2.5초) / `VICTORY` + `+N COINS SAVED`(노랑, 계속) / `YOU DIED` 또는 `HOUSE DESTROYED` + `WAVE 3 - N COINS LOST`(빨강, 계속)
- `StageOrder`: `TitleBuildIndex` 0, `GameBuildIndex` 1(숲). START와 끝난 뒤 돌아가기가 이 값을 쓴다
- 시험할 때: 승리는 `CurrentWave`(private set)를 리플렉션으로 9로 바꾸면 다음이 마지막 웨이브. 승리하면 저장 파일 동전이 바뀌므로 시험 전에 save.json을 백업했다가 되돌린다
- **타이틀 화면**(`Title` 씬, 빌드 0번): `TitleMenu`가 START(→ 숲)·SHOP(→ 상점 화면)·QUIT 버튼을 코드에서 연결. 시작 시 START를 선택해 두어 Enter·패드로도 시작. 하단에 조작 안내. 씬 전용 UI라 프리팹화하지 않음
  - 구조: `TitleUI`(Canvas, TitleMenu) > `MainMenu`(제목·버튼 3개·조작 안내) / `ShopPanel`(ShopMenu, 꺼진 채 저장, `RowList` > `RowTemplate`(꺼짐) + `BackButton`) / `CoinLabel`
  - UI 버튼을 쓰는 씬엔 EventSystem + `InputSystemUIInputModule`(패키지의 DefaultInputActions 참조)이 필요하다. 숲 씬에도 같은 구성의 EventSystem이 있다
- HUD 배치 (UI 프리팹, 1920×1080 기준): 좌상단 웨이브·남은 적 / 위쪽 가운데 집 HP 숫자 + 막대(`HousePanel`) / 우상단 HP 숫자 + 막대 (50% 이하 노랑, 25% 이하 빨강) / 우하단 탄약 / 중앙 조준점·웨이브 알림 배너. HP 막대는 스프라이트 없이 채움 RectTransform의 `anchorMax.x`를 HP 비율로 줄임. 우상단 HP 막대 아래 `COINS n`(노랑, `CoinLabel` + `CoinHud`, 늘 때 0.15초 동안 1.25배로 커졌다 돌아옴)
- 카메라·UI·WaveDirector는 공용 프리팹. 씬 오브젝트를 가리키는 참조(카메라→플레이어, HUD→플레이어/WaveDirector)는 프리팹에 저장할 수 없어 비워두고, 각 스크립트가 Awake에서 태그·타입으로 찾는다
- 맵 씬을 새로 만들 땐: 기존 씬 복사 → **NavMeshSurface의 navMeshData를 먼저 null로 끊고** 굽기 (끊지 않으면 Bake가 원본 씬의 NavMesh 에셋을 지울 수 있음) → 빌드 설정에 추가
  - 굽기 설정(에이전트 반지름 등)을 바꿔 기존 맵을 다시 구울 땐 MCP로 `surface.BuildNavMesh()` 후 같은 경로에 `AssetDatabase.CreateAsset` (기존 에셋 삭제 후). 같은 경로라 GUID가 유지돼 씬 참조가 안 바뀐다

# 현재 튜닝값
| 대상 | 값 |
|---|---|
| PlayerStats | HP 100, 달리기 6.75 · 걷기 4.1 (빈손 기준, 들고 있는 총의 이동 배율을 곱함), 가속 67.5 · 감속 42, 점프 높이 1.15m · 체공 0.672초 (중력 20.4 · 뛰는 속도 6.85) · 공중 가속 5m/s², 눈높이 +0.7m, 마우스 감도 0.12°/px. 출발 0.1초, 정지 0.167초, 좌↔우 전환 0.27초 (회전 속도 1080°/s는 NavMeshAgent에만 넣고 실제 몸 회전엔 안 씀. StoppingDistance는 미사용) |
| EnemyStats_Grunt | HP 150 (소총 몸통 4발, 근접 10번), 추적 속도 4.3, 순찰 1.6m/s · 2초마다 무작위 방향 · 배회 반경 6m, 시야 20m · 135° / 포기 25m / 사격 정지 10m / 사격 시작 12m(`fireRange`) / 근접 정지 2m, 집 대신 플레이어를 쫓는 거리 6m(보일 때, 놓는 건 8m), 경로갱신 0.2초, 소멸 0.4초 |
| WaveSettings | 집 HP 1500 (회복 없음, 좀비 할퀴기 8 → 188번), 10웨이브, 적 수 4 + 2×(n-1) (총 130), 동시에 최대 8, 1.5초마다 1마리, 첫 웨이브까지 3초, 쉬는 시간 8초, 승리 후 4초·사망 후 3초 뒤 타이틀, 맵 반폭 50m, 가장자리 안쪽 1.5~6m에서 등장, 플레이어에게서 30m 이상, 시야 ±50° 피함 |
| CoinSettings | 머리 처치 2개 / 그 외·근접 1개, 동전 1개 = 1, 흩어짐 0.7m, 끌림 3m, 줍기 0.35m, 클리어 때 날아오는 가속 80m/s² |
| Skill_Swing (플레이어 근접, V) | 데미지 15, 반경 3m, 쿨다운 0.6초 |
| Skill_EnemyClaw (몬스터) | 데미지 8, 반경 2.2m, 쿨다운 1.2초, 벽 너머 안 맞음 (obstacleMask Default). 집도 같은 데미지·쿨다운으로 깎음 |
| Gun_Rifle (1번 칸, 상점에서 삼) | 발로란트 밴달 근사(이름은 Rifle). 가격 80. 이동 속도 80% (달리기 5.4 · 걷기 3.28), 꺼내기 1.0초. 데미지 머리 160 / 몸통 40 / 다리 34 (머리 1발, 몸통 4발, 다리 5발), 사거리 제한 없음, 자동 9.75발/초(간격 0.1026초), 탄창 25발, 총 75발, 재장전 2.5초, 퍼짐 정지 0.25° / 걷기 ±3° / 달리기 ±15° (구간 27.5% / 65%), 반동 패턴 24발분 · 부드러움 0.05초 · 회복 20°/초, 연사 퍼짐 +0.4°/발 최대 +2.5° · 회복 0.4초, 공중 퍼짐 15° · 착지 퍼짐 7°(0.225초). 데미지·연사·탄창·재장전·착지 퍼짐은 출처 확인, 나머지 퍼짐 수치는 근사 |
| Gun_Pistol (2번 칸 시작 권총) | 발로란트 클래식 근사(2026-12-08, 수치는 공개 자료 기억값 + 근사). 반자동(누를 때마다 1발), 6.75발/초. 데미지 머리 78 / 몸통 26 / 다리 22 (머리 2발, 몸통 6발, 다리 7발), 사거리 제한 없음(거리 감쇠도 없음), 탄창 12발, **총 48발**(12 + 예비 36, 원작과 같음. 2026-12-08 사용자 "권총 한 바퀴 쉬웠다"로 120에서 줄임. Stage3 15마리를 권총만으로 깨려면 적당 평균 3.2발 → 머리 2발 위주 + 근접으로 메워야 함), 재장전 1.75초, 꺼내기 0.75초, 이동 85% (달리기 5.74 · 걷기 3.49, 2026-12-08 사용자 요청). 퍼짐 정지 0.4° / 걷기 1.5° / 달리기 3° (권총이라 이동 중에도 관대), 연사 퍼짐 첫 발 뒤부터 +0.5°/발 최대 +2.5° · 회복 0.3초, 반동 매 발 (오른쪽 0.15°, 위 0.9°) · 부드러움 0.05초 · 회복 25°/초, 공중 퍼짐 5° · 착지 퍼짐 3°(0.225초, 근사) |
| Gun_EnemyPistol (몬스터, 지금 안 씀) | 데미지 10 (부위 무관), 사거리 제한 없음 (쏘기 시작하는 거리는 EnemyStats 12m), 쿨다운 2초, 탄 5발(재장전 없음), 퍼짐 정지 ±4° / 걷기 ±12° / 달리기 ±25° (구간 27.5% / 65%), hitMask Default+Player |
| Forest | 100×100m 안개 숲, 몬스터 없음. 자세한 건 위 '숲 맵' |
| (삭제) Stage1 | 허브형. 60×60m, 방 5개(시작·허브·서·동·북) + 4m 복도 4개. 몬스터 7마리 (서 2 / 동 2 / 북 3). 각 지키기 4: C 서쪽 방 문 북쪽 코너, F 동쪽 방 가림벽 북쪽 끝 뒤, A 북쪽 방 문 서쪽 코너, E 북쪽 방 남동 구석(입구에서 11m 옆) |
| (삭제) Stage2 | 일직선형. 시작(남서) → 서쪽 방 → 기둥 4개 아레나 → 마지막 방(북동). 몬스터 10마리 (서 2 / 아레나 4 / 마지막 4). 각 지키기 5: C 서쪽 방 문 동쪽 코너, F 아레나 입구 남쪽 코너, D 아레나 북서 기둥 뒤, G 마지막 방 문 서쪽 코너, H 마지막 방 남쪽 벽(입구에서 11m 옆) |
| (삭제) Stage3 | 순환 회랑형. 시작(남) → 남쪽 회랑 → 서·동 회랑 중 선택 → 북쪽 회랑 → 가운데 핵심 방(북쪽 입구 하나, 기둥 4개). 몬스터 15마리 (남 2 / 서 3 / 동 3 / 북 2 / 핵심 5). 소총으로 몸통만 쏘면 60발 필요 / 75발. 각 지키기 7: B 남쪽 회랑 입구 동쪽 코너, D 서 회랑 입구 서쪽 코너, G 동 회랑 동쪽 벽(복도에서 비스듬히 보임), I 북쪽 회랑 엄폐물 서쪽 끝(서쪽에서 올 때만 보임), L 핵심 방 입구 서쪽 코너, M 핵심 방 북동 기둥 뒤, O 핵심 방 남동 구석 |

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
| 34.5 | feat: 총 사거리 제한 없앰 (벽에 막힐 때까지 날아감). 몬스터가 쏘기 시작하는 거리 12m는 EnemyStats로 옮겨 유지 | [x] 👌 |
| 35 | feat: 상점 총 추가 (주무기·보조무기 종류) + 가격 다시 맞추기 | [ ] 보류 (방향 전환) |
| 27 | feat: 몬스터 조준 규칙 (머리/몸통 중 어디를 노릴지) 및 난이도 재조정 | [ ] 보류 (방향 전환) |

## 지금: 숲 + 웨이브 생존으로 전환 (2026-12-09 사용자 결정)
| # | 커밋 | 상태 |
|---|---|---|
| 36 | feat: 숲 맵 하나로 (Stage1 → Forest 100×100 안개 숲, Stage2·3 삭제, 몬스터 제거, 몬스터 0마리면 클리어 안 함) | [x] 👌 |
| 37 | feat: 10웨이브 생존 (가장자리에서 적 등장, 웨이브 사이 탄약만 보충, 승리해야 동전 확정, WAVE HUD) | [x] 커밋됨 |
| 37.5 | feat: 스페이스 = 점프 (발로란트 근사: 1.15m · 0.672초, 공중 관성·공중/착지 퍼짐), 근접은 V로, 몬스터는 근접만 (총 꺼 둠) | [x] 커밋됨 |
| 38 | feat: 지킬 집 (숲 가운데 들어갈 수 있는 집, 문·창문, HP 1500 회복 없음, 좀비는 집을 두드리다 보이는 플레이어를 쫓음, 집 무너지면 패배, 근접은 벽 너머 안 맞음) | [x] 👌 |
| 38.5 | feat: 점프로 통나무 넘기 (공중에선 NavMesh 대신 물리 충돌, 착지 때 NavMesh로), 집 천장 콜라이더 | [x] 👌 |
| 39 | feat: 좀비 공격 모션 (휘두를 때 허리 축으로 윗몸을 확 숙였다 세움, 코드로) | [ ] 작업 완료, Play 확인 대기 |
| 40 | 웨이브 밸런스 (적 수·HP·탄·상점 가격·집 HP) | [ ] 체감 피드백 뒤 |

## 열린 항목
- **상점에서 팔 총 목록과 가격** (커밋 35): 지금 있는 총은 소총·권총뿐이라 소총을 사면 동전 쓸 곳이 없다. 저격총·더 센 권총·기관단총 등 몇 개를 더 만들지 정하고, 가격은 한 바퀴 32~64개 기준으로 다시 맞춘다
- **권총 첫 바퀴 난이도**: 2026-12-08 사용자 "쉬웠다" (탄 120발 시절) → 커밋 34에서 탄 48발로 줄임. Stage3을 권총만으로 해 본 체감 대기. 너무 빡빡하면 탄을 60~72발로 되돌리거나 Stage3 적 수를 줄인다
- 피격 방향 표시, 근접을 원형 → 부채꼴로 (1인칭에서 뒤까지 맞는 게 어색함)
- 각 지키는 적의 반응속도: 아직 첫 발 지연(쿨다운 2초의 50~100% = 1~2초)을 그대로 씀 — 너무 느리면 홀더 전용 반응시간을 `EnemyStats`에 두는 것을 검토
- 난이도: 몬스터가 근접만 하게 되면서(커밋 37.5) 위협은 '붙어서 할퀴기'뿐이다. 추적 4.3m/s < 소총 달리기 5.4m/s라 계속 뛰어 도망치며 쏘면 안전할 수 있음. 조절 손잡이: `EnemyStats_Grunt`(추적 속도·HP·근접 거리), `Skill_EnemyClaw`(데미지·반경·쿨다운), 웨이브 수·동시 마릿수, 플레이어 HP — 커밋 40에서 함께 본다
- 점프 체감: 공중 가속 5m/s²·공중 퍼짐(소총 15°·권총 5°)은 발로란트 수치가 공개되지 않아 근사. 너무 잘 꺾이거나 안 꺾이면 `PlayerStats.airAcceleration`을 조정
- 좀비는 통나무를 못 넘고 돌아간다 (NavMesh). 플레이어만 넘을 수 있어 통나무를 끼고 도망치기 쉬움 — 체감 대기
- 체감 피드백 대기 중: 몬스터 이동속도 4.3
- **웨이브 밸런스** (커밋 40): 한 판 130마리 · 동전 130~260개인데 소총 가격 80은 스테이지 시절 기준. 탄은 웨이브마다 소총 75 + 권총 48 = 123발이라 10웨이브(22마리, 소총 몸통 88발)는 머리를 섞어야 빠듯. 권총만이면 48발로 5웨이브(12마리)부터 몸통만으론 부족. 적 HP 150, 동시 8마리, HP 회복 없음 — 체감 피드백 대기
- 웨이브 적이 길이 있는데도 어딘가에 끼어 안 오면 웨이브가 안 끝남 (등장 때 길 검사는 함). 생기면 오래 안 죽은 적을 다시 옮기는 안전장치 검토
- **집 밸런스** (커밋 40에서 같이): 집 HP 1500 · 좀비 8데미지/1.2초. 1웨이브에서 3마리가 27초에 360 깎음. 10웨이브까지 회복 없이 버틸 수 있는지, 집 안에서 창문으로만 쏴도 되는지 체감 대기. 집이 맞고 있다는 알림(화면 깜빡임·방향 표시)은 아직 없음
- 적 겉모습은 아직 Enemy_Grunt(몸·노란 눈, 팔 없음) 그대로. 사용자는 '좀비'라 부름 — 좀비처럼 보이게(초록 피부·팔 앞으로) 바꿀지 미정. 팔을 달면 공격 모션에 팔 휘두르기를 더할 수 있음
- 최고 기록(몇 웨이브까지 갔나) 저장·표시는 아직 없음
- 숲 드로우콜 약 1640: 지금은 60fps지만 맥북 에어 발열이 쌓이면 떨어질 수 있음. 무거우면 배경 나무를 줄이거나 잎 그림자를 끄기

# 기타 참고사항
- 기능 하나씩 작게 요청하고 리뷰하는 방식 선호
- MCP 플러그인 토큰이 만료된 적 있음. 명령이 안 먹으면 AI Game Developer 창에서 재로그인
- Play 모드에서 에디터가 포커스를 잃으면 Input System이 마우스를 리셋해 입력 시뮬레이션이 씹힌다. 실제 키·마우스 입력 검증은 사용자가 직접 해야 함
- 물리 충돌체 위치는 다음 물리 스텝에 반영된다 (`autoSyncTransforms=false`). 테스트에서 `Warp`한 직후 같은 프레임에 레이/구체 검사를 하려면 `Physics.SyncTransforms()`를 먼저 불러야 함
- `NavMeshAgent.Warp` 직후엔 transform 높이가 NavMesh 높이(y≈0)라 몸 중심(y≈1)보다 1m 낮다 (baseOffset은 다음 프레임에 반영). 같은 프레임에 수평 레이(시야·사선) 판정을 테스트하면 빗나간다 → 눈높이에 임시 캡슐(Player 레이어)을 두고 판정한 뒤 지운다
- 검증 방법: `csharp-exec`에서 `await Task.Delay(ms)`를 쓰면 그동안 Play 모드 프레임이 돈다. 몬스터 상태·HP·탄을 시간별로 샘플링해 동작을 확인할 수 있음. 피격 테스트 때는 플레이어 `Health.Initialize(1000)`으로 죽지 않게 함. 사격은 `PlayerGunner`의 private `HandleTrigger(true)`를 리플렉션으로 부르거나, `HitscanShooter.Fire`에 적 `Head`·`Body` 위치를 직접 겨눠 확인할 수 있음
- 이 에디터는 Play를 누르면 타이틀 씬에서 시작할 때가 있다. 숲 시험은 Play 후 `SceneManager.LoadScene(1)`로 불러온다
- `.cs`를 Edit/Write로 고친 뒤엔 `editor | call RefreshAssets()`로 컴파일을 시켜야 한다. 안 하면 Play에서 옛 코드가 돈다 (2026-12-09 StageDirector 수정이 안 먹었던 전례)
- 화면 확인: MCP `screenshot-game-view`(Game 창 그대로, HUD 포함)와 `screenshot-scene-view`를 켜 둠. UI·연출 변경은 Play 모드에서 캡처해 눈으로 확인한다. 편집 모드 Game 뷰의 HUD는 프리팹의 자리표시 문구(STAGE 1 / 1 등)라 실제 값은 Play에서 봐야 함. `screenshot-camera`는 꺼져 있고, 켜도 Screen Space Overlay UI는 안 찍힘. 도구가 안 보이면 Window → AI Game Dev → Tools에서 켜져 있는지 확인
- Inspector에서 사용자가 바꾼 에셋 값은 저장(⌘S) 전까지 디스크에 안 써진다. 커밋 명령어 주기 전에 `EditorUtility.IsDirty` 확인, 필요하면 `AssetDatabase.SaveAssetIfDirty`
- SO에 새 필드를 추가하면 기존 .asset은 C# 초기값을 쓰지만, 의도한 값은 SerializedObject로 명시적으로 넣고 저장한다 (지운 필드는 저장할 때 YAML에서 정리됨)
- 스크립트 클래스 이름을 바꿀 땐 .cs와 .meta를 같이 `git mv`하면 GUID가 유지돼 프리팹 연결이 안 끊긴다 (`PlayerViewMode` → `PlayerFirstPersonView`에서 쓴 방법)
- `csharp-exec` 스니펫엔 UnityEditor가 using돼 있어 `BodyPart`가 `UnityEditor.BodyPart`와 겹친다 → `Allike.Core.BodyPart`로 쓴다
- `csharp-exec`에서 컴포넌트에 `??`를 쓰면 Unity의 가짜 null 때문에 오동작한다. `GetComponent<T>() != null`로 명시 비교
- URP 카메라의 `cullingMask`를 0(Nothing)으로 두면 Solid Color로도 화면이 지워지지 않아 이전 프레임 찌꺼기가 보인다. UI만 있는 씬이라도 Everything으로 둔다
- `InputSystemUIInputModule.actionsAsset`을 코드로 넣으면 InputActionReference 10개가 씬에 복사돼 박힌다. 대신 SerializedObject로 `m_PointAction` 등에 DefaultInputActions 에셋의 하위 참조를 직접 넣는다
- MCP 플러그인이 `ProjectSettings.asset`의 define 심볼(`UNITY_MCP_DEPS_xx`)을 스스로 바꾼다. 기능 커밋에 섞지 말고 별도 chore 커밋으로
