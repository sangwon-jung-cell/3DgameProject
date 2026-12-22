# 프로젝트 개요
- 프로젝트명: allike
- **웹(WebGL)에서 하는 1인칭 FPS 디펜스**. 안개 낀 숲 가운데 거처(집)를 지키며 숲에서 몰려오는 좀비 10웨이브를 버틴다. 좀비를 잡아 동전을 모으고, 웨이브 사이 상점에서 총·탄약·HP·집 수리·지뢰·기관총 포탑을 산다
- 최종 목표는 **1~3명 협동** (2026-12-13 사용자 결정). 멀티플레이는 접속 중계(Unity Relay 등 계정 연결 필요) 때문에 **지금은 만들지 않고 혼자 하는 버전만** 있다. 나중에 붙일 때를 위해 준비 투표·지갑은 여러 명 기준으로 짜 둠 (아래 '멀티플레이 (나중에)')
- 흐름: ARPG 슬라이스(2026-11-30) → 쿼터뷰 슈터(12-01) → 1인칭 + 동전·상점(12-03) → 숲 맵 하나 + 10웨이브 생존(12-09) → 지킬 집(12-12) → **웹 FPS 디펜스: 웨이브 사이 상점·준비 투표·지뢰·포탑·좀비 3종, 타이틀 상점·저장 삭제(12-13, 커밋 41)**. 옛 방향의 내용은 지웠다 (필요하면 git 기록 참고)
- **2026-12-19 방향 전환 결정: 밤 산속 탈출** (아래 '새 방향: 산속 탈출'). 지금은 2단계(밤·손전등 커밋 42, 산 맵 커밋 43)까지 했고 산 맵은 아직 START와 연결 안 됨. 이 문서의 집 지키기·웨이브·상점·동전 설명은 아직 지금 코드 그대로다. 단계마다 바꾸면서 고쳐 쓴다
- Unity 6000.6.1f1 / URP 17.6, MacBook Air (Apple Silicon) 개발. 칩 내장 GPU이고 팬이 없어 열이 쌓이면 성능이 떨어진다 → 그래픽 설정은 가볍게 유지 (에디터·맥 60fps 상한, SSAO 끔, 그림자 2단계 30m. 웹은 Mobile 품질: 렌더 0.8배, 그림자 1단계)
- 1인 개발, 바이브코딩으로 진행 중

# 게임 방향
## 새 방향: 산속 탈출 (2026-12-19 사용자 결정)
- 한 줄: **밤에 산속에서 길을 잃었다. 좀비를 피하거나 잡으며 등산로를 찾아 탈출한다.** 어두운 밤 + 몇 미터밖에 안 보이는 시야로 긴장감
- 정한 것
  - **탈출로 완전히 바꾼다**: 집 지키기·10웨이브·준비 투표·웨이브 사이 상점은 없앤다 (탈출 모드를 따로 두지 않음)
  - **길 찾기 = 등산로 표지판 + 시작할 때 주는 나침반**
  - **장비는 길에서 줍는다** (탄약·구급상자·총). **좀비가 죽을 때 떨어지는 동전과 동전 상점은 일단 없앤다**
  - 순서: 먼저 지금 숲에 밤·손전등·짧은 시야를 입혀 긴장감을 느껴 본 뒤 산 맵을 만든다
- 그대로 쓰는 것: 1인칭 이동·점프·사격·총 5종·재장전 모션·좀비 3종 AI·소리·발소리·히트마커. 1~3명 협동 목표도 그대로
- 단계 (아래 '진행 상황'의 표. 순서·내용은 해 보면서 바꿀 수 있음): 밤·손전등(42) → 산 지형 맵(43) → 탈출 한 판 흐름: 출발·탈출 지점, 집·웨이브·투표·동전·상점 없애기(44) → 등산로 표지판 + 나침반(45) → 길에서 줍는 장비(46) → 산을 돌아다니는 좀비·소리/불빛에 모여듦(47)

## 밤·손전등 (커밋 42, 2026-12-19 — 지금 숲에서 시험)
- 숲 씬 조명 (Lighting 창 Environment, 씬에 저장):
  - 안개 Exponential Squared, 색 (0.012, 0.016, 0.022) 거의 검정, **밀도 0.09** → 5m 18% · 10m 56% · 15m 84% · 17m 90% · 20m 96% 가려짐 (처음 0.12 = 12.5m였는데 2026-12-22 사용자 요청 "조금만 멀게"). **시야 길이는 이 밀도로 조절** (밀도 ≈ 1.52 ÷ '90% 가려지는 거리')
  - 주변광 Trilight 하늘 (0.016, 0.02, 0.03) / 수평 (0.01, 0.012, 0.016) / 땅 (0.005, 0.005, 0.006) — 손전등 밖은 2~3m 안 윤곽만 겨우
  - **반사 세기(Environment Reflections Intensity) 0**: 하늘 상자가 없으면 URP가 기본 회색 반사 큐브를 써서 나무 가장자리가 어둠 속에서 회색으로 빛났다 (프레넬). 밤엔 0
  - 해 → `Moonlight`(이름 바꿈): 푸른빛 (0.6, 0.7, 0.9), 세기 0.05, 그림자 없음
  - MainCamera 프리팹: 배경 = 안개색, 먼 평면 40m (예전 90m)
- 손전등: Player 프리팹 `Weapon`(눈·시선을 따라가는 기준점) > `Flashlight`(Spot Light, 눈 기준 (0.08, -0.06, 0.05)m, 시선 방향). 따뜻한 흰색 (1, 0.95, 0.86) · 세기 28 · 거리 30m (안개를 옅게 하며 18 · 25m에서 올림) · 바깥 55° / 안쪽 25° · Hard 그림자(나무 줄기·좀비 그림자가 빛 속에 생김) · **Weapon 레이어는 비추지 않음** (바로 옆이라 총이 새하얗게 탔음). 항상 켜져 있고 끄는 키는 없음
  - 총은 `Weapon` > `ViewModelLight`(Point, Weapon 레이어만 비춤, 세기 0.35 · 1.5m, 그림자 없음)가 은은하게 밝힌다 (안 그러면 총·재장전 모션이 어둠에 묻힘)
- 좀비 눈(Unlit 노랑)은 빛을 안 받아도 보여서 어둠 속 노란 눈이 먼저 보인다. 다만 안개는 받아서 20m쯤이면 눈도 거의 사라짐
- Play 확인 (빈터 남쪽에서 손전등 앞 좀비): 5m·10m 또렷 · 15m 윤곽 + 눈 · 20m 눈만 희미. 손전등 밖은 거의 검정. 에디터 59.4fps(60 상한). 웹 빌드(앱 내장 브라우저)에서도 손전등·그림자가 보이고 그래픽 오류 없음 (fps·웹은 거리를 늘리기 전 값으로 확인)
- 지금은 집 지키기 게임 그대로에 밤만 입힌 시험이다 (HUD·웨이브·상점 그대로)

## 산 맵 (`Mountain` 씬, 커밋 43, 2026-12-22)
- 사용자가 준 사진(이끼 낀 굵고 휜 나무, 고사리, 보라색 꽃, 뿌리 낀 좁은 흙길, 나무 사이 빛줄기)의 느낌을 **밤**으로 옮김. 받은 파일 없이 무늬·식물·지형을 모두 코드로 만든다
- **시험: `Assets/Scenes/Mountain.unity`를 열고 Play.** 빌드 설정엔 아직 없고 START는 여전히 숲으로 간다 (44에서 연결)
- **메뉴 Allike → Map → Rebuild Mountain**이 처음부터 다시 만든다 (약 30초). 씬의 `Mountain` 아래가 통째로 새로 생기니 손으로 놓은 것은 그 밖에 둔다. 값을 안 바꾸면 늘 같은 산 (seed 고정)
  - 코드 `Scripts/Editor/Mountain/`: `MountainLayout`(길 좌표·땅 높이) · `MountainMapBuilder`(지형 칠하기·심기·달빛·굽기) · `MountainPlants`(나무·바위·고사리 모양) · `MountainTextures`(무늬 그리기) · `MountainMaterials` · `MeshBuilder` · `MapNoise`
- 크기 240×240m. 북쪽(높이 약 45m) `Start`에서 남쪽(약 16m) `Exit`로 내려간다. 본길 약 360m = 권총 들고 쉬지 않고 달리면 약 1분
  - 갈림길: 서쪽 막다른 길, 서쪽에서 본길로 되돌아오는 길, 북동쪽 막다른 길(다시 올라감), 남동쪽 막다른 길. 자리는 씬 `Mountain/TrailPoints`(Start·Exit·Junction_*·DeadEnd_*) — 표지판·탈출 판정에 쓸 것
  - 길은 골짜기를 따라가고 길 사이는 능선이라 대부분 45° 넘게 가파르다 (못 올라가지만 낮은 곳은 넘을 수 있음). 맵 가장자리는 비탈
- 심은 것: 이끼 나무 5종 517 · 가는 나무 3종 1103 · 바위 380 · 쓰러진 나무 46 (모두 줄기·몸통만 충돌, 뿌리·잎은 통과). 고사리·풀·꽃덤불은 Terrain 디테일(인스턴싱, 26m까지, 충돌 없음)
- 나뭇잎 법선은 일부러 아래를 보게 했다: 빛이 늘 손전등(아래)에서 오기 때문
- 밤 조명은 숲과 같고 안개(보이는 거리 17m)도 같다. 다른 점: 달 세기 0.22, 주변광 하늘 (0.075, 0.1, 0.145), **손전등 세기 70** (이 씬의 Player에서만 덮어씀, 프리팹은 28). 흙·이끼 색이 어두워 같은 값이면 안 보임
- 달빛 줄기 `MoonBeams` 71개: 더하기 투명 카드 3장, 카메라 1.5~7m에서 옅어짐 (빛 안에 들어가면 잘린 면이 보이던 것). 실제 조명은 아님
- UI: 이 씬에서만 웨이브·집·동전·상점 화면을 끄고 `WaveHud`를 뗐다 (UI 프리팹은 그대로)
- NavMesh: `Scenes/Mountain/NavMesh-Mountain.asset`, Height Mesh 켬 (발 높이가 지형과 0.00m 차이). **나무가 빽빽해 출발→탈출처럼 먼 길은 `CalculatePath`가 도중에 멈춘다(PathPartial)** — 길이 끊긴 게 아니라 한 번에 찾는 양을 넘은 것. 짧게 나누면 이어진다. 좀비를 먼 곳에서 추적시킬 때(47) 주의
- 웹 확인 (산만 따로 빌드, 앱 내장 브라우저): 에디터와 같게 보이고 오류 없음. 압축 전체 약 28MB. 새 셰이더 조합 때문에 산이 든 첫 웹 빌드는 오래 걸려 MCP가 5분에서 끊긴다 → 빌드는 계속 도니 `Logs/Editor.log`의 `Build Finished`를 기다릴 것
- Play 확인: 출발→탈출 61초에 한 번도 안 걸림, 60fps. 비탈 36°에서 점프: 제자리 0.68초 · 내리막 0.89초 · 오르막 0.41초

## 한 판의 흐름 (커밋 41, 2026-12-13 사용자 결정 — 산속 탈출로 바뀔 예정)
1. 타이틀 화면: START / QUIT (웹에선 QUIT 숨김). 상점·저장은 없다 — **매 판 동전 0, 권총 하나로 시작**
2. START → 숲(`Forest`) 가운데 **지킬 집** 안에서 시작. **준비 단계**: F(준비)를 누르면 3초 세고 1웨이브 시작
3. 웨이브마다 숲 가장자리에서 좀비가 나와 **집으로 몰려가 벽을 두드리고**, 가까이서 보이는 플레이어는 쫓아와 할퀸다. 잡으면 동전이 떨어진다. 지뢰(G)·포탑(T)은 언제든 놓을 수 있다
4. 웨이브의 적을 다 잡으면 **쉬는 시간 — 시간 제한 없음**. 바닥 동전은 지갑으로 빨려 오고, **B로 상점**을 열어 사고, **F로 준비**하면 다음 웨이브 (여럿이면 과반수가 준비해야 시작). **탄약·HP·집은 저절로 채워지지 않는다** (2026-12-13 사용자 결정 — 전엔 탄약을 채워 줬음)
5. **10웨이브를 다 깨면 승리**, **죽거나 집이 무너지면 패배** → 몇 초 뒤 타이틀 (중간에 나가기는 없음)

## 동전
- 적을 처치하면 그 자리 바닥에 동전이 떨어지고, 플레이어가 가까이 가면 빨려 들어온다 (지뢰·포탑이 잡아도 떨어짐)
- 동전 개수는 **막타가 맞은 부위**로 정한다: 머리 2개 / 몸통·다리·근접·폭발 1개 × 좀비 종류 배수(`CoinDropper.rewardMultiplier`: 일반·빠른 1, 덩치 5). **동전 1개 = 5** (`CoinSettings.valuePerCoin`) → 일반 좀비 몸통 처치 5, 머리 10, 덩치 25~50
- 구현 (커밋 30): 적의 `CoinDropper`가 `Health.OnDied`에서 `Health.LastHit`을 보고 `CoinSettings.GetCoinCount × rewardMultiplier`만큼 `Coin` 프리팹을 만든다. 동전은 죽은 자리 둘레 0.42~0.7m의 NavMesh 위로 포물선을 그리며 튀고(0.45초), 바닥 0.25m 위에서 돌며 떠 있다가, 플레이어 가슴이 3m 안에 오면 가속하며 날아와 0.35m 안에 닿으면 `Wallet`에 들어간다. 콜라이더가 없어 사격·이동 판정에 끼지 않는다
- **웨이브를 깨는 순간 바닥에 남은 동전은 바로 지갑에 들어간다** (`Coin.CollectAllRemaining`, `WaveDirector`가 부름)
- `Wallet`(static) = 이번 판 동전 하나뿐 (`Coins`, `Add`, `CanAfford`, `TrySpend`, `ResetForNewRun`). `WaveDirector.Awake`가 0으로 비운다. 판을 넘어 남지 않고 파일에 저장하지 않는다. 죽은 뒤엔 동전이 빨려 오지 않는다
- 한 판(10웨이브)에 좀비 188마리 (일반 140 · 빠른 36 · 덩치 12) → 전부 몸통이면 약 1180, 머리를 섞으면 1500~2000

