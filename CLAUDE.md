# 프로젝트 개요
- 프로젝트명: allike
- 디아블로 스타일 3D ARPG (쿼터뷰/탑다운 시점)
- Unity 6000.6.1f1 / URP 17.6, Mac (Apple Silicon) 개발
- 1인 개발, 바이브코딩으로 진행 중

# 환경
- 입력: Input System (신형) 사용 — 레거시 `Input` 클래스 사용 금지
- 카메라: 슬라이스 단계에서는 자체 `TopDownCameraFollow` 스크립트 사용. Cinemachine은 슬라이스 완성 후 교체 검토
- 이동: 플레이어·몬스터 모두 NavMesh (AI Navigation 패키지) 사용.
  플레이어는 마우스 클릭 지점으로 이동 (디아블로 방식), CharacterController 미사용
- 에디터 조작: Unity MCP 서버로 Claude가 에디터를 직접 조작

# 폴더 구조
```
Assets/
├── Scripts/
│   ├── Core/       Health, IDamageable
│   ├── Player/     PlayerInputReader, PlayerMover, PlayerSkillCaster, PlayerStats(SO)
│   ├── Combat/     SkillData(SO), SkillExecutor
│   ├── Enemy/      EnemyStats(SO), EnemyBrain, EnemyAttacker
│   └── Camera/     TopDownCameraFollow
├── Data/           SO 인스턴스(.asset) — Player/, Enemy/, Skills/
├── Prefabs/        Player.prefab, Enemy_Grunt.prefab
├── Scenes/         Sandbox.unity
├── Settings/       URP 설정 (기존)
├── Input/          InputSystem_Actions.inputactions
├── Materials/      구분용 단색 머티리얼
├── Editor/TemporaryGeneratedScripts/   임시 에디터 스크립트 전용
└── Plugins/        MCP 플러그인
```
- 네임스페이스는 Scripts 하위 폴더와 1:1 대응: `Allike.Core`, `Allike.Player`, `Allike.Combat`, `Allike.Enemy`, `Allike.CameraSystem` (`Allike.Camera`는 `UnityEngine.Camera`와 충돌하므로 사용 금지)
- Assembly Definition은 슬라이스 단계에서 사용하지 않음

# 코딩 컨벤션
- C# 네이밍은 Unity 표준 컨벤션 따르기 (PascalCase 클래스/메서드, camelCase 필드)
- 네임스페이스: `Allike.<기능>` (예: Allike.Player, Allike.Combat)
- MonoBehaviour는 얇게, 로직은 일반 C# 클래스/ScriptableObject로 분리
- 아이템/스킬/몬스터 스탯 등은 하드코딩 대신 ScriptableObject로 분리
- 매직 넘버 대신 상수나 설정값으로 관리

# 설계 원칙 (슬라이스)
- **ScriptableObject**: 인스턴스 간 공유되는 정의/튜닝값 (최대 HP, 속도, 데미지, 쿨다운 등)
- **MonoBehaviour**: 씬 오브젝트에 붙어야 하거나 Unity 라이프사이클이 필요한 것 (입력, 이동, NavMeshAgent 조작, 현재 HP 등 인스턴스 상태)
- **일반 C# 클래스**: Unity 오브젝트 없이 동작하는 로직 (예: `SkillExecutor`)
- 데미지는 `IDamageable` 인터페이스를 통해서만 전달. `Health`는 HP 보관 + `OnDamaged`/`OnDied` 이벤트만 발행하고 사망 처리는 구독자가 결정
- 스킬은 근접 범위 공격(시전자 주변 원형 히트, `Physics.OverlapSphere`)으로 고정
- 몬스터 AI는 `EnemyBrain` 단일 상태 머신: Idle → Chase → Attack → Dead

# 슬라이스에서 의도적으로 제외한 것
- 인벤토리/아이템, 레벨/경험치, 다중 스킬 슬롯, 스킬 트리
- 애니메이션 (캡슐/큐브 프리미티브로 진행), UI, 오디오, VFX (SkillData에 이펙트 프리팹 슬롯만 비워둠)
- 세이브/로드, 씬 전환, 게임 매니저 싱글톤, 오브젝트 풀링, 스포너 (몬스터는 씬에 직접 배치)

# 작업 규칙
- 프리팹/GameObject 생성·수정은 MCP 명령을 사용하고, .unity/.prefab YAML 파일을 직접 편집하지 않는다
- 임시로 만드는 에디터 스크립트는 Editor/TemporaryGeneratedScripts 폴더에 두고 작업 후 삭제한다
- .meta 파일은 Unity가 자동 생성하므로 직접 만들지 않는다
- 스크립트 작성 후 컴파일 에러는 MCP 콘솔 조회 또는 ~/Library/Logs/Unity/Editor.log로 확인
- 한 번에 한 커밋씩만 진행하고, 사용자가 Play로 확인한 뒤 다음 커밋으로 넘어간다

# 현재 진행 단계
- 버티컬 슬라이스 목표: 캐릭터 1명 + 스킬 1개 + 몬스터 1종 + 작은 맵 1개
- 설계 확정 완료 (2026-09-18). 아래 커밋 순서대로 진행하며 완료 시 체크
- 각 커밋은 에디터 Play로 눈으로 확인 가능한 단위로 자름

| # | 커밋 | 내용 | 확인 | 상태 |
|---|---|---|---|---|
| 0 | chore: 폴더 구조 정리 | 폴더 생성, inputactions 이동, 씬 이름 Sandbox로 변경, 미커밋 변경사항 정리 | 컴파일 에러 없음 | [x] |
| 1 | feat: 샌드박스 맵 및 NavMesh 베이크 | Plane + 벽 + 조명, NavMeshSurface 베이크 | NavMesh 표시됨 | [ ] |
| 2 | feat: Health 및 IDamageable | Core 스크립트 2개 | 컴파일 | [ ] |
| 3 | feat: 플레이어 클릭 이동 | PlayerStats SO, PlayerInputReader, PlayerMover, Player 프리팹 | 클릭한 지점으로 이동 | [ ] |
| 4 | feat: 탑다운 카메라 추적 | TopDownCameraFollow | 카메라 추적 | [ ] |
| 5 | feat: 몬스터 추적 AI | EnemyStats SO, EnemyBrain, Enemy 프리팹, 씬에 3마리 배치 | 몬스터가 벽 우회하며 추적 | [ ] |
| 6 | feat: 스킬 시전 및 몬스터 사망 | SkillData SO, SkillExecutor, PlayerSkillCaster | 클릭 → 몬스터 HP 감소 → 사라짐 | [ ] |
| 7 | feat: 몬스터 공격 및 플레이어 사망 | EnemyAttacker, 플레이어 사망 시 로그 + 이동 정지 | 둘러싸이면 사망 | [ ] |
| 8 | chore: 스탯 튜닝 및 슬라이스 마무리 | SO 수치 조정, 히트 범위 Gizmo | 30초 플레이 루프 확인 | [ ] |

- 다음 작업: 커밋 1

# 기타 참고사항
- 기능 하나씩 작게 요청하고 리뷰하는 방식 선호
