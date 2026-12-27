# 프로젝트 개요
- 프로젝트명: allike — **1인칭 밤 산속 탈출 게임**
- 한 줄: 밤에 산에서 길을 잃었다. 손전등 하나로 좀비를 피하거나 잡으며 등산로를 찾아 내려가 출구 문에 닿으면 탈출. 어둠과 몇 미터밖에 안 보이는 시야로 긴장감을 준다
- 혼자 하는 버전을 완성한다. 1~3명 협동은 그다음 목표 (접속 중계에 계정 연결이 필요해 보류)
- 나중에 **맥·윈도우 앱**으로 낸다. 지금은 게임을 완성하는 데 집중하고 배포는 그 뒤에 생각한다. 조작은 키보드·마우스 기준
- Unity 6000.6.1f1 / URP 17.6, MacBook Air (Apple Silicon, 팬 없음) 개발 → 그래픽은 가볍게 유지
- 1인 개발, 바이브코딩. 사용자에게 하는 말은 항상 한국어
- 이 문서엔 코드·에셋만 봐서는 모르는 것만 적는다. 수치의 정답은 `Assets/Data`의 에셋, 동작의 정답은 코드 주석. 옛 상세 기록은 `git show a74f348:CLAUDE.md`

# 일하는 방식: 끝까지 만든다
사용자가 시작하라고 하면 아래 '완성까지 할 일'을 위에서부터 끝까지 이어서 만든다. 단계마다 멈춰서 확인받지 않는다.

- **스스로 정한다**: 수치·배치·모양·문구·구현 방법·단계 순서. 고민되면 게임이 더 긴장되고 재미있는 쪽, 비슷하면 단순한 쪽. 해 보고 별로면 바꾼다
- **멈추고 묻는다**: 아래 '사용자가 정한 것'을 바꿔야 할 때 / 계정·결제·인터넷에 올리기 / 파일·에셋을 새로 내려받을 때 / 원래 있던 에셋을 지울 때. 물을 것은 모아서 한 번에 묻고, 기다리는 동안 상관없는 일을 계속한다
- **단계마다 스스로 확인하고 넘어간다**: 컴파일 오류 0 → Play에서 실제로 동작 → 바뀐 화면은 캡처해 눈으로 → 전에 되던 것(출발 → 탈출, 출발 → 사망)이 그대로인지. 안 되면 고치고 나서 다음으로 간다
- 단계를 끝낼 때마다 이 문서를 고친다: 할 일 표에 표시, 새로 정한 중요한 것, 새로 알게 된 함정. 대화가 길어져 요약돼도 이 문서만 보고 이어 갈 수 있게
- 못 했거나 확인 못 한 것은 숨기지 않고 '남은 문제'에 적는다

## 커밋
- 커밋은 사용자가 직접 한다. 단계가 끝날 때마다 커밋 하나로 나누어, **추가된 파일 / 바뀐 파일** 목록(파일마다 한 줄 설명, `.meta`는 생략)과 명령어(`git add` 대상 명시 + `git commit -m "feat: …"`)를 준다
- 기능과 무관한 변경은 섞지 않는다: MCP 플러그인이 스스로 바꾸는 `ProjectSettings.asset`의 define 심볼, `Packages/`, `Assets/Plugins/NuGet/`, `.claude/skills/` → 따로 chore 커밋
- 저장 안 된 에셋이 없는지 먼저 확인한다 (`EditorUtility.IsDirty` → `AssetDatabase.SaveAssetIfDirty`)