## 무기 칸
- 2칸: **1번 = 주무기**(상점에서 삼), **2번 = 보조무기**(시작 권총). 3번 칼은 없다 (V 근접 할퀴기가 그 역할)
- **처음엔 권총만** 든다 (1번 칸 비어 있음). 상점에서 주무기를 사면 **1번 칸의 원래 총은 버리고** 새 총을 처음 탄약 가득 들고 바로 꺼낸다 (`PlayerGunner.EquipPrimary`)
- 총 5종 (`GunCatalog` 순서 = 상점 순서): 기관단총 `Gun_SMG` · 산탄총 `Gun_Shotgun` · 소총 `Gun_Rifle` · 저격총 `Gun_Sniper` (주무기) / 권총 `Gun_Pistol` (시작 보조, 팔지 않음). 포탑 총 `Gun_Turret`·적 권총 `Gun_EnemyPistol`은 목록에 없음
  - 산탄총: 한 발에 탄알 12개(`GunData.pelletsPerShot`, 사용자가 Inspector에서 8 → 12로 바꿈, 커밋 41.5에 들어감), 이동·연사 퍼짐으로 가운데 방향을 한 번 정하고 탄알마다 4°(`pelletSpreadAngle`) 안에서 따로 퍼짐. 탄은 1발만 줄고 데미지는 탄알마다. 예광선도 탄알마다 (`HitscanTracer`가 선을 최대 12개까지 복제해 돌려 씀)
  - 저격총: **우클릭(Aim) 한 번에 조준 켜기 / 다시 누르면 끄기** (2026-12-13 사용자 요청, 전엔 누르고 있는 동안만) — 시야각 75 → 25°(`zoomFieldOfView`, `FirstPersonCameraFollow`가 빠르게 좁힘), 손에 든 총 숨김(`WeaponHolder`), 마우스 감도 0.35배(`zoomLookSensitivity`, `PlayerMover.SetLookSensitivityMultiplier`). 조준 없이 쏘면 퍼짐 +6°(`unzoomedExtraSpread`). 쏘고 나도 조준은 유지. 재장전·총 바꾸기·상점 열기·커서 풀림·사망 때 풀리고, 끝나도 저절로 다시 켜지지 않는다 (`PlayerGunner.UpdateZoom`, `zoomToggledOn`). 조준 화면 테두리(스코프 그림)는 없다
  - 같은 소리 파일을 다른 총에 쓸 때 `GunData.firePitch`로 기본 음높이를 바꿈 (기관단총 1.18 = 소총 소리를 가볍게, 저격총 0.72 = 묵직하게, 포탑 0.9)
- 구현 (커밋 32에서 이어짐):
  - `GunData`: `gunId`(로그·시험용 고정 ID: smg / shotgun / rifle / sniper / pistol / turret / enemy_pistol), `slot`, `viewModelPrefab`, `equipDuration`, 상점 값(`price`, `ammoPackSize`·`ammoPackPrice` = 탄약 한 묶음, `maxReserveAmmo` = 예비 탄 최대치)
  - `GunCatalog`(SO, `Data/Skills/GunCatalog.asset`) = 상점에서 파는 총 목록 + 시작 권총
  - `PlayerGunner`: 판 시작(Awake) 때 시작 권총만 가득 장전해 든다. 칸마다 탄을 따로 기억. 숫자키 1·2(`TrySwitchTo`): 빈 칸·같은 칸이면 무시, 재장전 취소, 꺼내는 동안 쏘기·재장전 불가, 연사 퍼짐 처음부터, 이동 배율 새 총 기준. `OnWeaponChanged(GunData)`·`OnZoomChanged(bool)` 발행. 상점용 `EquipPrimary`·`AddReserveAmmo`·`GetMagazine`·`GetReserve`·`IsReserveFull`
  - `WeaponHolder`가 처음 드는 총의 모델을 `Weapon/Mount` 아래 만들어 두고 바꿔 들면 켜고 끈다 (새로 산 총은 그때 만듦). 바꿔 들면 꺼내는 시간의 60% 동안 아래 15cm·총구 30° 숙인 자세에서 올라온다
  - HUD: 탄약 위에 `1  SMG` / `2  PISTOL` (`WeaponNameLabel`, `AmmoHud.weaponLabel`). GunData 이름은 영어 (TMP 한글 없음)

## 웨이브 사이 상점 (커밋 41)
- **웨이브 사이(준비 단계·쉬는 시간)에만** B로 연다 (싸우는 중엔 "SHOP OPENS BETWEEN WAVES" 알림). B·Esc·CLOSE로 닫고, 웨이브가 시작되거나 죽으면 저절로 닫힌다. 열려 있는 동안 커서가 보이고 이동·시선·사격이 막힌다 (`PlayerFirstPersonView.SetUiOpen` → `PlayerInputReader.AddBlock`). 게임 시간은 멈추지 않음
- 화면 (`UI` 프리팹 `BreakShop` > `ShopPanel`, `BreakShopMenu`): 위 = 다음 웨이브·가진 동전 / 왼쪽 열 = WEAPONS(주무기 4종) + AMMO(주무기 탄·권총 탄) / 오른쪽 열 = SUPPLIES(HP 회복·집 수리) + DEFENSES(지뢰·포탑) / 아래 = CLOSE [B] · 안내 · READY [F] (F와 같음, 준비 수 표시)
- 한 줄 = 이름 · 설명(성능 또는 지금 상태: RESERVE 36 / 60, HP 75 / 100, CARRYING 1 / 10 …) · 가격 · 버튼. 버튼: BUY(살 수 있음, 가격 노랑) / BUY 꺼짐(돈 모자람, 가격 빨강) / 꺼진 이유(EQUIPPED·FULL·MAX·-)
- 줄은 `BreakShopMenu.Start`에서 숨겨 둔 견본 줄(`RowTemplate`, `ShopItemRow`)·견본 제목(`HeaderTemplate`)을 복제해 만든다. 새 주무기는 `GunCatalog`에 넣기만 하면 뜬다
- 상품 규칙은 `Allike.Shop`(`Scripts/Shop/`)의 `ShopItem`들: `GunItem` · `AmmoItem`(칸별) · `HealItem` · `RepairItem` · `MineItem` · `TurretItem`. 각자 `Availability`(Buyable / TooExpensive / Blocked + 이유)를 알려 주고 `TryBuy`가 스스로 다시 검사한 뒤 `Wallet.TrySpend` → 전달. 죽었으면 못 삼
- 가격·양: 총·탄약은 각 `GunData`, 나머지는 `ShopSettings`(`Data/Shop/ShopSettings.asset`), 들고 다닐 수 있는 지뢰·포탑 수는 `MineData`·`TurretData` (아래 '현재 튜닝값')