# 사용자가 정한 것 (바꾸려면 먼저 묻는다)
- **탈출 게임**이다. 집 지키기·웨이브·동전·상점·레벨·경험치·스킬 트리는 넣지 않는다. 매 판 처음부터 시작
- 길 찾기 = **등산로 표지판 + 시작할 때 주는 나침반**. 장비(탄약·구급상자·총)는 **길에서 줍는다**. 탄약·HP는 저절로 차지 않는다
- 시작은 권총 하나. 2칸(1번 주무기, 2번 권총). 주무기를 얻으면 들고 있던 주무기는 버리고 새 총을 바로 든다
- 산의 느낌: 이끼 낀 굵고 휜 나무, 고사리, 보라색 꽃, 뿌리 낀 좁은 흙길, 나무 사이 달빛 줄기. 보이는 거리는 약 17m
- 총·이동·점프·반동은 **발로란트 근사**. 사거리 제한 없음, 부위별 데미지, 총에 맞은 좀비는 잠깐 느려짐
  - 권총 이동 속도 85% / 저격총은 우클릭 한 번에 조준 켜고 끄기 / 산탄총·저격총 반동은 튀었다가 바로 천천히 내려옴 / 반동은 순간이동하듯 튀지 않고 부드럽게
  - Shift 걷기는 발소리 없음. 바닥의 통나무는 점프로 넘는다
- 좀비는 **근접 공격만** 한다. 추적 속도는 "조금만 느리게" 해서 지금 값
- 히트마커: 몸통 흰색, 머리·처치 빨강. 데미지 숫자는 띄우지 않는다
- 총소리는 실제 녹음 소리 (합성음으로 만들었다가 바꿔 달라고 함)
- **1인칭 팔·손은 넣지 않는다** (만들어 봤다가 "너무 이상하다"고 지움). 총만 떠 있는 모습 그대로
- `Assets/Data` 값이 문서나 기억과 다르면 사용자가 Inspector에서 맞춘 것일 수 있다 → 에셋 값이 정답이고, 바꿀 이유가 있을 때만 바꾼다

# 완성까지 할 일
**완성의 뜻**: 에디터에서 타이틀 → 한 판 → 탈출 또는 사망 → 다시 하기가 오류·막힘 없이 돌고, 처음 하는 사람이 설명 없이 끝까지 할 수 있다. 길이 목표: 처음이면 5~10분, 길을 알면 2~3분

| # | 할 일 | 상태 |
|---|---|---|
| 1 | 밤·손전등, 산 맵, 탈출 한 판 | [x] |
| 2 | 등산로 표지판(기둥 9개) + 나침반 HUD + 지도판 | [x] |
| 3 | 길에서 줍기(E): 탄약·구급상자·지뢰·주무기 4종. 포탑은 뺐다 | [x] |
| 4 | 좀비가 총소리·발소리·손전등 불빛에 모여듦 + 손전등 끄고 켜기(F) | [x] |
| 5 | 긴장감: 밤 배경음, 좀비 목소리, 피격 화면·방향 표시, 총구 불빛, 좀비 겉모습·쓰러짐 | [x] |
| 6 | 총 마무리: 재장전 모션 5종, 조준경, 근접(V) 부채꼴 | [x] |
| 7 | 화면: 일시정지(Esc), 감도·소리 크기, 결과 화면, 가장 빠른 탈출 기록 | [x] |
| 8 | 맵·난이도: 길이·좀비 수·줍는 양, 갇히는 곳 확인 | [x] |
| 9 | 정리: 안 쓰는 코드·에셋 지우기 | [x] |
| 10 | **배포 (게임이 다 된 뒤, 사용자가 말하면)**: 앱 이름·아이콘·회사 이름·식별자, 맥·윈도우 빌드와 확인 | [ ] |

- **지운 것**(9): 옛 숲 맵, 포탑, 총 쏘는 적(`EnemyGunner`·`holdsAngle`), 나무 바닥 발소리, 총 가격, 웹 빌드 도구. 다시 필요하면 `git show a74f348:<경로>`로 꺼낸다
- `TL_ForestFloor`·`TL_Rock`·`T_ForestFloor`는 이름만 비슷하고 **산 지형이 쓴다**. 지형 파일은 이진이라 글자로 검색하면 안 쓰는 것처럼 보인다 → 지우지 않는다
- **하지 않는 것**: 멀티플레이, 앉기, 스토어 등에 올리기·서명(사용자가 한다), 애니메이션 클립·애니메이터(움직임은 코드로 짧게)

## 남은 문제
- 난이도·길이는 봇으로만 쟀다. 처음 하는 사람이 5~10분 걸리는지, 실제 손맛·무서움은 사람이 해 봐야 안다
- 배경음·좀비 목소리·발각음은 코드로 만든 소리다. 더 좋은 녹음(CC0)을 받으면 `EnemyVoiceData`·`AmbienceSettings`·`PlayerSoundSettings`의 클립만 바꾸면 된다
- 좀비는 통나무를 못 넘는다
- 앱으로 빌드해 본 적은 없다. 윈도우 빌드 모듈도 이 Mac의 Unity에 없다(Unity Hub에서 Windows Build Support (Mono) 설치 필요)

# 지금 있는 것
## 한 판의 흐름
- `Title` 씬(빌드 0번) START → `Mountain` 씬(빌드 1번) → 출구 수평 2.5m 안이면 탈출, 죽으면 실패 → 결과 화면에서 다시 하기 또는 타이틀. 빌드 순서 상수는 `StageOrder`
- `EscapeDirector`(산 씬에 하나)가 진행, 숫자는 `EscapeSettings`, 자리는 `TrailMap` → **규칙은 맵 모양을 모른다**. 새 자리도 `TrailMap`에 더한다
- 좀비 28마리는 시작할 때 무작위로 한꺼번에 놓고 죽여도 다시 안 나온다: 길에 19마리(넓게), 옛길·볼거리 둘레 '소굴'에 9마리(빽빽하게)
- 물건은 `LootPlacer`가 `LootSettings`대로 놓는다: 길가에 탄약·구급상자·지뢰, 볼거리 4곳에 주무기 하나씩(판마다 자리가 섞임)과 덤
- 화면: `PauseMenu`(timeScale 0) / `ResultMenu` / `SettingsPanel`(타이틀·일시정지가 같이 씀). 저장은 PlayerPrefs 세 개뿐: `GameSettings`의 감도·소리, `EscapeRecord`의 기록
- 타이틀 배경은 게임 화면을 찍은 그림(`Textures/Title`)이라 산이나 좀비 모습을 크게 바꾸면 다시 찍는다

## 산 맵
- 메뉴 **Allike → Map → Rebuild Mountain**이 무늬·식물·구조물·지형·NavMesh를 모두 코드로 만든다 (약 1분 20초, seed 고정이라 늘 같은 산). 메뉴는 확인 창을 띄우므로 MCP에서는 `MountainMapBuilder.BuildAssets()` → `BuildScene()` → `BakeNavMesh()`를 직접 부른다
- 일부만 바꿨으면 그 부분만 다시 만든다: 출구 문은 `MountainPlants.BuildExitGate`(프리팹이라 씬에 바로 반영), 표지판은 `Mountain/Signs`를 지우고 `MountainStructures.PlaceSigns` (둘 다 리플렉션으로)
- **씬의 `Mountain` 아래는 통째로 새로 생긴다** → 맵에 붙는 것은 생성 코드에 넣고, 손으로 놓을 것은 그 밖에 둔다. `Textures/Mountain`·`Prefabs/Mountain`도 덮어쓴다
- 340×340m, 북쪽 `Start`(높이 약 62m)에서 남쪽 `Exit`(약 13m)로. 본길 약 750m, 갈림길 8곳. 가운데 갈림길의 **옛길**(OLD TRAIL / CLOSED)은 약 100m 짧은 대신 좀비가 많다
- 막다른 길 끝의 볼거리 4곳: 야영지(Camp)·전망대(Lookout)·산장(Hut)·돌탑(Cairns). 길 좌표는 `MountainLayout`, 씬에선 `Mountain/TrailPoints`
- 표지판 거리는 실제 길 길이로 계산해 쓴다. 판은 눈높이(1.6m) 둘레에 띄엄띄엄 단다(붙이면 앞판이 뒤판을 가린다). 글씨는 `StrokeFont`가 획 메시로 그린다
- 나무·바위는 줄기·몸통만 충돌, 잎·뿌리·고사리·풀은 통과. 남서쪽 언덕(3,458㎡)은 길과 끊긴 NavMesh지만 길에서 닿을 수 없음을 확인했다