## 준비 투표 (웨이브 시작)
- `ReadyVote`(일반 C# 클래스, Stage): 플레이어 ID별 준비를 켜고 끈다. **과반수(절반 초과)**가 준비하면 시작 — 혼자 1/1, 둘이면 2/2, 셋이면 2/3
- `WaveDirector`가 웨이브 사이에 F(`Ready` 액션) 또는 상점의 READY 버튼(`ToggleLocalReady`)을 받는다. 과반수가 되면 `WaveSettings.startCountdown`(3초) 세고 시작, 세는 동안 과반수가 깨지면(F 다시 누름) 취소. 웨이브가 시작되면 투표를 비운다
- 지금은 `PlayerCount = 1`, 로컬 플레이어 ID 0 고정
- HUD (`WaveHud.promptLabel`, 화면 아래 가운데): `[F] START WAVE (0/1)   [B] SHOP` / `WAITING FOR OTHERS (1/2)` / `WAVE 3 STARTS IN 2   [F] CANCEL (1/1)`. 싸우는 동안엔 숨김

## 멀티플레이 (나중에, 2026-12-13 사용자 결정)
- 웹에서 1~3명 협동. 접속은 계정 연결이 필요한 중계(Unity Relay + 방 코드 등)를 써야 해서 **지금은 만들지 않기로 함** — 다시 꺼낼 때 방식부터 정한다
- 정해 둔 규칙: **동전은 각자 지갑** (자기가 잡은 좀비 동전은 자기 것, 집 수리·포탑·지뢰도 누구든 자기 돈으로) / **죽으면 관전하다 그 웨이브가 끝나면 집 안에서 HP 50으로 부활**, 모두 죽거나 집이 무너지면 패배 (혼자면 죽으면 바로 패배) / 다음 웨이브는 **과반수 준비**로 시작
- 붙일 때 바꿀 곳: `Wallet`(static 하나 → 플레이어별), `WaveDirector.PlayerCount`·로컬 ID, 좀비가 노리는 플레이어(지금은 Player 태그 하나), 적 수를 인원에 맞게 늘리기, 부활

## 넣지 않는 것
- 레벨·경험치·스킬 트리. 성장은 한 판 안의 동전 + 상점뿐
- 판을 넘는 저장 (동전·총 모두 매 판 처음부터 — 2026-12-13 타이틀 상점·저장 파일 삭제. 예전 `save.json`은 이 Mac의 `~/Library/Application Support/DefaultCompany/allike/`에 남아 있지만 아무도 안 읽음)
- 탄약·HP·집의 자동 회복 (전부 상점에서 삼)
- **1인칭 팔·손** (2026-12-13): 도형으로 총을 쥔 팔을 만들어 봤지만(상자 + 갈색 장갑 → 둥근 캡슐 손가락 + 맨손) "너무 이상하다"고 해서 지웠다. 총만 떠 있는 지금 모습 그대로 둔다
- 애니메이터·애니메이션 클립 (프리미티브 도형으로 진행. 움직임은 코드로 짧게 — 총 킥 `WeaponHolder`, 권총·소총 재장전 `ViewModelReloadMotion`, 좀비 공격 숙이기 `EnemyAttackMotion`, 폭발 `ExplosionEffect`), 파티클 VFX
- 소리는 **플레이어 총소리·재장전·꺼내기·빈 탄창 딸깍 + 포탑 총소리 + 지뢰 폭발음 + 플레이어·좀비 발소리 + 적을 맞힌 소리**만 있다. 좀비 목소리·내가 맞았을 때 소리·배경음 없음
- 게임 매니저 싱글톤, 오브젝트 풀링 (웨이브 적은 `WaveDirector`가 그때그때 Instantiate하고 죽으면 Destroy. 동시에 최대 10마리)
- 앉기, 중간에 나가기(일시정지 메뉴)

# 환경
- 입력: Input System (신형) 사용 — 레거시 `Input` 클래스 사용 금지
- 카메라: 자체 `FirstPersonCameraFollow`가 플레이어 눈 위치·시선에 붙는다
- 이동: NavMesh (AI Navigation 패키지) 기반, CharacterController 미사용
  - 몬스터: NavMeshAgent 경로 추적
  - 플레이어: WASD 직접 이동 (`NavMeshAgent.Move`). 벽은 NavMesh 경계가 막고, 몬스터와의 몸 충돌은 `SphereCast`로 처리. 몸은 마우스 좌우로 돌림. 점프 중엔 NavMesh를 떠나 물리 충돌로만 막힌다 (아래 '점프')
- 에디터 조작: Unity MCP 서버로 Claude가 에디터를 직접 조작
- UI: TextMeshPro (Essentials 임포트 완료, `Assets/TextMesh Pro/`). 기본 폰트 LiberationSans에 **한글 글리프가 없어 UI 문구는 영어로** 쓴다 (한글 쓰면 □로 나옴)
- **웹(WebGL)이 목표 플랫폼** (커밋 41~). 에디터의 빌드 대상도 WebGL로 바꿔 둠
  - 빌드: 메뉴 **Allike → Build → WebGL** (`Scripts/Editor/WebBuildMenu.cs`) → `Builds/WebGL/` (git 제외). 템플릿 `Assets/WebGLTemplates/FullWindow`(브라우저 창을 꽉 채움, 로딩 막대, `devicePixelRatio: 1`로 레티나에서도 가볍게), Gzip 압축 + 압축 풀기 대비책(어떤 서버든 열림), 데이터 캐시, 백그라운드 실행
  - 로컬에서 열기: `Builds/WebGL`에서 `python3 -m http.server 8765` → http://localhost:8765 (index.html을 파일로 직접 열면 안 됨). `.claude/launch.json`의 `web-build`로도 띄움
  - 웹은 품질 단계 Mobile(`Mobile_RPAsset`: 렌더 0.8배, 그림자 1단계 50m·1024, 부드러운 그림자 끔)을 쓴다. 프레임은 브라우저에 맡김(`FrameRateLimiter`가 웹에선 -1)
  - **`Mobile_RPAsset`의 추가 조명 그림자(Additional Lights > Cast Shadows)는 켜 둬야 한다** (2026-12-13): 끄면 URP가 그림자 자리에 일반 텍스처(16×16 sRGB)를 끼워 넣고, WebGL이 이걸 그림자 샘플러로 읽는 그리기를 전부 거부해 숲·집·총이 하나도 안 보인다 (콘솔 `GL_INVALID_OPERATION: Mismatch between texture format and sampler type`). 맥 에디터(Metal)에선 멀쩡해서 웹에서만 드러남. 그림자를 쓰는 추가 조명이 없으면 실제로 더 그리는 건 없다
  - 템플릿의 `errorHandler`가 마우스 잠금 거절 오류(Esc로 푼 직후 다시 클릭 등)를 삼킨다. 없으면 Unity가 "An error occurred running the Unity content" 창을 띄움
  - 빌드하면 URP가 `*_RPAsset`·`UniversalRenderPipelineGlobalSettings`의 셰이더 정리 값(`m_Prefilter*`)을, Input System이 `ProjectSettings`의 `preloadedAssets`를 다시 쓴다 (빌드의 일부라 같이 커밋). 루트 `Data/Plugins`(Burst 찌꺼기)는 git 제외
  - 확인 (2026-12-13, 앱의 내장 브라우저 패널): 타이틀 → START → 숲·HUD·준비 투표·상점이 웹에서 돈다. 패널은 마우스 잠금을 못 하고 숨겨진 상태라 프레임(약 32fps)은 참고만. **실제 브라우저(Chrome·Safari)에서 마우스 잠금·프레임은 아직 확인 안 함**
  - 웹은 커서 잠금을 클릭 때만 걸 수 있고 Esc가 잠금을 푼다 → 화면 없이 커서가 풀리면 조작을 막고 `CLICK TO PLAY`를 띄워 클릭으로 다시 잠근다 (`PlayerFirstPersonView`, `CursorHintHud`). 타이틀의 QUIT는 웹에서 숨김

## 조작 (InputSystem_Actions의 Player 맵)
| 액션 | 바인딩 | 동작 |
|---|---|---|
| Move | WASD / 방향키 / 패드 왼쪽 스틱 | 몸 기준 직접 이동 (W = 정면) |
| Look | 마우스 이동량 | 좌우 = 몸 회전, 위아래 = 고개 (±85°) (템플릿 액션 재사용, 패드 스틱 감도는 미조정) |
| FireGun | 좌클릭 (누르고 있으면 연사) | 히트스캔 사격. 자동 소총은 누르는 동안 9.75발/초 |
| Jump | 스페이스 / 패드 A | 점프 (발로란트 근사, 아래 '점프'). 템플릿에 있던 액션을 그대로 씀 |
| MeleeAttack | V | 근접 범위 공격 (할퀴기) |
| Reload | R | 재장전 |
| Walk | 왼쪽 Shift (누르는 동안) / 패드 왼쪽 스틱 누르기 | 걷기 (빈손 4.1m/s × 총 이동 배율). 걷기 퍼짐이 적용됨 |
| SelectPrimary / SelectSecondary | 1 / 2 | 1번 칸(주무기) / 2번 칸(권총)으로 바꿔 들기. 빈 칸이면 무시 |
| Aim | 우클릭 (누를 때마다 켜고 끄기) | 조준경 확대 (저격총만) |
| Ready | F | 웨이브 사이: 준비 켜기/끄기 (과반수면 3초 뒤 웨이브 시작). 상점이 열려 있어도 됨 |
| Shop | B | 웨이브 사이: 상점 열기/닫기 |
| PlaceMine / PlaceTurret | G / T | 조준한 바닥(5m 안)에 지뢰 / 기관총 포탑 놓기. 언제든 |
- 상점이 열려 있거나 커서가 풀려 있으면 `PlayerInputReader.AddBlock`으로 이동·시선·사격·설치 입력이 0/false가 된다 (Ready·Shop은 막혀도 읽힘)
- 템플릿에 원래 있던 `Attack`(좌클릭)·`Sprint`(Shift) 액션은 같은 키를 쓰지만 코드에서 읽지 않으므로 무시해도 됨

# 폴더 구조
```
Assets/
├── Scripts/
│   ├── Core/       Health(HP + 회복 Heal), IDamageable, DamageInfo(데미지량 + 부위 + 총/근접/폭발, BodyPart·DamageKind enum), FrameRateLimiter(static, 60fps 상한·웹은 브라우저), GameMessage(static, 화면 아래 짧은 알림), MovementSlow(맞으면 잠깐 느려지는 감속, 일반 C# 클래스), AudioClipPicker(static, 소리 목록에서 무작위로 고르되 연달아 같은 것 피하기),
│   │               발자국: FootstepData(SO), FootstepEmitter, FootstepCadence(걸음 시점, 일반 C# 클래스), IFootstepMotion(PlayerMover·EnemyBrain이 구현), FootstepSurfaceArea(바닥별 소리 영역)
│   ├── Player/     PlayerInputReader(입력 + 막기), PlayerMover, PlayerSkillCaster,
│   │               PlayerGunner, PlayerStats(SO), PlayerFirstPersonView(커서·몸 숨기기·상점 화면 모드), WeaponHolder, PlayerGunAudio(총소리·재장전·꺼내기·딸깍 소리),
│   │               ViewModelReloadMotion(총 모델에 붙는 재장전 모션) + ReloadMotionTimeline(재장전 진행도 → 자세 계산, 일반 C# 클래스),
│   │               PlayerDeployer(지뢰·포탑 들고 다니기·놓기), PlayerHitFeedback(적을 맞힌 소리 + 히트마커에 알림) + HitFeedbackSettings(SO)
│   ├── Combat/     SkillData(SO), SkillExecutor, GunData(SO), GunCatalog(SO), WeaponSlot(enum), TimedSound(재장전 소리 하나 = 소리 + 시점), HitscanShooter(static), HitscanTracer, HitZone(콜라이더의 부위 표시), HitConfirm(한 번의 공격이 맞혔는지·머리인지·죽였는지)
│   ├── Enemy/      EnemyStats(SO), EnemyBrain, EnemyAttacker, EnemyAttackMotion(공격 때 윗몸 숙이기), EnemyGunner(지금 Enemy_Grunt에선 꺼 둠), SightCone(static)
│   ├── Camera/     FirstPersonCameraFollow
│   ├── Stage/      WaveDirector(한 판 진행·준비 투표 받기), WaveSettings(SO, 좀비 종류별 마릿수 EnemySpawnGroup), ReadyVote(과반수 준비), EdgeSpawnPicker(static, 나올 자리), DefenseBase(지킬 집), StageOrder(static, 빌드 순서 상수). 폴더·네임스페이스 이름은 스테이지 시절 그대로 둠
│   ├── Economy/    Wallet(static, 이번 판 동전), CoinSettings(SO), Coin, CoinDropper(적에 붙음)
│   ├── Defense/    MineData(SO), LandMine, TurretData(SO), AutoTurret, ExplosionEffect(지뢰 폭발 연출)
│   ├── Shop/       ShopSettings(SO, 회복·수리·지뢰·포탑 가격), ShopItems(ShopItem과 상품 6종, ShopContext)
│   ├── Editor/     TestCheatsMenu(Allike → Test → Add 500 Coins, Play 중), WebBuildMenu(Allike → Build → WebGL), Mountain/(산 맵 생성기, Allike → Map → Rebuild Mountain) (에디터 전용, `Allike.EditorTools`)
│   └── UI/         AmmoHud, WaveHud(웨이브·준비 안내·알림), HealthHud, CoinHud, TitleMenu, BreakShopMenu, ShopItemRow, InventoryHud(지뢰·포탑 수), MessageHud(GameMessage 표시), CursorHintHud(CLICK TO PLAY), HitMarkerHud(조준점 둘레 X 히트마커) (조준점은 UI 프리팹의 항상 켜진 `Crosshair` 오브젝트)
├── Data/           SO 인스턴스(.asset) — Player/(PlayerStats·발소리·HitFeedbackSettings), Enemy/(Grunt·Runner·Brute, 발소리 FootstepData_* 포함), Skills/(스킬·총·GunCatalog), Economy/(CoinSettings), Stage/(WaveSettings), Defense/(MineData·TurretData), Shop/(ShopSettings)
├── Prefabs/        Player, Enemy_Grunt(일반 좀비) + 변형 Enemy_Runner(빠른)·Enemy_Brute(덩치), MainCamera, UI, WaveDirector, House(지킬 집, 아래 '지킬 집'), Coin(루트에 Coin, 자식 Visual = 콜라이더 없는 원기둥 0.3m 동전, 그림자 없음)
│                   Defense/: Mine(지뢰), Turret(기관총 포탑), Explosion(폭발 연출) — 모두 콜라이더 없음
│                   Forest/: 숲 프리팹 Tree_Pine·Tree_Broadleaf·Bush·Rock_Low·Rock_Tall·Log + Meshes/Mesh_Cone(침엽수 잎용 10각 원뿔, 밑면 반지름 1·높이 1)·Mesh_GableRoof(집 박공 지붕 삼각기둥, 1×1×1, 아랫면 = 천장)
│                   Player·Enemy_Grunt는 자식 `Tracer`(LineRenderer + HitscanTracer)에 예광선을 둔다 (Enemy_Grunt 것은 총과 함께 꺼 둠)
│                   Player는 자식 `Weapon`(기준점) > `Mount`(받침, 실행 중 총 모델이 여기 생김)
│                   Weapons/VM_SMG·VM_Shotgun·VM_Rifle·VM_Sniper·VM_Pistol: 1인칭 총 모델 (Weapon 레이어, 콜라이더·그림자 없음, 자식 `Muzzle` = 총구 끝). VM_Pistol은 재장전 모션용 `Magazine`(Body·BasePlate, 손잡이 안에 숨음)·`SlideAssembly`(Slide·Sight) + 루트 `ViewModelReloadMotion`. VM_Rifle은 `Magazine`(원래 있던 상자, M_GunMagazine)·`ChargingHandle`(받침틀 뒤쪽 위 AR식 T자 장전 손잡이, 6 × 1 × 2cm, M_GunMagazine) + 루트 `ViewModelReloadMotion`
│                   Enemy_Grunt·Player 몸은 루트에 메시·콜라이더 없이 자식 Head(구)·Body(상자)·Leg_L/R(상자), 각각 HitZone. 적만 판정 없는 Eye_L/R
│                   Enemy_Grunt는 Head·Body·Eye_L/R·Arm_L/R(앞으로 뻗은 팔, 판정 없음)가 허리 축 `UpperBody`(루트 -0.15 = 바닥 0.85m, 다리 꼭대기) 아래에 있다 (공격 모션용)
│                   Mountain/: 산 맵 식물·바위 (Rebuild Mountain이 만듦)
├── Scenes/         Title(빌드 0번), Forest(빌드 1번, 숲 맵. `Forest/NavMesh-Level.asset`), Mountain(산 맵, 빌드엔 아직 없음. `Mountain/` = 지형·NavMesh·길 뿌리 메시)
├── Textures/Mountain/   산 맵 무늬 PNG (Rebuild Mountain이 만듦, 직접 고치면 덮어씀)
├── Settings/       URP 설정 (PC_RPAsset·PC_Renderer = 에디터·맥: SSAO 끔, 그림자 2단계 30m / Mobile_RPAsset = 웹)
├── WebGLTemplates/ FullWindow (웹 빌드 페이지)
├── Input/          InputSystem_Actions.inputactions
├── Audio/          팩에서 잘라 만든 효과음: SFX_DryFire_Pistol(0.10초, `hgn_reload_01_slideLock`의 0.138~0.235초) · SFX_DryFire_Rifle(0.055초, `hgn_reload_05_charge`의 0.170~0.225초). 스테레오, PCM
│                   Footsteps/: Kenney "Impact Sounds"(CC0, kenney.nl)에서 고른 발소리 footstep_grass_000~004(0.6~0.8초) · footstep_wood_000~004(0.25초) + 라이선스 txt. 모노 · Vorbis 70% · 불러올 때 풀어 둠
│                   HitConfirm/: 같은 Kenney 팩의 맞힌 소리 impactGeneric_light(몸통, 0.14초) · impactMetal_light(머리, 0.24~0.35초) · impactPunch_heavy(처치, 0.45~0.65초) 각 5개. 설정은 발소리와 같음 (라이선스 txt는 Footsteps/에)
├── FreeWeaponSFX_v1.1/   Asset Store 무료 팩 "Free Weapon Sound Effects"(SoundLab1, Standard Asset Store EULA) 그대로. AssaultRifle·Handgun·Shotgun·GrenadeLauncher 폴더마다 Gunshots(총소리 3 + 꼬리 2)·Reload·Foley(꺼내기·조준). 스테레오 44.1kHz. 직접 고치지 말고 쓸 파일의 가져오기 설정만 바꿈
├── Materials/      구분용 단색 머티리얼 (M_Tracer·M_TracerEnemy·M_EnemyEye·M_MineLight는 URP Unlit, M_Explosion은 Unlit 투명, 적 예광선은 붉은색, 적 눈은 노랑, M_Gun은 어두운 회색 Lit, M_GunWood 나무, M_Coin은 금색 Lit + 발광. 숲: M_Grass·M_Dirt·M_Bark·M_PineNeedles·M_Leaves·M_Bush·M_Rock, 집: M_HouseWall·M_HouseRoof·M_HouseFloor, 좀비: M_ZombieSkin·M_ZombieShirt·M_ZombiePants·M_RunnerShirt·M_BruteShirt·M_BruteSkin, 설치물: M_MineBody·M_TurretMetal, 총 탄창·소총 장전 손잡이: M_GunMagazine(M_Gun보다 밝은 회색 = 포탑 금속 색), 모두 Lit 거의 무광)
├── TextMesh Pro/   TMP Essentials (자동 생성, 직접 편집 금지)
├── Editor/TemporaryGeneratedScripts/   임시 에디터 스크립트 전용
└── Plugins/        MCP 플러그인
```
- 네임스페이스는 Scripts 하위 폴더와 1:1 대응: `Allike.Core`, `Allike.Player`, `Allike.Combat`, `Allike.Enemy`, `Allike.CameraSystem`, `Allike.Stage`, `Allike.UI` (`Allike.Camera`는 `UnityEngine.Camera`와 충돌하므로 사용 금지)
  - 동전·지갑은 `Scripts/Economy/` + `Allike.Economy`. Economy는 Core·Combat만 참조하고, Stage·UI·Shop이 Economy를 참조한다
  - 지뢰·포탑은 `Allike.Defense` (Core·Combat만 참조, Player가 참조). 상점 상품 규칙은 `Allike.Shop` (Core·Combat·Economy·Player 참조, UI가 참조)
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
- 데미지는 `IDamageable.TakeDamage(DamageInfo)`로만 전달. `DamageInfo` = 데미지량 + 맞은 부위(`BodyPart`) + 총/근접/폭발(`DamageKind`) + 감속(`Slow`·`SlowDuration`, 총만 실음). 둘 다 Core에 있음 (Core가 Combat을 참조하지 않게). `Health`는 HP 보관 + `OnDamaged`/`OnDied` 이벤트만 발행하고 사망 처리는 구독자가 결정
  - `Health.LastHit`에 마지막으로 들어간 공격이 남는다. `OnDied`를 받는 시점엔 막타라서 처치 보상(머리 2 / 그 외 1)을 여기서 읽는다. 근접(`SkillExecutor`)은 부위를 가리지 않아 몸통 + `Melee`로 넘긴다
  - 적이 죽으면 콘솔에 `막타: Head / Body / Legs / Melee`만 찍힌다 (`DamageInfo.HitLabel`, 데미지 숫자는 띄우지 않기로 함 — 2026-12-03 사용자 요청)
- UI는 폴링하지 않고 이벤트 구독으로 갱신 (`OnAmmoChanged`, `Health.OnDamaged` 등). 초기 표시는 `Awake` 순서가 보장되지 않으므로 `Start`에서 맞춤
- 자원을 소모하는 메서드는 호출자를 믿지 말고 스스로 검사 (예: `PlayerGunner.Fire`의 탄약 가드. 동전 쓰기도 같은 원칙)

## 공격
- **범위 근접**: 시전자 주변 원형 히트 (`Physics.OverlapSphere`). `SkillData` + `SkillExecutor`. 플레이어 근접(할퀴기)과 몬스터 공격이 같은 코드를 공유. 콜라이더가 여러 개여도 대상당 한 번만 때리고, 버퍼는 대상 수 × 4로 잡음
  - **벽 너머는 안 맞는다** (커밋 38): `SkillData.obstacleMask`(두 스킬 모두 Default)가 시전 중심 → 맞은 콜라이더 중심 사이를 막으면(`Physics.Linecast`) 그 콜라이더는 건너뜀. 같은 대상의 다른 부위가 보이면 그쪽으로 맞음. 집 창문으로는 닿고 막힌 벽으로는 안 닿음
- **히트스캔 사격**: 3D 레이캐스트. 플레이어는 눈(`PlayerMover.EyePosition`)에서 시선 방향(고개 위아래·반동 포함 = 화면 중앙)으로, 몬스터는 몸 중심 높이 총구(`HitscanShooter.MuzzlePosition`)에서 수평으로 쏜다. `GunData` + `HitscanShooter`(퍼짐·판정·예광선)를 플레이어(`PlayerGunner`)와 몬스터(`EnemyGunner`)가 공유. 벽·장애물에 막히고 `HitscanTracer`가 예광선을 보여줌
  - **사거리 제한 없음** (2026-12-09 사용자 결정): 판정 레이 길이가 무한(`HitscanShooter.MaxShotDistance`)이라 탄은 벽·적·플레이어 등 무언가에 닿을 때까지 날아간다. 아무것도 안 맞으면(하늘) 예광선만 200m(`MissTracerLength`)까지 그린다. 씬 뷰 기즈모 선은 20m(`PlayerGunner.GizmoRayLength`)
- **부위별 데미지**: 적은 머리·몸통·다리 콜라이더가 따로 있고 각각 `HitZone`이 부위를 표시. `HitscanShooter`가 맞은 콜라이더의 부위로 `GunData.GetDamage`(머리 `headDamage` / 몸통 `damage` / 다리 `legDamage`)를 고름. `HitZone`이 없는 콜라이더는 몸통. Health는 루트에 있고 `GetComponentInParent`로 찾음
- **자동 연사**: `GunData.IsAutomatic`이면 누르는 동안 연사. 연사 속도가 프레임 경계에 깎이지 않게 쿨다운 넘친 시간(최대 1프레임)을 다음 발로 넘김 (실측 9.69발/초, 넘기지 않으면 8.6)
- **연사 퍼짐**: `PlayerGunner`가 이번 연사 발수(`shotsInSpray`)를 세고 `GunData.GetSprayExtraAngle`이 추가 퍼짐을 정함. 소총은 1~3발 첫 발 정확도(0.25°), 4발째부터 +0.4°씩, 최대 +2.5°. 이동 퍼짐에 더해진다. 마지막 발 뒤 '발사 간격 × 1.5'(0.15초)가 지나면 회복 시작, 최대에서 0.4초 만에 0
- **반동**: `GunData.recoilPattern`(연사 n번째 발 직후 시선이 튀는 양, x = 오른쪽 / y = 위)대로 매번 같은 모양으로 튄다. `PlayerGunner`가 쏠 때마다 `PlayerMover.AddRecoil` → 마우스 시선과 따로 `recoilOffset`에 쌓이고 `LookRotation`에 더해져 화면과 다음 탄이 같이 올라감 → 마우스를 내려 잡는 연습. 한 프레임에 튀지 않고 부드럽게 실린다 (아래 '반동 부드러움'). 놓으면 연사 퍼짐과 같은 때부터 `recoilRecoverySpeed`로 반동만 0으로 돌아옴 (잡느라 내린 마우스는 그대로). 패턴 인덱스는 `shotsInSpray`라 짧게 끊어 쏘면 앞쪽으로 돌아감
  - **반동 부드러움** (사용자 피드백 "화면이 순간이동하듯 튐"): `PlayerMover`가 반동을 목표(`recoilTarget`, 쏠 때 바로 더하고 회복 때 0으로 줄임)와 실제 시선(`recoilOffset`)으로 나누고, 실제 시선이 `Vector2.SmoothDamp`(임계 감쇠, 넘치지 않음)로 목표를 따라간다. 화면·탄 방향·총 모델 기준점 모두 실제 시선을 쓴다. 부드러움은 `GunData.recoilSmoothTime`(소총·권총 0.05초 → 약 50ms에 60%, 100ms에 90%; 0이면 예전처럼 한 프레임에 튐)을 `PlayerGunner`가 총을 들 때 `SetRecoilSmoothTime`으로 넘긴다. 연사 중엔 스프링 속도가 이어져 계단 없이 쭉 올라가고, 다음 발을 쏠 때 남은 차이는 0.1~0.15°라 패턴·총 상승량(소총 약 6.2°)은 그대로
  - **반동 바로 회복** (`GunData.recoilRecoversRightAway`, 2026-12-13 사용자 요청 "올라갔다가 바로 아래로 천천히"): 켠 총(산탄총·저격총)은 연사 퍼짐 회복을 기다리지 않고 쏜 뒤 `recoilSmoothTime × 2`(약 0.12초, 반동이 90% 실린 때)부터 `recoilRecoverySpeed`로 내려온다 (`PlayerGunner.TickSprayRecovery`). 끈 총(연사 총·권총)은 예전대로 마지막 발 뒤 발사 간격 × 1.5부터. 전엔 산탄 1.35초 · 저격 1.95초 동안 떠 있었음. `recoilRecoverySpeed`는 초가 아니라 **도/초** → 다 내려오는 시간 = 위로 튄 양 ÷ 속도 (사용자가 초로 착각한 적 있음)
  - 소총 패턴(근사, 원작 수치 미공개 — "처음 몇 발은 위로, 이후 좌우(왼쪽 먼저)"에 맞춤): 1발 정확 → 2~9발 위로 누적 약 6° → 10~17발 왼쪽으로 서서히 -3.5°까지 → 18~25발 오른쪽으로 +1.0°까지. 좌우는 한 방향 8발(약 0.8초)씩 가속했다 감속하며 넘어감 (사용자 피드백으로 폭 1.5배, 전환 느리게 조정한 값)
- **총에 맞은 좀비 감속** (발로란트 태깅, 2026-12-13 사용자 요청 "발로란트 수치와 똑같이"): `GunData.tagSlow`·`tagDuration`(+ 산탄총 먼 거리 `farTagDistance`·`farTagSlow`)을 `HitscanShooter`가 `DamageInfo.Slow`·`SlowDuration`에 실어 보내고, `EnemyBrain`이 `Health.LastHit`에서 읽어 `MovementSlow`에 건다. 맞은 순간 최고 속도와 지금 속도를 바로 깎고(`agent.velocity`도 잘라야 함 — 안 자르면 가속도만큼 천천히 느려짐), 지속 시간 동안 `SmoothStep` 곡선으로 원래 속도로 돌아온다. 여러 발이 쌓이지 않고 지금 남은 감속 이상이면 처음부터 다시 걸림 → 연사로 맞히는 동안은 계속 느림
  - 수치 (공식 패치 노트): 모든 총 **72.5%** (패치 3.0, 2021) / 산탄총 **10m 밖은 30%, 0.5초 동안 부드럽게 회복** (패치 1.07) / 포탑 **50%** (킬조이 포탑, 패치 11.08). 일반 총의 지속 시간·감속이 꽉 차기까지 걸리는 시간은 **공개되지 않아** 산탄총 값과 같은 0.5초 · 즉시로 근사. 벽 너머 맞힌 탄 25%(패치 1.02, 3자 글에만 있음)는 우리 탄이 벽을 못 뚫어서 해당 없음
  - 좀비 3종 모두 같은 비율 (덩치도). Play 실측: 일반 좀비 4.0m/s → 소총 1.10 · 산탄 12m 2.80 · 포탑 2.00, 0.5초 뒤 4.0. 플레이어는 좀비가 총을 안 쏴서 해당 없음. 근접·지뢰 폭발은 감속 없음
- **이동 중 탄 퍼짐** (발로란트식 3단계): 속도 비율(`PlayerMover`/`EnemyBrain.NormalizedSpeed`, 달리기 최고 속도 기준)로 `GunData.GetSpreadAngle`이 구간을 고르고, 그 각도를 반지름으로 하는 원뿔 안에서 무작위로 틀어짐 (`Random.insideUnitCircle`). 27.5% 이하 = 정지 퍼짐, 65% 이하 = 걷기 퍼짐, 그 위 = 달리기 퍼짐
  - 쏘는 쪽이 퍼짐 각도를 구해 `HitscanShooter.Fire`에 넘긴다. 몬스터는 `GetSpreadAngle(속도)`, 플레이어는 `GetSpreadAngle(속도, 공중인지, 착지 뒤 시간)`
- **점프 퍼짐** (플레이어만): 공중이면 `GunData.airborneSpreadAngle`(소총 15° · 권총 5°, 발로란트 수치 미공개라 근사 — 소총은 달리기 퍼짐과 같게), 착지하고 `landingSpreadDuration`(0.225초) 동안은 `landingSpreadAngle`(소총 7° = 발로란트 패치 1.09 값, 권총 3° 근사). 둘 다 이동 퍼짐과 비교해 큰 쪽. 연사 퍼짐은 그 위에 더해짐
- **몬스터 사격** (지금 꺼 둠 — 아래 '몬스터 AI'. 다시 켤 때 참고): 플레이어가 `EnemyStats.FireRange`(12m) 안이고 퍼짐 없이 쏜 레이가 플레이어에 닿을 때만 쏜다. 탄 5발뿐(재장전 없음), 연사 퍼짐 없음, 교전 첫 발은 쿨다운의 50~100% 무작위 지연(일제 사격 방지). 탄이 남았으면 `ShootRange`(10m)에서 멈춰 쏘고, 다 쓰면 근접

## 총소리 (커밋 40, 2026-12-12 사용자 요청)
- 소리는 Asset Store 무료 팩 `Assets/FreeWeaponSFX_v1.1` (처음엔 파이썬 합성음이었는데 사용자가 실제 총소리를 원해서 바꿈). 소총 = `AssaultRifle/Gunshots`, 권총 = `Handgun/Gunshots`
- `GunData`의 '소리' 칸: `fireSounds`(여러 개, 쏠 때마다 무작위 · 같은 소리 연달아 안 냄) · `fireVolume` · `fireTailSounds`(먼 울림, 여러 개) · `fireTailVolume` · `firePitchVariation`(발마다 음높이 ±비율, 총소리·꼬리 같은 값). 소총·권총 모두 총소리 3 + 꼬리 2, 크기 소총 0.7 · 권총 0.65 · 꼬리 0.8, 음높이 ±3%. 적 권총은 비워 둠 (지금 안 씀)
- `PlayerGunAudio`(Player)가 `PlayerGunner.OnFired`마다 2D로(방향 없이) 낸다
  - 총소리: AudioSource 8칸을 실행 중에 만들어 돌려 쓴다 (한 AudioSource의 PlayOneShot은 음높이를 바꾸면 울리고 있는 앞 발까지 같이 바뀌어서). 총소리 파일은 1.5초(권총 1.0초)지만 실제로 들리는 건 약 0.4초(권총 0.2초)라 8칸이면 연사에도 끊기는 소리 없음. 우선순위 32
  - 꼬리: 칸 하나로 쏠 때마다 처음부터 다시 튼다 → 연사 중엔 쌓이지 않고 마지막 발 뒤에 3~4초 울린다. 우선순위 64
- 가져오기 설정: 쓰는 총소리 6개는 PCM, 꼬리 4개는 Vorbis 70%, 둘 다 불러올 때 풀어 둠(Decompress On Load). 스테레오 그대로
- **재장전 소리** (커밋 40.5): `GunData.reloadSounds`(`TimedSound` 목록 = 소리 + 재장전 시간의 몇 % 지점인지, 시점 순서대로) · `reloadVolume`(0.6). `PlayerGunner.OnReloadStarted`에 시작해 `PlayerGunAudio.Update`가 지난 지점의 소리를 낸다 (칸 2개 번갈아). `OnReloadEnded(true)`면 못 낸 소리를 마저 내고, `false`(총 교체·탄약 보충·사망으로 취소 — `PlayerGunner.CancelReload`)면 남은 소리를 버리고 울리던 소리를 끊는다
  - 소총(2.5초): 탄창 빼기 6% (0.15초) → 새 탄창 꺼내기 34% (0.85초) → 넣기 56% (1.40초) → 장전 손잡이 80% (2.00초)
  - 권총(1.75초): 탄창 빼기 5% (0.09초) → 꺼내기 32% (0.56초) → 넣기 56% (0.98초) → 슬라이드 72% (1.26초, 가장 큰 소리는 1.66초). 팩의 `hgn_reload_01_slideLock`은 안 씀
  - 탄이 남은 채 재장전해도 같은 소리 (장전 소리 포함). 소리 파일 8개는 Vorbis 70% · 불러올 때 풀어 둠
  - 권총·소총은 1인칭 재장전 모션이 이 소리들의 실제 소리 나는 순간에 맞춰져 있다 (아래 '재장전 모션')
- **꺼내기 소리** (커밋 40.6): `GunData.equipSounds`(여러 개, 무작위, 같은 총에서 같은 소리 연달아 안 냄 — 총별로 지난번 것을 기억) · `equipVolume`(1.0, 팩의 꺼내기 소리가 원래 작음: 소총 약 -27dB · 권총 약 -18dB). `PlayerGunner.OnWeaponChanged`(1·2번으로 바꿔 들 때)에 칸 하나로 낸다. 빨리 연달아 바꾸면 앞 소리는 끊김. 판 시작 때 처음 든 총은 소리 없음 (모델도 올라오는 동작 없이 바로 보임). 소총 `AssaultRifle/Foley/..._equip_01·02`, 권총 `Handgun/Foley/..._equip_01·02`
- **빈 탄창 딸깍** (커밋 40.7): 팩에 따로 없어서 권총 소리 중 홀로 떨어진 딸깍 하나씩을 잘라 `Assets/Audio`에 만듦 (권총용·소총용 각 1). `GunData.dryFireSound` · `dryFireVolume`(0.8)
  - `PlayerGunner.HandleTrigger(쏘고 싶음, 이번 프레임에 눌렀음)`에서 탄창이 비었으면 `HandleEmptyTrigger` → `OnDryFire` 발행 + 알아서 재장전 시작 (예비 탄이 없으면 딸깍만)
  - 방아쇠를 **한 번 당길 때 한 번만** (`dryFireLatched`, 놓으면 풀림): 자동 소총을 누르고 있어도 한 번, 권총은 누를 때마다. 재장전 중엔 안 남
  - 누른 채 탄이 떨어지면 다음 발이 나갈 때(발사 간격이 끝난 뒤) 딸깍 → 마지막 총소리에 묻히지 않음. 새로 누른 거면 간격과 상관없이 바로
- 팩에 조준(Foley aim) 소리와 산탄총·유탄 소리도 있음 (아직 안 씀)
- 리스너는 MainCamera 프리팹의 AudioListener. 에디터 Game 창의 Mute Audio가 켜져 있으면 안 들림

## 발자국 소리 (커밋 41.7, 2026-12-17 사용자 요청)
- 소리는 Kenney "Impact Sounds"(CC0, 출처 표기 필요 없음)의 풀·나무 발소리 각 5개 (`Assets/Audio/Footsteps`). Asset Store 내 팩엔 발소리가 없어서 받음. 팩의 다른 바닥(카펫·콘크리트·눈)은 안 가져옴
- `FootstepEmitter`(Player·Enemy_Grunt 루트, 변형 2종은 설정만 덮어씀)가 같은 오브젝트의 `IFootstepMotion`(`PlayerMover`·`EnemyBrain`)에서 땅 위인지·수평 속력·속도 비율을 읽는다. 걸음 시점은 `FootstepCadence`: **움직인 거리가 보폭만큼 쌓일 때마다 한 걸음** → 빠를수록 자주, 멈추면 조용. 멈췄다 다시 움직이면 반 보폭 만에 첫 소리
  - 소리는 발 높이(루트 -0.9m)에 실행 중 만드는 자식 `Footsteps`의 AudioSource 2개를 번갈아 씀. 걸음마다 무작위 소리(같은 것 연달아 안 냄) · 크기 ±15% · 음높이 ±6%
  - **걷기(Shift)는 조용** (사용자 결정, 발로란트처럼): 속도 비율이 `FootstepData.minNormalizedSpeed`(플레이어 0.75) 미만이면 소리 없음. 걷기 = 최고 속도의 약 61%
  - **착지 소리**(플레이어만): 공중에서 땅에 닿는 순간 풀 소리를 음높이 0.85배 · 크기 0.55로 한 번
  - **집 안은 나무 바닥 소리**: House 프리팹의 `WoodFloorSteps`(`FootstepSurfaceArea`, 콜라이더 없는 상자 판정 7.5 × 2.4 × 7.5m, 바닥 위 1.2m가 가운데)에 발이 들어 있으면 나무 소리. 나무 파일이 풀보다 약 9dB 커서 `volumeScale` 0.45. 좀비도 집 안에 들어오면 나무 소리
  - 플레이어는 2D(방향 없이), 좀비는 3D(위치에서 들림, 로그 감쇠 · 1.5m(덩치 2.5m)까지 최대 크기 · 30m까지 작아짐). 우선순위는 총소리(32·64)보다 뒤 (플레이어 96, 좀비 150~160)
  - 종류별 값은 `Data/Player/FootstepData_Player` · `Data/Enemy/FootstepData_Grunt·Runner·Brute` (아래 '현재 튜닝값')
- Play 실측: 플레이어 권총 달리기(5.7m/s) 0.33초마다 한 걸음, Shift 걷기는 소리 없음, 점프 착지 순간 한 번 / 일반 좀비 4.0m/s → 0.33초 · 빠른 좀비 5.7m/s → 0.26초 · 덩치 2.7m/s → 0.57초마다

## 맞힌 손맛: 히트마커·맞힌 소리 (커밋 41.8, 2026-12-19 사용자 요청)
- **내 총·근접(V)이 살아 있는 좀비를 맞히면** 조준점 둘레에 X가 잠깐 뜨고 소리가 난다. 포탑·지뢰가 맞힌 것, 허공·벽·이미 죽은 좀비는 안 뜸
  - 몸통·다리·근접 = 흰 X + 짧은 "톡"(`impactGeneric_light`) / 머리 = 빨간 X + 높은 금속 "팅"(`impactMetal_light`) / 그 공격에 죽음 = 빨간 X(1.35배, 조금 오래) + 몸통·머리 소리 위에 묵직한 "퍽"(`impactPunch_heavy`)을 겹침
  - 산탄총은 탄알 12개를 합쳐 **한 발에 한 번** (하나라도 머리면 머리, 하나라도 죽였으면 처치). 근접은 여럿을 때려도 한 번
- 흐름: `HitscanShooter.Fire`·`SkillExecutor.Execute(…, out HitConfirm)`가 맞힌 결과(`HitConfirm` = 맞힘·머리·처치)를 돌려줌 → `PlayerGunner`·`PlayerSkillCaster`의 `OnHitConfirmed` → Player의 `PlayerHitFeedback`이 소리를 내고 자기 `OnHitConfirmed`로 다시 알림 → UI 프리팹 `HitMarker`의 `HitMarkerHud`가 X를 띄움 (플레이어는 태그로 찾음)
  - 소리는 2D, AudioSource 4칸을 돌려 씀 (우선순위 48 = 총소리 뒤, 발소리 앞), 음높이 ±5%. 같은 소리 연달아 안 냄 (`AudioClipPicker`, 총소리·발소리도 같이 씀)
  - X 표시: `HitMarker`(조준점 `Crosshair` 바로 뒤 형제 → 위에 그려짐, CanvasGroup으로 투명도) > `Line_NE·NW·SW·SE`(14 × 3px 막대, 가운데에서 대각선 12~26px = 조준점 +자 팔 7~17px 바깥으로 삐져나옴). 처음 1.4배로 튀었다가 0.06초에 제 크기, 표시 시간의 뒤 절반 동안 옅어짐. 시간은 `unscaledDeltaTime`
  - 머리도 처치와 같은 빨강 (2026-12-19 사용자 결정 — 처음엔 노랑이었는데 주황으로 보여서). 처치는 크기·시간으로 구분
  - 강한 표시(처치 > 머리 > 몸통)가 떠 있는 동안 약한 표시는 색·시간을 덮지 않고 다시 튀기만 한다 (연사로 처치 직후 다음 좀비를 맞혀도 빨강이 바로 하얘지지 않게)
  - 값(소리·크기·색·시간)은 `Data/Player/HitFeedbackSettings` (아래 '현재 튜닝값')
- Play 확인: 권총 몸통 → 흰 X + 톡, 머리 → 빨간 X(1배) + 팅, 머리로 처치 → 빨간 X 1.35배 + 팅·퍽, 하늘 → 없음 / 산탄 한 발에 탄알 9개 맞고 처치 → 알림 1번 / 근접 → 흰 X 1번 / 처치 0.1초 뒤 몸통 → 빨강 유지

## 몸 치수 (사람 비율 근사, 루트 = 바닥 +1m)
- 적·플레이어 같음: 키 1.83m, 다리 0~0.85m(두 다리 각 0.18×0.22), 몸통 0.85~1.53m(폭 0.5 × 두께 0.3), 머리 지름 0.3m(중심 1.68m)
- 눈높이(기준점 +0.7m = 바닥 약 1.75m)라 수평 조준이 곧 적 머리 높이
- 적 머리 정면에 노란 Unlit 눈 2개(판정·그림자 없음)로 보는 방향 표시. 플레이어는 눈 없음
- 플레이어 몸에도 부위별 `HitZone`이 있지만 몬스터 공격은 부위를 가리지 않아 지금은 차이 없음
- **이동 반지름 0.3**: NavMesh 굽기용 에이전트 타입 Humanoid(`ProjectSettings/NavMeshAreas.asset`)와 Player·Enemy_Grunt의 NavMeshAgent 반지름이 모두 0.3. 벽에서 0.3~0.4m까지 붙고, 플레이어 몸 막기 SphereCast도 이 반지름이라 적과 중심 0.5m까지 붙음. 굽기 높이·경사는 2m, 45°

## 몬스터 AI
- **좀비 3종** (커밋 41). 모두 같은 `EnemyBrain`이고 스탯·공격·겉모습만 다르다. `Enemy_Runner`·`Enemy_Brute`는 `Enemy_Grunt`의 프리팹 변형 (스탯·스킬·동전 배수·셔츠/피부 머티리얼·크기만 덮어씀)
  - 일반 `Enemy_Grunt`: HP 150, 4.0m/s, `Skill_EnemyClaw` 8 데미지 / 1.2초. 초록 피부·회청색 셔츠·갈색 바지, 앞으로 뻗은 팔(판정 없음), 노란 눈
  - 빠른 `Enemy_Runner`: HP 80, 6.2m/s (소총 들고 달리기 5.4보다 빠름), 플레이어 알아채는 거리 8m, `Skill_RunnerClaw` 6 / 0.8초. 붉은 셔츠, 0.95배
  - 덩치 `Enemy_Brute`: HP 800, 2.8m/s, 근접 정지 2.6m, `Skill_BruteSmash` 25 / 1.8초 (집도 같은 값으로 깎음), 동전 ×5. 1.4배 크기 (키 약 2.56m). **NavMeshAgent의 baseOffset·반지름도 루트 크기를 따라가서** 발이 땅에 정확히 닿는다 (Play 확인)
- **좀비는 집을 노린다** (커밋 38, 2026-12-12 사용자 결정 "집으로 가되 가까운 나는 공격"): `WaveDirector`가 좀비를 만들 때 `EnemyBrain.SetBaseTarget(집 Health, 두드리는 자리, 집 가운데)`를 부른다
  - 평소: `MoveToBase`(자리로 걸어감) → 자리에서 1.2m 안이면 `AttackBase`(멈춰서 집을 보고 `EnemyAttacker`가 1.2초마다 집 Health를 8씩 직접 깎음, 콜라이더 판정 없음). 1.8m 넘게 밀리면 다시 걸어감
  - 플레이어로 돌아서기: 플레이어가 `EnemyStats.playerAggroRange`(6m, 수평) 안이고 **벽에 가리지 않으면**(`SightCone` 360°) `Chase` → `Attack`. 한번 쫓으면 8m(6 + 2) 넘게 멀어져야 집으로 돌아감 (그동안은 벽에 가려져도 쫓음 → 창문으로 본 집 안 플레이어에겐 문으로 돌아 들어온다)
  - → 막힌 벽 앞의 좀비는 집 안 플레이어를 못 봐서 계속 벽을 두드린다. 집 안에만 숨어 있으면 집이 깎이므로 창문·문으로 쏘거나 나가서 처리해야 함
  - 근접 `Attack` 시작·유지에도 벽에 가리지 않아야 한다 (`HasMeleeLineOfSight`). 막혀 있으면 멈추지 않고 경로대로 계속 걸어감
  - 집이 없는 씬이면(`DefenseBase` 없음) 예전처럼 플레이어만 쫓는다
- **지금 몬스터는 근접만 한다** (2026-12-09 사용자 결정): `Enemy_Grunt` 프리팹의 `EnemyGunner` 컴포넌트와 자식 `Tracer`를 **꺼 두었다** (지우지 않음 — 나중에 총 쏘는 적 종류를 만들면 다시 켜면 된다). `EnemyBrain.IsRangedMode`가 false라 `AttackRange`(2m)까지 붙어 `EnemyAttacker`로 할퀸다 (`Skill_EnemyClaw` 8 데미지 · 반경 2.2m · 1.2초)
- **공격 모션** (커밋 39, 사용자 요청 "간단하게"): `EnemyAttacker`가 휘두를 때마다(플레이어 할퀴기·집 두드리기, 빗나가도) `OnAttacked`를 발행하고, `EnemyAttackMotion`이 `UpperBody`를 허리 축으로 앞으로 35° 숙이고 0.12m 내민다. 0.08초에 확 숙이고(감속) 0.06초 멈췄다가 0.3초에 부드럽게 선다 (합 0.44초 < 공격 간격 1.2초). 데미지는 휘두르는 순간 이미 들어가고 모션은 그때 시작 (예고 동작 없음, 타이밍 그대로). 머리·몸통 콜라이더도 같이 움직여 숙인 동안 머리 판정이 앞으로 약 0.5m 나온다. 값은 Enemy_Grunt 프리팹 EnemyAttackMotion Inspector
- **몬스터는 씬에 배치하지 않고 웨이브로만 나온다** (`WaveDirector`가 `WaveSettings.spawnGroups`의 프리팹을 Instantiate). 나오자마자 `EnemyBrain.Alert()`로 맞았을 때와 같은 경계 상태가 된다 (맞아도 같은 상태가 됨)
- `EnemyBrain` 단일 상태 머신: Patrol / MoveToBase → AttackBase / Chase → Attack / Dead
- 스테이지 시절 코드가 남아 있지만 웨이브 적은 쓰지 않는 것: 순찰(Patrol, 배치 자리 둘레 6m를 2초마다 방향 바꿔 걷기), 부채꼴 시야 발견(`SightCone` 20m · 135°), 추적 포기 25m, 각 지키기(`EnemyBrain.holdsAngle`). 자세한 동작은 git 기록의 옛 CLAUDE.md 참고

## 플레이어 (1인칭)
- 몸의 회전은 `PlayerMover`만 건드린다 (마우스 좌우). `PlayerGunner`는 발사 방향만 계산
- `PlayerMover`는 마우스 이동량 × `PlayerStats.FirstPersonLookSensitivity`(0.12°/px)로 좌우는 몸을, 위아래는 고개(`lookPitch`, ±85°)를 돌린다. 몸은 기울이지 않고 `LookRotation`/`LookDirection`/`EyePosition`으로만 알린다. WASD는 몸 기준
- **이동은 발로란트 근사**: 가속과 감속을 나눈다. 입력 방향 성분만 `Acceleration`으로 올리고, 옆·뒤로 남은 관성과 키를 뗐을 때는 `Deceleration`으로 죽인다 (`PlayerMover.StepVelocity`)
  - 맞춘 것: 달리다 서기 0.167초(측정 0.17), 정확해지기 0.117초(0.10~0.11), 걷기 = 달리기의 약 61%. 출처는 개발자 측정값을 인용한 3자 글이라 원문 미확인
  - 정한 것(수치 미공개): 달리기 6.75m/s, 출발 0→최고 0.1초, 좌↔우 완전 전환 0.27초. 이 값들은 **빈손 기준**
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
  - **비탈 점프** (커밋 43): Terrain이 있는 맵에선 공중에서도 '땅 높이'가 발밑 지형을 따라 바뀐다 (`TrackTerrainBelow`). 전엔 뛴 자리 높이로 착지해서 비탈에 묻히거나 떠 있었다. 걸을 수 있는 비탈(45° 이하)은 공중 충돌에서 무시하고 더 가파르면 벽 (`CastAirBody`). 숲(평평, Terrain 없음)의 통나무 넘기는 그대로 (Play 확인)
  - **공중에선 마찰이 없다**: 키를 떼도 뛴 순간 속도가 그대로 이어지고(달리다 뛰면 5.4m/s로 약 3.7m), 반대 키로도 바로 서지 못한다 (카운터 스트레이핑은 땅에서만). 입력 방향 성분만 `PlayerStats.airAcceleration`(5m/s², 발로란트 수치 미공개라 근사)로 올린다 → 제자리 점프 + W면 착지 때 3.3m/s, 달리다 공중에서 D면 약 33° 꺾임. 속력은 '뛸 때 속력'과 '지금 최고 속도' 중 큰 값을 넘지 않아 공중 좌우 흔들기로 빨라지지 않음 (`PlayerMover.StepAirVelocity`)
  - 착지하면 다시 땅 마찰(감속 42)이 걸린다. 착지 속도 감소 같은 벌칙은 없음
  - 공중에서 죽으면 가장 가까운 NavMesh 자리로 내려놓는다
  - 몬스터 추적은 점프 중에도 끊기지 않음 (공중 플레이어로 SetDestination해도 길이 잡힘, Play 확인). `EdgeSpawnPicker`는 플레이어 위치에서 NavMesh를 3m 안에서 찾는다 (점프 중에도 등장 자리 검사가 실패하지 않게)
- **총 무게에 따른 이동 속도** (빈손 100% / 소총 80%(발로란트 근사) / 권총 85%(사용자 결정)): `GunData.moveSpeedMultiplier`를 `PlayerGunner`가 총을 들 때 `PlayerMover.SetSpeedMultiplier`로 넘기고, 달리기·걷기 최고 속도에 둘 다 곱한다. 이동 코드는 총을 모르고 배율만 안다. 소총이면 달리기 5.40 · 걷기 3.28m/s (실측)
  - 탄 퍼짐 구간(`NormalizedSpeed`)은 지금 든 총의 최고 속도 기준이라 소총으로 끝까지 달리면 달리기 퍼짐, 걸으면 0.61로 걷기 퍼짐 — 구간은 그대로
  - 가속·감속(67.5 · 42m/s²)은 그대로라 소총은 출발 0.08초 · 정지 0.13초로 빈손보다 조금 빨리 서고 출발한다 (발로란트 수치 미공개라 두었음)
- `PlayerFirstPersonView`(Player)가 커서 잠금과 몸 숨기기(`ShadowsOnly`, 그림자는 남김)를 한다. 숨기는 몸은 `bodyRenderers`의 네 부위 (루트엔 렌더러 없음). 예광선이 Player 레이어라 카메라 cullingMask로 숨기지 않음
- `FirstPersonCameraFollow`(MainCamera)가 `EyePosition`·`LookRotation`에 붙는다. FOV 75°·근평면 0.1m는 MainCamera 프리팹의 Camera에 직접 들어 있음
- 카메라와 `PlayerGunner`가 같은 눈 위치·시선을 읽으므로 화면 중앙 = 탄 방향. UI 프리팹의 `Crosshair`가 항상 중앙 조준점 표시. 판정은 눈, 예광선은 손에 든 총의 `Muzzle`에서 그린다 (`PlayerGunner.muzzle`)
- **들고 있는 총**: `WeaponHolder`(Player)가 LateUpdate마다 `Weapon` 기준점을 눈 위치·`LookRotation`(고개·반동 포함)에 맞춘다. 총은 눈 기준 (0.15, -0.19, 0.42)m, 총구가 화면 중앙 쪽으로 살짝 향하게 (-2°, -3°) 기울임. 보여주기 전용
- **재장전 모션** (2026-12-16 사용자 요청 "총 장전모션, 일단 권총만"): 총 모델 프리팹 루트의 `ViewModelReloadMotion`이 있는 총만 움직인다 (지금 권총·소총. 기관단총·산탄총·저격총은 예전처럼 그대로). `WeaponHolder.LateUpdate`가 재장전 중이면 `PlayerGunner.ReloadProgress`(0~1)를 넘기고, 아니면 `ResetToRest`. 계산은 `ReloadMotionTimeline`(일반 C# 클래스, `[Serializable]`, 값은 VM_Pistol·VM_Rifle Inspector의 Timeline. 같은 코드에 시점·거리·자세만 다르게 넣음, 슬라이드 칸에 소총은 장전 손잡이). 받침(`Mount`)이 아니라 **모델 루트·탄창·슬라이드만** 옮겨서 킥·꺼내기 모션과 안 겹친다
  - 권총 순서 (1.75초, 시점은 재장전 시간에 대한 비율 = 재장전 소리 `at`과 같은 자): 0~12% 총을 들어 올려 옆면이 보이게 돌림(받침 기준 (-0.015, +0.12, +0.025)m, 총 축 (-6°, -26°, -15°) = 총구 살짝 위·왼쪽, 시계 방향 기울임) → 9.5~14% 탄창이 축을 따라 4cm 미끄러져 나옴 → 14~30% 화면 아래로 떨어짐(35cm) → 40~58% 새 탄창이 아래에서 입구(4.5cm 덜 들어감)까지 올라옴 → 60~63.4% 밀어 넣음 + 총이 툭 들림 → 75~84% 슬라이드 2.8cm 당김 → 92.5~94.3% 놓아 철컥 + 총이 툭 → 80~100% 쏘는 자세로
  - 소총 순서 (2026-12-19 사용자 요청, 2.5초): 0~12% 총을 들어 왼쪽으로 옮기며 시계 방향으로 기울임(받침 기준 (-0.06, +0.07, 0)m, 총 축 (-10°, -10°, -25°) → 탄창 꽂는 곳이 화면 가운데 아래로 옴) → 9.5~15.5% 탄창이 축을 따라 5cm 빠짐 → 15.5~32% 화면 아래로 떨어짐(55cm) → 42~57.5% 새 탄창이 아래에서 입구(4cm 덜 들어감)까지 → 59~62.8% 꽂힘 + 총이 툭 → 81.5~87.5% 장전 손잡이를 7cm 뒤로 당김 → 93.5~95% 놓아 철컥 + 총이 툭 → 84~100% 쏘는 자세로
    - 소리 안에서 실제로 크게 나는 순간: 탄창 빠짐 0.25초 · 새 탄창 꺼내기 0.91~1.02초 · 탄창 닿음 1.47초 → 꽂힘 1.58초 · 손잡이 당김 2.04초 · 놓음 2.37초
    - 장전 손잡이는 받침틀 뒤쪽 위(눈 앞)에 둬서 총을 기울여도 당기는 게 보인다 (옆면에 두면 기울였을 때 아래를 향해 안 보임). 원래 모델엔 없어서 새로 붙임. 탄창도 총과 구분되게 밝은 회색으로 바꿈
    - Play 확인: 헌 탄창이 새 탄창으로 바뀌는 42%는 화면 밖(탄창 꼭짓점 모두 화면 아래), 47%부터 새 탄창이 보임. 끝나면 정확히 쉬는 자세, 도중에 권총으로 바꾸면 바로 쉬는 자세
  - 소리 파일 안에서 실제로 크게 나는 순간을 재서 맞춤: 탄창 빠짐 0.17초 · 탄창 꽂힘 1.11초 · 슬라이드 당김 1.31초 · 슬라이드 놓음 1.65초
  - 빠진 탄창은 '화면 아래'(모델 회전을 거꾸로 돌린 받침의 아래)로 떨어진다. 같은 탄창 오브젝트가 떨어졌다가 다시 아래에서 올라온다 (화면 밖이라 바뀌는 게 안 보임)
  - 재장전이 취소되면(총 바꾸기·사망) 바로 쉬는 자세. 모델이 꺼질 때(`OnDisable`)도 제자리로 돌려놓는다
  - 쉬는 자세에선 권총 손잡이 밑이 화면 밖이라, 재장전 자세는 총을 크게 들어 올려야 탄창이 보인다 (처음엔 총을 가운데로 옮겼더니 뒷면만 보여 막대 같았음 → 총구를 왼쪽으로 돌려 옆면이 보이게)
- **쏠 때 총이 튀는 모션**: `PlayerGunner.OnFired`(한 발마다)를 `WeaponHolder`가 받아 총 모델에 킥을 더한다. 한 발에 뒤로 3.5cm·위로 0.6cm, 총구 2.5° 들림, 좌우 ±0.8°·기울기 ±2° 무작위. 연사로 쌓여도 최대 8cm·8°. 목표 킥이 빠르기 12로 0을 향해 줄고 실제 자세는 빠르기 30으로 목표를 따라감 → 탁 튀었다 스르르 복귀. 모델만 움직이고 탄 방향·화면 반동과는 무관. 값은 Player 프리팹 WeaponHolder Inspector
- **무기 카메라**: MainCamera 자식 `WeaponCamera`(URP Overlay, cullingMask = Weapon, 근평면 0.01m, 그림자 끔, FOV 75°)가 MainCamera의 Camera Stack에 들어 있다. MainCamera cullingMask엔 Weapon이 빠져 있어 총은 무기 카메라만 맨 위에 덧그림 → 벽에 붙어도 총이 파묻히지 않음. 프리팹 고정값이고 코드로 바꾸지 않음
- 총 모델은 총마다 `GunData.viewModelPrefab`. 위의 오프셋 (0.15, -0.19, 0.42)은 받침(`Mount`) 위치이고, 소총 기울기 (-2°, -3°)와 권총 자세(받침에서 (-0.02, 0.03, -0.06), 기울기 (-2°, -4°))는 각 프리팹 루트에 있다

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
- 분위기: **2026-12-19부터 밤** (위 '밤·손전등'). 하늘 상자 없음(`RenderSettings.skybox = null`). 예전 낮 값: 안개 밀도 0.03 · 색 (0.52, 0.57, 0.55), 주변광 하늘 (0.48,0.53,0.54) / 수평 (0.36,0.41,0.38) / 땅 (0.17,0.19,0.15), 해 (0.86,0.89,0.92) 세기 0.75 · 그림자 세기 0.55, 회전 (52, 30, 0), 카메라 먼 평면 90m
- 성능 (에디터 Play, 빈터 가운데): 58.8fps(60 상한), 가장 느린 프레임 24ms, 드로우콜 약 1640 · SetPass 36 · 그림자 캐스터 349
- 다시 굽기: MCP로 `surface.BuildNavMesh()` → 기존 `Assets/Scenes/Forest/NavMesh-Level.asset` 삭제 → 같은 경로에 `AssetDatabase.CreateAsset` → `surface.navMeshData`에 다시 넣고 씬 저장. 같은 경로라 GUID가 유지돼 씬 참조가 안 바뀐다

## 지킬 집 (커밋 38, 2026-12-12 사용자 결정: 들어갈 수 있는 집, 무너지거나 내가 죽으면 패배. 커밋 41부터 상점에서 수리)
- `House` 프리팹(숲 씬 `Level/House`, 가운데 (0, 0, 0)). 바깥 8×8m · 벽 두께 0.25 · 높이 2.7m. 벽은 상자 조각(BoxCollider, Default 레이어 → 탄·근접·NavMesh를 막음) 33개
  - 남쪽 벽: 가운데 **문**(폭 1.6 · 높이 2.2) + 양옆 창문. 북쪽 창문 3개, 동·서 창문 2개씩. 창문은 폭 1.4 · 창턱 0.85m ~ 위 1.95m (눈높이 1.75에서 밖을 쏠 수 있고, 좀비 몸 중심(1.0m) 높이의 시선·할퀴기도 통과)
  - 지붕 `Roof`(Mesh_GableRoof, 8.8×1.8×8.8, 충돌 없음 → 지붕 위 NavMesh 없음), 마루 `Floor`(보여주기만, 충돌·그림자 없음)
  - `WoodFloorSteps`(커밋 41.7): 집 안 발소리를 나무 소리로 바꾸는 영역 (`FootstepSurfaceArea`, 콜라이더 없음, 위 '발자국 소리')
  - 천장 `Ceiling`(커밋 38.5): 렌더러 없는 BoxCollider 8×0.1×8, 높이 2.7~2.8m, `NavMeshModifier` Not Walkable (없으면 천장 위에 걸을 곳이 구워짐). 집 안에서 뛰면 머리가 여기 막혀 최고 0.74m까지만 뜸 (눈 2.44m < 천장 2.7m) → 카메라가 지붕을 뚫고 나가지 않음
- HP는 콜라이더 없는 자식 `HouseCore`의 `Health`. **벽 콜라이더의 부모 줄에 두면 안 된다** — 플레이어 탄·근접이 벽에 맞을 때 `GetComponentInParent`로 집 Health를 찾아 집이 깎임
- 루트 `DefenseBase`: `Health`·`AttackSpots` 참조. `AttackSpots` 자식 17개 = 좀비가 서서 두드리는 자리 (벽 바깥 0.75m, 1.6m 간격, 남쪽 문 앞 |x| < 1.8은 비움). `PickAttackPoint(나온 자리)` = 가까운 4개 중 무작위 → 같은 쪽에서 온 좀비가 벽을 따라 퍼짐
- 최대 HP는 `WaveSettings.houseMaxHealth`(1500)를 `WaveDirector.Awake`가 넣는다. 저절로 회복되지 않고 **상점의 REPAIR HOUSE(+200)**로만 오른다 (`Health.Heal`, 최대를 넘지 않음, 무너진 뒤엔 안 됨). 0이 되면 패배 (`OnHouseDestroyed`, 플레이어 사망과 같은 처리 `TryEnterDefeat`, 같은 프레임에 겹쳐도 한 번만)
- HUD: 위쪽 가운데 `HOUSE 1500 / 1500` + 막대 (UI 프리팹 `HousePanel`, `HealthHud`의 `source = House`, `labelPrefix = HOUSE`. 플레이어 HP와 같은 스크립트, 맞을 때·회복할 때 갱신). 집이 없는 씬이면 스스로 숨음. 무너지면 중앙 알림 `HOUSE DESTROYED` + `WAVE n - N ZOMBIES`(빨강)
- NavMesh는 집을 놓고 구웠다 (벽 위·지붕 위 걸을 곳 없음, 집 안은 문으로만 이어짐)

## 지뢰·기관총 포탑 (커밋 41, 2026-12-13 사용자 요청)
- 상점에서 사서 들고 다니다가(`PlayerDeployer`: 지뢰 최대 10개, 포탑 최대 2개) **G = 지뢰 / T = 포탑**을 누르면 조준한 곳에 놓는다. 언제든(싸우는 중에도) 된다
  - 놓을 곳: 눈에서 시선 방향 5m 안에 닿은 평평한 면(법선 y ≥ 0.7)의 NavMesh 위 (0.5m 안). 집 안·밖 모두 됨. 벽·하늘·천장을 보면 `CAN'T PLACE THERE` / `AIM AT THE GROUND NEARBY`
  - 숲에 동시에 지뢰 15개 · 포탑 4개까지, 지뢰끼리 1.2m · 포탑끼리 1.5m 안엔 못 놓음. 결과·이유는 화면 알림(`GameMessage` → `MessageHud`, 조준점 아래 1.6초)
  - 놓은 것은 `Deployed`(실행 중에 만드는 빈 오브젝트) 아래 생긴다. 판이 끝나면 씬과 함께 사라짐
  - HUD 왼쪽 아래 `[G] MINE x2     [T] TURRET x1` (`InventoryHud`, 둘 다 없으면 숨김)
- **지뢰** (`Prefabs/Defense/Mine`, `LandMine` + `MineData`): 납작한 원판 + 깜빡이는 빨간 불. 놓고 1초 뒤 준비(그때부터 불이 깜빡임). 좀비 몸이 1m(수평, 바닥 위 1m 높이 구) 안에 들어오면 0.2초(불이 빨리 깜빡임) 뒤 터져 반경 4.5m 안의 좀비에게 가운데 400 → 가장자리 100 데미지(`DamageKind.Explosion`, 동전은 몸통 처치와 같음). **플레이어·집은 안 다침** (같이 하는 게임이라). 벽 너머도 맞음. 콜라이더 없음
- **포탑** (`Prefabs/Defense/Turret`, `AutoTurret` + `TurretData`): 받침·다리 3개·기둥 + 좌우로 도는 머리(총구 높이 약 1.17m = 집 창턱 0.85~1.95m 사이라 집 안 창가에 두면 창문으로 쏜다). 0.25초마다 24m 안에서 **벽에 가리지 않은**(`Linecast`, Default) 가장 가까운 좀비를 골라 300°/초로 돌고, 6° 안이면 연사. 총은 `Gun_Turret`(22 데미지 · 7발/초 · 퍼짐 1.5° · Default+Enemy만 맞음 → 플레이어를 통과), 탄 무한. 예광선(플레이어 Tracer 복제), 3D 총소리(소총 소리 0.9 음높이). 콜라이더 없음 → 탄·이동을 막지 않고 좀비도 포탑을 노리지 않는다
  - 1웨이브 시험: 북쪽 창가 포탑이 창문으로 다가오는 좀비 2마리를 깎고 1마리 처치 (Play 확인). 벽 바로 앞에서 두드리는 좀비는 벽에 가려 못 쏨
- **폭발 연출** (`Prefabs/Defense/Explosion`, `ExplosionEffect`): 주황 반투명 구가 0.45초 동안 반경 × 1.1 크기로 커지며 옅어짐 + 주황 점광원 0.35초 + 3D 폭발음(`GrenadeLauncher/sfx_wpn_gl_explosion`, 2초). 3초 뒤 스스로 지움

## 웨이브 진행 (커밋 37 → 41)
- 숲 씬의 `WaveDirector`(공용 프리팹, 씬을 넘어 살아남는 싱글톤 아님)가 한 판을 맡는다. 규칙 숫자는 `WaveSettings`(`Data/Stage/WaveSettings.asset`)
  - 단계(`Phase`): Preparing(숲에 들어와 준비 기다림) → Fighting → Break(준비 기다림, 시간 제한 없음) → Fighting … → Victory / Defeated. `IsBetweenWaves` = Preparing 또는 Break (상점·투표 가능)
  - 준비 투표 → 과반수 → 3초 → 웨이브 시작 (위 '준비 투표')
  - Fighting: `WaveSettings.spawnGroups`(좀비 종류별 `EnemySpawnGroup`: 프리팹 · 처음 나오는 웨이브 · 그때 마릿수 · 웨이브마다 늘어나는 수(소수 내림))를 합쳐 섞은 순서로 1.2초마다 한 마리씩, 숲에 동시에 최대 10마리. 자리를 못 찾으면 쿨다운을 쓰지 않고 다음 프레임에 다시. 남은 적(`RemainingEnemies`) = 아직 안 나온 적 + 살아 있는 적
  - 웨이브 구성: 일반 5 + 2×(n-1) / 빠른 3웨이브부터 1 + (n-3) / 덩치 5웨이브부터 1 + 0.5×(n-5) → 1웨이브 5마리, 5웨이브 17, 10웨이브 34 (일반 23 · 빠른 8 · 덩치 3), 한 판 188마리
  - 웨이브 클리어: 바닥 동전 끌어오기 → 마지막 웨이브면 승리, 아니면 Break. **탄약·HP는 채우지 않는다** (예전 `PlayerGunner.RefillAllAmmo`는 지움)
  - 승리: 6초 뒤 타이틀. 사망·집 붕괴: 5초 뒤 타이틀 (씬 재시작 아님). 판에서 잡은 좀비 수는 `TotalKills`(지뢰·포탑 포함)
  - 적은 `Enemies`(실행 중에 만드는 빈 오브젝트) 아래 `Enemy_Grunt_W{웨이브}_{번호}` 이름으로 생긴다
- **나올 자리** (`EdgeSpawnPicker`): 정사각형 맵(반폭 50m)의 네 변 중 하나에서 안쪽 1.5~6m 띠의 무작위 점 → NavMesh 위로 (반경 2m) → 플레이어에게서 30m 이상 → 플레이어가 보는 방향 ±50°는 25번째 시도까지 피함 → **플레이어까지 NavMesh 길이 이어져야**(PathComplete) 통과. 40번 시도. 길이 끊긴 나무 틈에서 나오면 갇혀서 웨이브가 영영 안 끝나기 때문
- 이벤트: `OnStatusChanged`(단계·준비 수·카운트다운·남은 적이 바뀜 — HUD가 다시 그림), `OnWaveStarted(n)`, `OnWaveCleared(n)`, `OnVictory`, `OnPlayerDied`, `OnHouseDestroyed`
- HUD (`WaveHud`, UI 프리팹 루트. 텍스트 오브젝트 이름은 스테이지 시절 그대로 `StageStatusLabel`·`StageBannerLabel`, 아래 안내는 `PromptLabel`):
  - 좌상단: 싸울 땐 `WAVE 3 / 10` + `ZOMBIES 7`, 웨이브 사이엔 다음 웨이브 번호 + `GET READY`
  - 아래 가운데(웨이브 사이만): 준비 안내 (위 '준비 투표')
  - 중앙 알림: `WAVE 3`(흰색 1.5초) / `WAVE 3 CLEAR` + 작게 `[B] SHOP   [F] NEXT WAVE`(초록 3초) / `VICTORY` + `ALL 10 WAVES SURVIVED - N ZOMBIES`(노랑, 계속) / `YOU DIED` 또는 `HOUSE DESTROYED` + `WAVE 3 - N ZOMBIES`(빨강, 계속)
- `StageOrder`: `TitleBuildIndex` 0, `GameBuildIndex` 1(숲). START와 끝난 뒤 돌아가기가 이 값을 쓴다
- 시험할 때: 승리는 `CurrentWave`(private set)를 리플렉션으로 9로 바꾸면 다음이 마지막 웨이브. 동전은 메뉴 **Allike → Test → Add 500 Coins** (Play 중). 웨이브 시작은 `WaveDirector.ToggleLocalReady()`, 상점은 `BreakShopMenu.TryOpen()`, 설치는 `PlayerMover`의 private `lookPitch`(음수 = 아래)를 바꾼 뒤 `PlayerDeployer`의 private `TryPlaceMine`/`TryPlaceTurret`
- **타이틀 화면**(`Title` 씬, 빌드 0번): `TitleMenu`가 START(→ 숲)·QUIT 버튼을 코드에서 연결 (웹에선 QUIT 숨김). 시작 시 START를 선택해 두어 Enter·패드로도 시작. 제목 아래 `DEFEND THE HOUSE - 10 WAVES OF ZOMBIES`, 하단에 조작 안내 두 줄. 씬 전용 UI라 프리팹화하지 않음
  - 구조: `TitleUI`(Canvas, TitleMenu) > `MainMenu`(제목·부제·버튼 2개·조작 안내)
  - UI 버튼을 쓰는 씬엔 EventSystem + `InputSystemUIInputModule`(패키지의 DefaultInputActions 참조)이 필요하다. 숲 씬에도 같은 구성의 EventSystem이 있다 (상점 화면이 씀)
- HUD 배치 (UI 프리팹, 1920×1080 기준): 좌상단 웨이브·남은 적 / 위쪽 가운데 집 HP 숫자 + 막대(`HousePanel`) / 우상단 HP 숫자 + 막대 (50% 이하 노랑, 25% 이하 빨강) / 우하단 탄약 / 좌하단 지뢰·포탑 수(`InventoryLabel`) / 아래 가운데 준비 안내(`PromptLabel`) / 중앙 조준점·그 둘레 히트마커(`HitMarker`)·웨이브 알림 배너 / 조준점 아래 짧은 알림(`MessageLabel`) / 맨 위에 커서 안내(`CursorHint`)·상점(`BreakShop`). HP 막대는 스프라이트 없이 채움 RectTransform의 `anchorMax.x`를 HP 비율로 줄임. 우상단 HP 막대 아래 `COINS n`(노랑, `CoinLabel` + `CoinHud`, 늘 때 0.15초 동안 1.25배로 커졌다 돌아옴)
- 카메라·UI·WaveDirector는 공용 프리팹. 씬 오브젝트를 가리키는 참조(카메라→플레이어, HUD→플레이어/WaveDirector)는 프리팹에 저장할 수 없어 비워두고, 각 스크립트가 Awake/Start에서 태그·타입으로 찾는다
- 맵 씬을 새로 만들 땐: 기존 씬 복사 → **NavMeshSurface의 navMeshData를 먼저 null로 끊고** 굽기 (끊지 않으면 Bake가 원본 씬의 NavMesh 에셋을 지울 수 있음) → 빌드 설정에 추가

# 현재 튜닝값
| 대상 | 값 |
|---|---|
| PlayerStats | HP 100, 달리기 6.75 · 걷기 4.1 (빈손 기준, 들고 있는 총의 이동 배율을 곱함), 가속 67.5 · 감속 42, 점프 높이 1.15m · 체공 0.672초 (중력 20.4 · 뛰는 속도 6.85) · 공중 가속 5m/s², 눈높이 +0.7m, 마우스 감도 0.12°/px. 출발 0.1초, 정지 0.167초, 좌↔우 전환 0.27초 (회전 속도 1080°/s는 NavMeshAgent에만 넣고 실제 몸 회전엔 안 씀. StoppingDistance는 미사용) |
| EnemyStats_Grunt (일반) | HP 150 (소총 몸통 4발, 근접 10번), 추적 속도 4.0, 근접 정지 2m, 집 대신 플레이어를 쫓는 거리 6m(보일 때, 놓는 건 8m), 경로갱신 0.2초, 소멸 0.4초. (웨이브에서 안 쓰는 값: 순찰 1.6m/s · 반경 6m, 시야 20m · 135°, 포기 25m, 사격 정지 10m · 시작 12m) |
| EnemyStats_Runner (빠른) | HP 80, 추적 6.2, 가속 30, 근접 정지 1.8m, 플레이어를 쫓는 거리 8m. 공격 `Skill_RunnerClaw` 6 · 반경 2.0 · 0.8초 |
| EnemyStats_Brute (덩치) | HP 800, 추적 2.8, 가속 12, 근접 정지 2.6m, 플레이어를 쫓는 거리 5m, 소멸 0.6초. 공격 `Skill_BruteSmash` 25 · 반경 2.9 · 1.8초. 크기 1.4배, 동전 ×5 |
| WaveSettings | 10웨이브, 좀비 구성 위 '웨이브 진행' (한 판 188), 동시에 최대 10, 1.2초마다 1마리, 집 HP 1500, 과반수 준비 뒤 3초, 승리 후 6초·패배 후 5초 뒤 타이틀, 맵 반폭 50m, 가장자리 안쪽 1.5~6m에서 등장, 플레이어에게서 30m 이상, 시야 ±50° 피함 |
| CoinSettings | 머리 처치 2개 / 그 외·근접·폭발 1개, **동전 1개 = 5**, 흩어짐 0.7m, 끌림 3m, 줍기 0.35m, 클리어 때 날아오는 가속 80m/s² |
| ShopSettings | HP 회복 +25 = 15 / 집 수리 +200 = 25 / 지뢰 1개 = 15 / 포탑 1개 = 120 |
| 총 가격·탄약 묶음 | 권총 시작(탄 +12 = 5, 예비 최대 60) / 기관단총 60 (탄 +30 = 10, 최대 150) / 산탄총 90 (+8 = 10, 최대 40) / 소총 130 (+25 = 15, 최대 100) / 저격총 160 (+5 = 15, 최대 25) |
| MineData | 들고 10 · 깔기 15 · 간격 1.2m, 준비 1초, 밟는 반경 1m, 0.2초 뒤 폭발, 반경 4.5m, 데미지 400 → 100, Enemy만 |
| TurretData | 들고 2 · 놓기 4 · 간격 1.5m, 사거리 24m, 과녁 다시 고르기 0.25초, 회전 300°/초, 6° 안이면 사격, 몸통 가운데(기준점 +0.2m) 조준, 시선 막는 것 Default |
| 태깅 (총에 맞은 적 감속) | 권총·기관단총·소총·저격총 72.5% · 0.5초 / 산탄총 10m 안 72.5%, 밖 30% · 0.5초 / 포탑 50% · 0.5초 (적 권총은 72.5%지만 지금 안 씀) |
| FootstepData (발소리) | 보폭 / 소리 나는 최소 속도 비율 / 크기 / 음높이: 플레이어 1.9m / 0.75 / 0.35 / 1.0 (2D, 착지 0.55 · 0.85배) · 일반 좀비 1.3m / 0.1 / 0.55 / 0.9 · 빠른 1.6m / 0.1 / 0.5 / 1.08 · 덩치 1.6m / 0.1 / 0.9 / 0.65 (좀비는 3D 30m). 집 안 나무 소리 크기 ×0.45 |
| HitFeedbackSettings (맞힌 손맛) | 크기 몸통 0.5 · 머리 0.5 · 처치 0.6, 음높이 ±5% / 색 몸통 흰색 · 머리·처치 빨강 (1, 0.25, 0.2) / 표시 0.22초 · 처치 0.4초 · 처치 크기 1.35배 / 튀기 1.4배 → 0.06초 |
| Skill_Swing (플레이어 근접, V) | 데미지 15, 반경 3m, 쿨다운 0.6초 |
| Skill_EnemyClaw (일반 좀비) | 데미지 8, 반경 2.2m, 쿨다운 1.2초, 벽 너머 안 맞음 (obstacleMask Default). 집도 같은 데미지·쿨다운으로 깎음 |
| Gun_SMG (주무기) | 가격 60. 자동 12.5발/초, 데미지 머리 60 / 몸통 22 / 다리 18, 탄창 30 · 처음 120, 재장전 2.0초, 꺼내기 0.75초, 이동 90%. 퍼짐 정지 0.6° / 걷기 1.5° / 달리기 4°, 공중 8° · 착지 3°, 연사 퍼짐 2발 뒤 +0.3°/발 최대 +3°, 반동 16발 패턴(위로 약 3.5° 뒤 좌우), 소총 소리 1.18 음높이 · 크기 0.6 |
| Gun_Shotgun (주무기) | 가격 90. 반자동 0.9초 간격, 탄알 12개 × (머리 36 / 몸통 18 / 다리 15) → 몸통에 다 맞으면 216 (4m에서 쏘면 9개쯤 맞아 일반 좀비 한 발), 탄알 퍼짐 4°, 탄창 8 · 처음 32, 재장전 3.0초(한 번에 다 채움, 탄 넣기·장전·펌프 소리), 꺼내기 0.9초, 이동 85%. 이동 퍼짐 0 / 1 / 2.5°, 반동 위 3° · 바로 회복 3°/초 (약 0.2초에 꼭대기, 1초쯤 제자리 — 사용자가 Inspector에서 맞춘 값) |
| Gun_Rifle (주무기) | 발로란트 밴달 근사(이름은 Rifle). 가격 130. 이동 속도 80% (달리기 5.4 · 걷기 3.28), 꺼내기 1.0초. 데미지 머리 160 / 몸통 40 / 다리 34 (머리 1발, 몸통 4발, 다리 5발), 사거리 제한 없음, 자동 9.75발/초(간격 0.1026초), 탄창 25발, 처음 75발, 재장전 2.5초, 퍼짐 정지 0.25° / 걷기 ±3° / 달리기 ±15° (구간 27.5% / 65%), 반동 패턴 24발분 · 부드러움 0.05초 · 회복 20°/초, 연사 퍼짐 +0.4°/발 최대 +2.5° · 회복 0.4초, 공중 퍼짐 15° · 착지 퍼짐 7°(0.225초). 데미지·연사·탄창·재장전·착지 퍼짐은 출처 확인, 나머지 퍼짐 수치는 근사 |
| Gun_Sniper (주무기) | 가격 160. 반자동 1.3초 간격, 데미지 머리 300 / 몸통 120 / 다리 100 (일반 좀비 머리 1발·몸통 2발, 덩치 머리 3발), 탄창 5 · 처음 20, 재장전 3.0초, 꺼내기 1.2초, 이동 75%. 조준 시야 25° · 감도 0.35배, 조준 안 하면 퍼짐 +6°, 이동 퍼짐 0 / 2 / 8°, 공중 15°, 반동 위 1.8° · 바로 회복 3°/초 (0.17초에 꼭대기, 0.8초쯤 제자리), 소총 소리 0.72 음높이 · 크기 0.95 |
| Gun_Pistol (2번 칸 시작 권총) | 발로란트 클래식 근사(2026-12-08, 수치는 공개 자료 기억값 + 근사). 반자동(누를 때마다 1발), 6.75발/초. 데미지 머리 78 / 몸통 26 / 다리 22 (머리 2발, 몸통 6발, 다리 7발), 사거리 제한 없음(거리 감쇠도 없음), 탄창 12발, **처음 48발**(12 + 예비 36), 재장전 1.75초, 꺼내기 0.75초, 이동 85% (달리기 5.74 · 걷기 3.49, 사용자 요청). 퍼짐 정지 0.4° / 걷기 1.5° / 달리기 3° (권총이라 이동 중에도 관대), 연사 퍼짐 첫 발 뒤부터 +0.5°/발 최대 +2.5° · 회복 0.3초, 반동 매 발 (오른쪽 0.15°, 위 0.9°) · 부드러움 0.05초 · 회복 25°/초, 공중 퍼짐 5° · 착지 퍼짐 3°(0.225초, 근사) |
| Gun_Turret (포탑) | 데미지 22 (부위 무관), 7발/초, 퍼짐 1.5°, hitMask Default+Enemy, 소리 소총 0.9 음높이 · 크기 0.55 |
| Gun_EnemyPistol (몬스터, 지금 안 씀) | 데미지 10 (부위 무관), 사거리 제한 없음 (쏘기 시작하는 거리는 EnemyStats 12m), 쿨다운 2초, 탄 5발(재장전 없음), 퍼짐 정지 ±4° / 걷기 ±12° / 달리기 ±25° (구간 27.5% / 65%), hitMask Default+Player |

# 작업 규칙
- 프리팹/GameObject 생성·수정은 MCP 명령을 사용하고, .unity/.prefab YAML 파일을 직접 편집하지 않는다
- 임시로 만드는 에디터 스크립트는 Editor/TemporaryGeneratedScripts 폴더에 두고 작업 후 삭제한다
- .meta 파일은 Unity가 자동 생성하므로 직접 만들지 않는다
- 스크립트 작성 후 컴파일 에러는 MCP 콘솔 조회 또는 `Logs/Editor.log`(프로젝트 안. 2026-12-13부터 에디터가 여기에 씀)로 확인
- 보통은 한 번에 한 커밋씩만 진행하고, 사용자가 Play로 확인한 뒤 다음 커밋으로 넘어간다. (2026-12-13엔 사용자가 "하나씩 말고 끝까지 만들어 봐"라고 해서 커밋 41을 한 번에 크게 만들었다)
- 기능을 끝내면 사용자가 직접 실행할 커밋 명령어(`git add` 대상 파일 명시 + `git commit -m`)를 함께 제시한다. 무관한 변경(예: MCP 플러그인이 바꾼 ProjectSettings, `.claude/skills/`)은 빼고, 에디터에서만 바뀌고 저장 안 된 에셋이 없는지 먼저 확인
- 커밋 명령어 앞에 **작업한 파일 목록**을 '추가된 파일' / '바뀐 파일'로 나눠 적는다. 파일마다 무엇인지·무엇이 어떻게 바뀌었는지 한 줄씩 (씬·프리팹·SO 에셋 포함, `.meta`는 따로 적지 않음). 2026-12-12 사용자 요청
- 씬을 수정했으면 사용자가 커밋하기 전에 알린다 (커밋 4에 몬스터 배치가 섞여 들어간 전례 있음)
- 다른 씬을 열기 전에 지금 씬에 저장 안 된 변경이 있으면 저장하지 말고 먼저 사용자에게 알린다 (2026-12-03 Stage1의 저장 안 된 몬스터 이동을 실수로 저장했다가 되돌린 전례)

# 진행 상황
- 커밋 0~34.5: ARPG 슬라이스(0~8) → 슈터 전환(9~14) → 1인칭·발로란트식 사격(15~26) → 동전·상점(28~34.5: 쿼터뷰 삭제, 부위 데미지, 동전·지갑·저장, 무기 2칸, 타이틀 상점, 반동 부드럽게, 사거리 제한 없앰)
- 커밋 36~40.7: 숲 맵 하나, 10웨이브 생존, 점프, 지킬 집, 통나무 넘기, 좀비 공격 모션, 총소리·재장전·꺼내기·딸깍 소리. 자세한 내용은 `git log`

## 지금: 웹 FPS 디펜스 (2026-12-13~)
| # | 커밋 | 상태 |
|---|---|---|
| 41 | feat: 웹 FPS 디펜스 한 판 완성 (웨이브 시작 준비 투표, 웨이브 사이 상점: 총 4종·탄약·HP·집 수리·지뢰·포탑, 탄약 자동 보충 없앰, 좀비 3종·좀비 겉모습, 저격 조준·산탄, 타이틀 상점·저장 삭제, WebGL 빌드) | [x] |
| 41.5 | fix: 산탄총·저격총 반동 (올라가자마자 천천히 내려옴, 산탄 3° · 저격 1.8°) + 저격 조준을 우클릭 한 번으로 켜고 끄기 + 총에 맞은 좀비 감속 (발로란트 태깅) | [x] |
| 41.6 | feat: 권총 재장전 모션 (총 들어 기울이기 → 탄창 빠져 떨어짐 → 새 탄창 꽂기 → 슬라이드 당겼다 놓기, 재장전 소리에 맞춤) | [x] |
| 41.7 | feat: 플레이어·좀비 발자국 소리 (걸은 거리로 한 걸음, Shift 걷기는 조용, 착지 소리, 집 안은 나무 바닥 소리, 좀비 종류별 무게감) | [x] |
| 41.8 | feat: 히트마커·맞힌 소리 (몸통 흰 X·톡 / 머리 빨간 X·팅 / 처치 큰 빨간 X·퍽, 산탄은 한 발에 한 번, 근접 포함) | [ ] 작업 완료, 사용자 Play 확인 대기 |
| 41.9 | feat: 소총 재장전 모션 (총 기울이기 → 탄창 빠져 떨어짐 → 새 탄창 꽂기 → 장전 손잡이 당겼다 놓기, 재장전 소리에 맞춤) + 소총 장전 손잡이 모델 | [x] |
| — | ~~웨이브 밸런스~~ · ~~꼭 먼저 잡아야 하는 좀비~~ | 산속 탈출로 방향을 바꾸며 보류 (2026-12-19) |

## 다음: 밤 산속 탈출 (2026-12-19~, 위 '새 방향: 산속 탈출')
| # | 커밋 | 상태 |
|---|---|---|
| 42 | feat: 밤 + 손전등 + 짧은 시야 (지금 숲에서 시험: 검은 안개 17m, 달빛, 손전등 그림자, 총 조명) | [x] |
| 43 | feat: 밤 산길 맵 (이끼 나무·고사리·보라 꽃·뿌리 낀 흙길·달빛 줄기, 갈림길 4개, 비탈 점프) | [ ] 작업 완료, 사용자 Play 확인 대기 |
| 44 | 탈출 한 판 흐름 (START → 산 맵, 출발·탈출 지점, 집·웨이브·준비 투표·동전·상점 없애기) | [ ] |
| 45 | 등산로 표지판 + 시작 나침반 | [ ] |
| 46 | 길에서 줍는 탄약·구급상자·총 | [ ] |
| 47 | 산을 돌아다니는 좀비, 총소리·불빛에 모여듦 | [ ] |
| — | 멀티플레이 1~3명 | [ ] 보류 (접속 방식부터 정해야 함) |

## 열린 항목
- 아래 밸런스·상점·지뢰·포탑·집 관련 항목은 집 지키기 방향 기준이라, 산속 탈출로 바꾸면서 대부분 없어지거나 다시 정한다
- 손전등 끄고 켜기·배터리, 총 쏠 때 총구 불빛(어둠 속에서 번쩍)은 없음
- **밸런스** (커밋 42): 가격·동전·좀비 수는 처음 정한 값이다. 1웨이브(일반 5마리)는 권총 48발로 충분하지만 이후는 탄을 사야 한다. 체감 피드백으로 `ShopSettings`·각 `GunData` 가격·`CoinSettings.valuePerCoin`·`WaveSettings.spawnGroups`·`EnemyStats_*`를 맞춘다
  - 1웨이브 시험(포탑 하나만): 4마리가 벽을 두드려 집이 1초에 약 27씩 깎였다 (8 × 4 ÷ 1.2). 집 안에 숨어 있으면 금방 무너지니 나가서 싸우거나 창가 포탑·지뢰가 필요 — 의도대로인지 체감 대기
- 태깅으로 좀비가 맞는 동안 크게 느려져(72.5%) 웨이브가 쉬워졌을 수 있다. 덩치도 같은 비율 — 체감 뒤 좀비 종류별 감속 저항이나 비율 조정 검토 (밸런스 커밋 42)
- 상점 화면은 마우스로만 고른다 (패드·키보드 탐색 선택 처리 없음)
- 지뢰·포탑을 놓기 전 미리보기(놓일 자리 표시)가 없다. 놓을 수 없으면 알림만 뜸
- 좀비는 포탑을 노리지 않고, 포탑은 부서지지 않는다. 포탑이 너무 세면 탄약·내구도 검토
- 저격총 조준 화면 테두리(스코프 그림) 없음 — 시야만 좁아짐
- 재장전 모션은 권총·소총만 있다. 기관단총·저격총은 소총과 같은 구조(탄창 + 장전 손잡이)라 모델에 부품을 나누고 Timeline 값만 맞추면 된다. 산탄총은 한 발씩 넣기라 따로 만들어야 함. 권총 손잡이는 통짜 상자라 탄창이 빠져도 구멍이 안 보임
- 피격 방향 표시, 집이 맞고 있다는 알림, 근접을 원형 → 부채꼴로 (1인칭에서 뒤까지 맞는 게 어색함)
- 점프 체감: 공중 가속 5m/s²·공중 퍼짐은 발로란트 수치가 공개되지 않아 근사
- 좀비는 통나무를 못 넘고 돌아간다 (NavMesh). 플레이어만 넘을 수 있어 통나무를 끼고 도망치기 쉬움 — 체감 대기
- 웨이브 적이 길이 있는데도 어딘가에 끼어 안 오면 웨이브가 안 끝남 (등장 때 길 검사는 함). 생기면 오래 안 죽은 적을 다시 옮기는 안전장치 검토
- 최고 기록(몇 웨이브까지 갔나) 저장·표시는 없음
- 맞혔을 때 좀비 몸이 움찔하거나 피가 튀는 연출은 없다 (히트마커·소리만). 처치 수 연속(콤보) 표시도 없음
- 소리: 좀비 목소리, 내가 맞았을 때 소리, 배경음 없음. 발소리는 풀·나무 두 가지뿐 (바위·통나무 위도 풀 소리, 좀비 여럿이 한꺼번에 걸어도 줄이지 않음 — 시끄러우면 가까운 몇 마리만 내기 검토)
- 웹 성능: 숲 드로우콜 약 1640. 웹 빌드가 맥북 에어 브라우저에서 무거우면 배경 나무를 줄이거나 잎 그림자를 끄기, `Mobile_RPAsset` 렌더 배율 조정
- 웹에 올리기(itch.io 등)는 아직 안 함. `Builds/WebGL` 폴더를 통째로 올리면 된다 (Gzip + 대비책이라 서버 설정 없이 열림)

# 기타 참고사항
- 기능 하나씩 작게 요청하고 리뷰하는 방식 선호 (2026-12-13엔 큰 묶음을 한 번에 맡김)
- MCP 플러그인 토큰이 만료된 적 있음. 명령이 안 먹으면 AI Game Developer 창에서 재로그인
- Play 모드에서 에디터가 포커스를 잃으면 Input System이 마우스를 리셋해 입력 시뮬레이션이 씹힌다. 실제 키·마우스 입력 검증은 사용자가 직접 해야 함
- 물리 충돌체 위치는 다음 물리 스텝에 반영된다 (`autoSyncTransforms=false`). 테스트에서 `Warp`한 직후 같은 프레임에 레이/구체 검사를 하려면 `Physics.SyncTransforms()`를 먼저 불러야 함
- (몬스터) `NavMeshAgent.Warp` 직후엔 transform 높이가 NavMesh 높이(y≈0)라 몸 중심(y≈1)보다 1m 낮다 (baseOffset은 다음 프레임에 반영). 같은 프레임에 수평 레이(시야·사선) 판정을 테스트하면 빗나간다 → 눈높이에 임시 캡슐(Player 레이어)을 두고 판정한 뒤 지운다
- 검증 방법: `csharp-exec`에서 `await Task.Delay(ms)`를 쓰면 그동안 Play 모드 프레임이 돈다. 몬스터 상태·HP·탄을 시간별로 샘플링해 동작을 확인할 수 있음. 피격 테스트 때는 플레이어 `Health.Initialize(1000)`으로 죽지 않게 함. 사격은 `PlayerGunner`의 private `HandleTrigger(true, true)`를 리플렉션으로 부르거나 (실제 입력이 없으면 Update가 매 프레임 `HandleTrigger(false, false)`를 불러 딸깍 잠금이 풀리므로, '누르고 있음' 시험은 한 호출 안에서 연달아 부른다), `HitscanShooter.Fire`에 적 `Head`·`Body` 위치를 직접 겨눠 확인할 수 있음
- 이 에디터는 Play를 누르면 타이틀 씬에서 시작할 때가 있다. 숲 시험은 Play 후 `SceneManager.LoadScene(1)`로 불러온다
- 마우스 버튼 입력(저격 조준 우클릭 등)은 리플렉션으로 상태를 바꾸면 다음 프레임 Update가 입력대로 되돌린다. `InputSystem.QueueStateEvent(Mouse.current, new MouseState().WithButton(MouseButton.Right))`처럼 장치 상태를 넣어 흉내 낸다. 한 번 누르기는 눌린 상태 → 0.1초 뒤 뗀 상태를 차례로 넣는다 (2026-12-13 저격 조준 시험)
- 웹 빌드는 에디터의 빌드 대상을 WebGL로 바꾼다. MCP에서 부를 땐 `csharp-exec`(timeout 280)에서 `Allike.EditorTools.WebBuildMenu.BuildWebGL()`을 바로 부른다 (처음 약 4분, 다시 빌드하면 약 35초). `EditorApplication.delayCall`로 예약하면 Unity 창이 뒤에 있을 때 영영 안 돈다 (2026-12-13). 결과는 `Logs/Editor.log`(프로젝트 안)의 `[WebBuild]` 줄
- 프리팹에 Light를 코드로(`LoadPrefabContents` + `AddComponent<Light>`) 붙이면 URP의 `UniversalAdditionalLightData`가 프리팹엔 없고, 씬에서 그려질 때 씬 인스턴스에 '추가된 컴포넌트'로 붙는다 → `PrefabUtility.GetAddedComponents`로 찾아 `Apply`해 프리팹으로 옮기고 씬 저장 (2026-12-19 손전등)
- **맥의 소리 출력 장치가 바뀌면 에디터 소리가 멈출 수 있다** (2026-12-19): 이어폰·블루투스 스피커를 꽂거나 빼면 로그에 `Default audio device was changed, but the audio system failed to initialize it` → 다음 Play에 `FMOD failed to switch back to normal output … (32)`. 그 뒤로는 AudioSource가 `isPlaying`인데 `timeSamples`가 0에 머물러 아무 소리도 안 난다 (소리 시험이 이상하게 나오면 이걸 먼저 의심). Play가 아닐 때 `AudioSettings.Reset(AudioSettings.GetConfiguration())`을 부르거나 Unity를 다시 켜면 돌아온다. 웹 빌드와는 상관없음
- **Play 중엔 `.cs`를 고치지 않는다** (2026-12-16): Play 중에 스크립트를 고치면 Unity가 실행 중에 다시 컴파일하는데, 그때 Input System 내부 상태가 깨진다. 이 프로젝트는 Enter Play Mode Options로 Play 시작 때 도메인 리로드를 건너뛰어서(`EditorSettings` m_EnterPlayModeOptions 3) 깨진 상태가 다음 Play에도 남아, 마우스를 움직일 때마다 `InputActionState+BindingState.get_actionIndex` NullReferenceException · `Map/Control/Binding index out of range`가 쏟아진다. 총 칸 같은 실행 중 상태도 날아간다. 났으면 Play를 끄고 편집 모드에서 `EditorUtility.RequestScriptReload()`(또는 Unity 재시작)로 스크립트를 새로 불러오면 없어진다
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