## 밤·빛 (숫자의 이유)
- 보이는 거리는 안개(Exponential Squared) 밀도로 정한다: 밀도 ≈ 1.52 ÷ '90% 가려지는 거리'(m). 지금 0.09 = 17m
- 환경 반사 세기는 0: 하늘 상자가 없으면 URP 기본 회색 반사가 나무 가장자리를 밝힌다
- 손전등 = Player `Weapon/Flashlight`(Spot, 그림자 있음). 산에선 흙·이끼가 어두워 세기 70 (씬에서 덮어씀, 프리팹은 28). Weapon 레이어는 비추지 않고, 총은 `ViewModelLight`가 따로 은은하게 밝힌다
- 나뭇잎 법선은 일부러 아래를 본다 (빛이 늘 아래에서 온다). 좀비 눈은 Unlit이라 어둠 속에서 먼저 보인다
- 달빛 줄기 `MoonBeams`는 투명 카드라 실제 조명이 아니다
- 가볍게: 카메라 far clip 28m(안개로 어차피 안 보임), `PC_RPAsset`의 깊이·불투명 텍스처는 꺼 둠 → 그걸 읽는 셰이더를 쓰려면 다시 켠다

## 플레이어
- `PlayerMover`: 땅에선 `NavMeshAgent.Move`, 몸 위치는 스크립트가 직접 정한다 (`updatePosition = false`). **`agent.nextPosition`엔 baseOffset 1m가 이미 들어 있다** (또 더하면 떠 있음). 공중에선 NavMesh를 떠나 `CapsuleCast`로만 막히고, 착지할 때 `Warp`로 돌아온다
- 화면 중앙 = 탄 방향: 카메라·총이 같은 `EyePosition`·`LookRotation`(반동 포함)을 읽는다. 예광선만 손에 든 총의 `Muzzle`에서 그린다
- 총 모델은 `WeaponCamera`(URP Overlay, Weapon 레이어만)가 위에 덧그려 벽에 파묻히지 않는다
- 입력은 `PlayerInputReader` 한 곳에서 읽고, 막을 땐 `AddBlock`/`RemoveBlock`. 커서는 `PlayerFirstPersonView`만 다룬다: 메뉴를 열 땐 `SetUiOpen(true)`(커서 풀고 조작 막음), 메뉴 없이 커서가 풀리면 `CLICK TO PLAY`를 띄우고 클릭으로 다시 잠근다

| 키 | 동작 |
|---|---|
| WASD / 마우스 / 스페이스 / 왼쪽 Shift | 이동 / 시선 / 점프 / 조용히 걷기 |
| 좌클릭 / 우클릭 / R / V | 사격 / 저격 조준 / 재장전 / 근접 |
| 1 · 2 / E / F / G / Esc | 총 바꾸기 / 줍기 / 손전등 / 지뢰 놓기 / 일시정지 |

템플릿의 `Attack`·`Sprint`·`Next`·`Previous`는 같은 키를 쓰지만 코드에서 읽지 않는다. 주울 수 있는 것은 `IInteractable`(레이어 11 `Pickup`), 바라보는 것을 `PlayerInteractor`가 찾는다

## 총
- 정의는 `GunData`, 목록은 `GunCatalog`: 기관단총·산탄총·소총·저격총(주무기) / 권총(시작). 판정은 `HitscanShooter`, 한 번의 결과는 `HitConfirm`
- `recoilRecoverySpeed`는 초가 아니라 **도/초**. `tagSlow`는 최고 속도만 낮추면 늦게 느려져서 `agent.velocity`도 같이 자른다
- 재장전 모션(`ViewModelReloadMotion` + `ReloadMotionTimeline`)의 시점은 `GunData.reloadSounds`의 `at`과 같은 자(재장전 시간의 비율)다 → 소리에서 실제로 크게 나는 순간에 맞춘다. 모델에서 움직이는 조각을 나눠 두었다: 소총·기관단총 `ChargingHandle`, 저격총 `Bolt`, 산탄총 `Shell`(한 발씩 넣기)
- 산탄총은 **빈 만큼만 한 발씩** 넣는다(예비 탄이 모자라면 있는 만큼). `GunData`의 `roundInsertStart`~`roundInsertEnd` 구간을 발 수만큼 되풀이하고, 한 발 들어갈 때마다 탄창이 늘어 도중에 총을 바꿔도 넣은 탄은 남는다. 넣는 도중에 좌클릭하면 멈추고 바로 쏜다(탄창이 비었거나 발사 간격이 남았으면 계속 넣는다). `reloadDuration`은 한 발만 넣을 때의 시간(1.83초)이고 한 발 늘 때마다 0.39초 길어진다. `roundInsertStart`·`roundInsertEnd`는 `VM_Shotgun` 시간표의 `newMagRiseStart`·`magSeatedAt`과 같아야 한다
- 총 모양은 메뉴 **Allike → Weapon → Rebuild Gun Models**(`GunModelMaker`, 모양은 `GunModels`)가 코드로 만들어 `VM_*` 프리팹에 입힌다. 프리팹에 손으로 붙인 자식은 지워지므로 모양은 코드에서 고친다. 움직이는 조각(`SlideAssembly`·`Magazine`·`ChargingHandle`·`Pump`·`Shell`·`Bolt`)과 `Muzzle`은 이름을 바꾸지 않는다
- 총 머티리얼은 metallic 0이다: 밤 산엔 주변 반사가 없어 금속으로 두면 새까맣게 나온다. 쇠 느낌은 색·반들거림과 밝게 닳은 모서리(`M_GunWorn`)로 낸다
- 예광선은 가산 머티리얼의 1.6cm 선이고 총구 0.5m 앞에서 시작한다 (가까우면 굵은 쐐기로 보인다)
- 총소리는 AudioSource 여러 칸을 돌려 쓴다 (한 칸에서 음높이를 바꾸면 앞 소리까지 바뀜). 소리 파일 설정은 `Assets/FreeWeaponSFX_v1.1`의 가져오기 값만 바꾸고 파일은 고치지 않는다

## 좀비
- `EnemyBrain`: Patrol → Investigate → Chase → Attack / Dead. 일반 `Enemy_Grunt`, 변형 `Enemy_Runner`(빠름)·`Enemy_Brute`(1.4배 덩치)는 스탯·공격·겉모습만 다르다
- 알아채는 길 세 가지: **눈**(앞쪽 시야각·거리 안에서 안 가림. 손전등을 끄면 거리 0.45배) / **불빛**(비춰지면 잠깐 뒤) / **소리**(`NoiseBus`: 총 32~60m, 발소리 9m, 착지 10m, 지뢰 50m → 소리 난 곳을 살피러 온다, Shift 걷기는 없음). 가려져 못 보면 몇 초 뒤 놓치고 마지막 본 곳을 살핀다. 맞은 좀비(`Alert`)는 포기하지 않는다
- 몸은 루트에 콜라이더 없이 `Head`·`Body`·`Leg_L/R`에 `HitZone`. 윗몸은 `UpperBody` 축으로 숙인다. 루트 = 바닥 +1m. 메시·무늬는 메뉴 **Allike → Enemy → Rebuild Zombie Models**(`ZombieModelMaker`)
- **먼 길은 `CalculatePath`가 도중에 멈춘다(PathPartial)**: 끊긴 게 아니라 한 번에 찾는 양을 넘은 것. 먼 좀비를 부를 땐 길을 짧게 나눈다

## 소리·HUD 그림
- 총소리·발소리는 녹음, 나머지(배경음·좀비 목소리·심장·줍기 등)는 메뉴 **Allike → Audio → Rebuild Generated Sounds**(`SoundMaker`)가 만든 `Audio/Generated`다. 다시 만들면 덮어쓴다
- 피격 테두리·방향 표시·조준경·총구 불꽃 그림은 **Allike → UI → Rebuild HUD Images**(`HudImageMaker`)

## 난이도 (봇으로 잰 기준, 값을 바꾸면 다시 잰다)
- 총 없이 본길만 달리기 135초: 5판 중 1판 사망, 산 판의 HP는 6~56 / 본길을 싸우며 가기 175~184초: HP 75~100, 탄약은 거의 바닥 / 옛길을 싸우며 가기 154~164초: HP 24~92

# 코드 규칙
- 폴더와 네임스페이스 1:1: `Assets/Scripts/<폴더>` = `Allike.<폴더>`. 예외: Camera → `Allike.CameraSystem`, Editor → `Allike.EditorTools`. Assembly Definition은 쓰지 않는다
- PascalCase 클래스·메서드, camelCase 필드. 매직 넘버 대신 상수·설정값
- **ScriptableObject** = 공유되는 정의·튜닝값 / **MonoBehaviour** = 씬에 붙는 것·라이프사이클 (얇게) / **일반 C# 클래스** = Unity 없이 도는 로직. 게임 매니저 싱글톤은 만들지 않는다
- 데미지는 `IDamageable.TakeDamage(DamageInfo)`로만. `Health`는 HP와 이벤트만 맡고 사망 처리는 구독자가 한다. `Core`는 다른 폴더를 참조하지 않는다
- UI는 이벤트 구독으로 갱신하고 첫 표시는 `Start`에서 맞춘다. 짧은 알림은 `GameMessage.Post`
- 자원을 쓰는 메서드(탄약 등)는 호출자를 믿지 말고 스스로 검사한다
- 입력은 Input System만 (`Input` 클래스 금지), 이동은 NavMesh (CharacterController 금지)
- **UI 문구는 영어**: 기본 폰트에 한글이 없어 □로 나온다
- 레이어: 8 Enemy, 9 Player, 10 Weapon(손에 든 총, 콜라이더 없음), 11 Pickup
- **static 상태는 Play를 다시 눌러도 안 지워진다** (Enter Play Mode에서 도메인·씬 리로드를 꺼 둠) → static 필드·이벤트를 만들면 `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`로 비운다 (`GameMessage` 참고)

# Unity 작업 주의
## 고치기
- 씬·프리팹은 MCP로만 고친다. `.unity`/`.prefab` YAML을 직접 고치거나 `.meta`를 직접 만들지 않는다. 임시 에디터 스크립트는 `Assets/Editor/TemporaryGeneratedScripts/`에 두고 끝나면 지운다
- **Play 중에 코드를 다시 읽으면(도메인 리로드) 안 된다**: Awake에서 찾아 둔 것과 Input System 상태가 비워져 `FootstepEmitter`·`PlayerGunner`에서 NullReferenceException이 매 프레임 쏟아진다. `.cs`를 고쳤을 때뿐 아니라 MCP 플러그인이 스스로 업데이트될 때도 일어난다 → `PlayModeReloadGuard`가 Play를 끌 때까지 미룬다. 그래서 Play 중에 고친 `.cs`는 Play를 꺼야 반영된다. 그래도 났으면 Play를 끄고 `EditorUtility.RequestScriptReload()`
- `.cs`를 고친 뒤엔 `editor | call RefreshAssets()`(rql-mutate)로 컴파일시킨다. 안 하면 옛 코드가 돈다. 오류는 콘솔이나 `Logs/Editor.log`(프로젝트 안)
- 내가 만들지 않은 저장 안 된 씬 변경이 있으면 저장하지도 버리지도 말고 먼저 알린다
- SO에 새 필드를 넣으면 의도한 값을 SerializedObject로 직접 넣고 저장한다. 클래스 이름을 바꿀 땐 `.cs`와 `.meta`를 같이 `git mv`
- 프리팹에 Light를 코드로 붙이면 `UniversalAdditionalLightData`가 씬 인스턴스에만 붙는다 → `PrefabUtility.GetAddedComponents`로 찾아 프리팹에 Apply
- 이미 쓰는 메시 에셋을 `EditorUtility.CopySerialized`로 덮으면 화면엔 옛 모양이 남는다 → `mesh.Clear()` 후 다시 채운다 (`MeshBuilder` 참고)
- `Mathf.SmoothStep(a, b, t)`은 셰이더의 `smoothstep(a, b, x)`와 다르다 (앞의 둘이 결과 값)
- URP 카메라 `cullingMask`를 0으로 두면 화면이 안 지워진다. `InputSystemUIInputModule`의 액션은 코드로 `actionsAsset`에 넣지 말고 SerializedObject로 참조를 넣는다
- 빌드하면 `*_RPAsset`·`UniversalRenderPipelineGlobalSettings`의 `m_Prefilter*`와 `ProjectSettings`의 `preloadedAssets`가 다시 써진다 (빌드의 일부라 같이 커밋)
- `csharp-exec`: `BodyPart`는 `Allike.Core.BodyPart`로 쓰고, 컴포넌트에 `??`를 쓰지 않는다 (가짜 null)

## Play로 확인
- 산 씬을 열고 Play하면 된다. 타이틀에서 시작되면 `SceneManager.LoadScene(1)`
- 총을 하나씩 들어 보기: Play 중 메뉴 **Allike → Weapon → Try In Play**(`GunTryOut`). 탄도 가득 채운다. 손으로 할 땐 커서가 잠겨 있으니 Esc를 먼저 누른다
- `csharp-exec`에서 `await Task.Delay(ms)` 하는 동안 Play가 돈다 → 상태를 시간별로 재서 확인한다. 화면은 `screenshot-game-view`(HUD 포함, Play 중에만 실제 값)
- 자리 옮기기 `NavMeshAgent.Warp`, 안 죽게 `Health.Initialize(1000)`, 죽는 시험 `Initialize(20)`. 사격은 `PlayerGunner`의 private `HandleTrigger(true, true)`를 리플렉션으로
- 키·마우스 흉내: 에디터가 뒤에 있으면 `QueueStateEvent`는 버려진다 → `InputSystem.onAfterUpdate`(Dynamic)에서 `InputState.Change`로 직접 바꾼다. `lookPitch`는 +가 위. 실제 손맛은 사용자만 확인할 수 있다
- `Warp` 직후 같은 프레임의 레이 검사는 `Physics.SyncTransforms()`가 먼저다. 좀비는 다음 프레임까지 몸이 1m 낮다
- 난이도는 `MountainMapBuilder.RouteToExit(옛길로 갈지)`의 1m 간격 점을 따라가는 봇으로 여러 판 잰다(산 씬이 열려 있어야 함). **배속으로 잴 땐 카메라·HUD를 끄고 게임 뷰를 최대화해 프레임을 200 이상으로 올린다**. 그냥 5배로 돌리면 한 프레임이 0.15초라 좀비가 스쳐도 안 맞은 것으로 나온다
- **게임 중 자주 켜고 끄는 것은 `SetActive`가 아니라 `Renderer.enabled`·`Light.enabled`로 한다**: `SetActive`는 Hierarchy 창을 다시 그리게 해 그 순간 프레임이 두 배로 튄다 (창이 같이 보일 때만, 앱과는 무관). 쏠 때마다 끊기던 원인이었다 (`MuzzleFlash`)
- 프레임은 게임 뷰를 최대화하고 잰다. 씬 뷰가 같이 보이면 반으로 나온다 (참고: 60 고정, 제한을 풀면 약 106)
- 시험 기록이 남지 않게 PlayerPrefs의 `BestEscapeSeconds`를 시험 전에 읽어 두고 끝나면 그 값으로 되돌린다 (없었으면 지운다)
- 무거우면 렌더 배율·잎 그림자·나무 수부터 줄인다
- 소리가 `isPlaying`인데 `timeSamples`가 0이면 맥 출력 장치가 바뀐 것 → Play를 끄고 `AudioSettings.Reset(AudioSettings.GetConfiguration())`

## 앱 빌드 (배포할 때)
- 에디터의 빌드 대상이 아직 WebGL이다 → 첫 앱 빌드 전에 Standalone(맥)으로 바꾼다 (에셋을 다시 가져오느라 오래 걸릴 수 있음)
- 회사 이름·앱 이름은 설정·기록이 저장되는 자리를 정한다 → 첫 배포 전에 정하고 그 뒤로 바꾸지 않는다
- 앱은 에디터와 같은 `PC_RPAsset`(품질 PC)을 쓴다. 결과물은 git에서 빠지는 `Builds/` 아래에 둔다
