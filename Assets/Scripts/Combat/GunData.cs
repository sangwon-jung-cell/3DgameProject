using System.Collections.Generic;
using Allike.Core;
using UnityEngine;

namespace Allike.Combat
{
    /// <summary>
    /// 히트스캔 총기 1정의 정의. 발사 즉시 레이캐스트로 판정하고, 예광선으로 방향만 보여준다.
    /// 범위 공격인 SkillData와 판정 방식이 달라 별도 타입으로 둔다.
    /// </summary>
    [CreateAssetMenu(fileName = "GunData", menuName = "Allike/Gun Data")]
    public class GunData : ScriptableObject
    {
        [Tooltip("화면에 보이는 이름. TMP 기본 폰트에 한글이 없어 영어로 쓴다")]
        [SerializeField] private string displayName = "Pistol";

        [Header("식별·장착")]
        [Tooltip("총의 고정 ID (예: rifle). 로그·시험 코드에서 총을 찾을 때 쓴다. 겹치지 않게")]
        [SerializeField] private string gunId = string.Empty;

        [Tooltip("들어가는 칸. 1번 = 주무기(소총 등), 2번 = 보조무기(권총류)")]
        [SerializeField] private WeaponSlot slot = WeaponSlot.Secondary;

        [Tooltip("1인칭 손에 드는 모델 프리팹 (Weapon 레이어, 콜라이더·그림자 없음). 자식 'Muzzle'에서 예광선이 나간다. 루트의 위치·회전이 손에 든 자세다")]
        [SerializeField] private GameObject viewModelPrefab;

        [Tooltip("꺼내는 데 걸리는 시간 (초). 이 동안 쏘거나 재장전할 수 없다. 발로란트 근사: 소총 1.0, 권총 0.75")]
        [Min(0f)]
        [SerializeField] private float equipDuration = 0.75f;

        [Header("줍는 탄약")]
        [Tooltip("탄약 상자 하나에 드는 탄 수 (보통 탄창 1개분). 주우면 예비 탄으로 들어간다")]
        [Min(1)]
        [SerializeField] private int ammoPackSize = 12;

        [Tooltip("예비 탄(탄창 밖)의 최대치. 이보다 많이 주울 수 없다")]
        [Min(0)]
        [SerializeField] private int maxReserveAmmo = 60;

        [Header("위력")]
        [Tooltip("몸통에 맞았을 때 데미지. 부위를 나누지 않은 대상(플레이어 캡슐)도 이 값을 받는다")]
        [Min(0f)]
        [SerializeField] private float damage = 20f;

        [Tooltip("머리에 맞았을 때 데미지 (HitZone = Head)")]
        [Min(0f)]
        [SerializeField] private float headDamage = 20f;

        [Tooltip("다리에 맞았을 때 데미지 (HitZone = Legs)")]
        [Min(0f)]
        [SerializeField] private float legDamage = 20f;

        [Header("맞은 적 감속 (발로란트 태깅)")]
        [Tooltip("맞은 적의 이동 속도를 줄이는 비율 (0~1). 발로란트 모든 총 72.5% (패치 3.0). 0이면 느려지지 않는다")]
        [Range(0f, 1f)]
        [SerializeField] private float tagSlow = 0.725f;

        [Tooltip("감속이 걸린 뒤 부드럽게 원래 속도로 돌아오기까지 걸리는 시간 (초). 발로란트는 공개하지 않아 근사 (산탄총 먼 거리 값 0.5초와 같게)")]
        [Min(0f)]
        [SerializeField] private float tagDuration = 0.5f;

        [Tooltip("이 거리(m)보다 멀리서 맞히면 아래 '먼 거리 감속'을 쓴다. 0이면 거리와 상관없이 같은 감속. 발로란트 산탄총 10m (패치 1.07)")]
        [Min(0f)]
        [SerializeField] private float farTagDistance = 0f;

        [Tooltip("farTagDistance보다 멀리서 맞혔을 때 감속 비율. 발로란트 산탄총 30% (패치 1.07)")]
        [Range(0f, 1f)]
        [SerializeField] private float farTagSlow = 0.3f;

        [Header("사용")]
        [Tooltip("발사 간격 (초). 자동 소총이면 1 ÷ 초당 발사 수 (9.75발/초 → 0.1026)")]
        [Min(0f)]
        [SerializeField] private float cooldown = 1f;

        [Tooltip("켜면 누르고 있는 동안 발사 간격마다 계속 쏜다 (자동 소총). 끄면 누를 때마다 한 발")]
        [SerializeField] private bool isAutomatic;

        [Tooltip("한 번 쏠 때 나가는 탄알 수 (산탄총은 여러 개, 나머지는 1). 탄은 한 발만 줄고 데미지는 탄알마다 들어간다")]
        [Min(1)]
        [SerializeField] private int pelletsPerShot = 1;

        [Tooltip("탄알이 여러 개일 때 퍼지는 원뿔 반지름 (도). 이동·연사 퍼짐 위에 탄알마다 더해진다")]
        [Range(0f, 30f)]
        [SerializeField] private float pelletSpreadAngle = 0f;

        [Tooltip("우클릭 조준 때의 시야각 (도). 0이면 조준 없음 (저격총만 씀). 기본 시야각은 MainCamera 75")]
        [Range(0f, 75f)]
        [SerializeField] private float zoomFieldOfView = 0f;

        [Tooltip("조준 중 마우스 감도 배율. 확대한 만큼 낮춰야 조준이 덜 튄다 (시야각 25 / 75 ≈ 0.35)")]
        [Range(0.05f, 1f)]
        [SerializeField] private float zoomLookSensitivity = 0.35f;

        [Tooltip("조준하지 않고 쏠 때 정지 퍼짐에 더하는 각도 (도). 저격총을 조준 없이 쏘면 부정확하게")]
        [Range(0f, 20f)]
        [SerializeField] private float unzoomedExtraSpread = 0f;

        [Tooltip("쏠 때 좀비가 듣는 거리 (m). 이 안의 좀비가 소리 난 곳으로 모여든다")]
        [Min(0f)]
        [SerializeField] private float noiseRadius = 35f;

        [Tooltip("탄이 맞을 수 있는 레이어. 벽·장애물도 포함해야 탄이 막힌다")]
        [SerializeField] private LayerMask hitMask = ~0;

        [Tooltip("이 총을 들고 있을 때 플레이어 이동 속도 배율 (빈손·칼 = 1). 달리기·걷기 둘 다에 곱한다. 소총 0.8 (발로란트 근사), 권총 0.85 (사용자 결정). 몬스터 이동엔 쓰지 않는다")]
        [Range(0.1f, 1.5f)]
        [SerializeField] private float moveSpeedMultiplier = 1f;

        [Header("명중")]
        [Tooltip("멈춰 있을 때 탄이 조준선에서 벗어날 수 있는 최대 각도 (도, 위아래·좌우 원뿔 반지름). 0이면 조준한 곳으로 정확히 간다")]
        [Range(0f, 45f)]
        [SerializeField] private float stationarySpreadAngle = 0f;

        [Tooltip("걷는 속도 구간에서 탄이 벗어날 수 있는 최대 각도 (도, 원뿔 반지름)")]
        [Range(0f, 45f)]
        [SerializeField] private float walkingSpreadAngle = 3f;

        [Tooltip("달리는 속도 구간에서 탄이 벗어날 수 있는 최대 각도 (도, 원뿔 반지름)")]
        [Range(0f, 45f)]
        [SerializeField] private float movingSpreadAngle = 15f;

        [Tooltip("속도 비율(현재 ÷ 최고 속도)이 이 값 이하면 멈춘 것과 똑같이 정확하다. 발로란트 근사치 0.275 (최고 속도의 27.5%)")]
        [Range(0f, 1f)]
        [SerializeField] private float accurateSpeedRatio = 0.275f;

        [Tooltip("속도 비율이 이 값 이하면 걷기 퍼짐, 넘으면 달리기 퍼짐. 쏘는 쪽의 걷기 속도 비율보다 조금 크게 둔다 (플레이어 걷기 4.1 ÷ 달리기 6.75 ≈ 0.61)")]
        [Range(0f, 1f)]
        [SerializeField] private float walkSpeedRatio = 0.65f;

        [Header("점프 퍼짐 (플레이어만)")]
        [Tooltip("공중에 떠 있는 동안의 퍼짐 (도, 원뿔 반지름). 속도와 상관없이 이 값 (이동 퍼짐이 더 크면 그쪽). 발로란트도 공중 사격은 매우 부정확하지만 수치는 미공개라 근사")]
        [Range(0f, 45f)]
        [SerializeField] private float airborneSpreadAngle = 15f;

        [Tooltip("착지 직후 잠깐의 퍼짐 (도). 이동 퍼짐이 더 크면 그쪽. 발로란트 소총 7 (패치 1.09: 5 → 7, 착지 후 0.225초)")]
        [Range(0f, 45f)]
        [SerializeField] private float landingSpreadAngle = 7f;

        [Tooltip("착지 퍼짐이 남는 시간 (초). 발로란트 소총 0.225초")]
        [Min(0f)]
        [SerializeField] private float landingSpreadDuration = 0.225f;

        [Header("연사 퍼짐")]
        [Tooltip("연속 사격에서 이 발수까지는 첫 발과 같은 정확도 (3이면 1~3발째). 이동 퍼짐과는 따로 더해진다")]
        [Min(0)]
        [SerializeField] private int sprayAccurateShots = 3;

        [Tooltip("정확한 발수를 넘긴 뒤 한 발마다 더해지는 퍼짐 (도). 0이면 연사해도 퍼지지 않는다")]
        [Min(0f)]
        [SerializeField] private float sprayGrowthPerShot = 0f;

        [Tooltip("연사로 더해지는 퍼짐의 상한 (도)")]
        [Range(0f, 45f)]
        [SerializeField] private float sprayMaxExtraAngle = 0f;

        [Tooltip("방아쇠를 놓은 뒤 최대로 벌어진 연사 퍼짐이 첫 발 정확도로 완전히 돌아오기까지 걸리는 시간 (초). 짧게 끊어 쏘면 그만큼 일부만 회복된다")]
        [Min(0.01f)]
        [SerializeField] private float sprayRecoveryTime = 0.4f;

        [Header("반동 (1인칭)")]
        [Tooltip("연사 n번째 발을 쏜 직후 시점이 튀는 양 (도). 0번 = 첫 발 뒤. x = 오른쪽(+)/왼쪽(-), y = 위(+). " +
                 "패턴보다 많이 쏘면 마지막 값을 반복한다. 비워 두면 반동 없음")]
        [SerializeField] private Vector2[] recoilPattern = new Vector2[0];

        [Tooltip("튄 반동이 화면(과 탄 방향)에 실리는 부드러움 (초, 임계 감쇠 스프링). 이 시간에 약 60%, 두 배면 약 90%가 실린다. " +
                 "0이면 한 프레임에 바로 튄다. 크면 부드럽지만 굼뜨다 — 연사 간격(소총 0.1초)의 절반 정도가 알맞다")]
        [Range(0f, 0.2f)]
        [SerializeField] private float recoilSmoothTime = 0.05f;

        [Tooltip("쌓인 반동이 원래 시점으로 돌아오는 속도 (도/초). 언제 시작하는지는 아래 '반동 바로 회복'이 정한다")]
        [Min(0.1f)]
        [SerializeField] private float recoilRecoverySpeed = 20f;

        [Tooltip("켜면 쏜 직후 반동이 다 실리자마자(부드러움 시간 × 2 뒤) 바로 내려오기 시작한다 — 한 발씩 쏘는 무거운 총(산탄·저격)용. " +
                 "끄면 연사 퍼짐 회복과 같은 때(마지막 발 뒤 발사 간격 × 1.5) 내려온다 — 연사하는 동안 반동이 쌓여야 하는 총용")]
        [SerializeField] private bool recoilRecoversRightAway = false;

        [Header("탄약")]
        [Tooltip("탄창 1개에 들어가는 탄 수")]
        [Min(1)]
        [SerializeField] private int magazineSize = 8;

        [Tooltip("시작할 때 가진 총 탄약 수 (장전된 탄창 포함). 24발이면 8발 장전 + 예비 16발")]
        [Min(0)]
        [SerializeField] private int startingTotalAmmo = 24;

        [Tooltip("재장전에 걸리는 시간 (초). 이 동안에는 쏠 수 없다. 한 발씩 넣는 총은 '한 발만 넣을 때'의 시간이다")]
        [Min(0.1f)]
        [SerializeField] private float reloadDuration = 1.2f;

        [Tooltip("한 발씩 넣는 총(산탄총): 재장전 시간에서 한 발을 넣는 구간의 시작 (비율). 빈 만큼 이 구간을 되풀이한다. 끝과 같으면 탄창째 한 번에 채운다. 모델 시간표의 '올라오기 시작'과 같게 둔다")]
        [Range(0f, 1f)]
        [SerializeField] private float roundInsertStart;

        [Tooltip("한 발이 다 들어가는 지점 (비율). 이때 탄창이 한 발 늘어난다. 모델 시간표의 '다 꽂힘'과 같게 둔다")]
        [Range(0f, 1f)]
        [SerializeField] private float roundInsertEnd;

        [Header("소리")]
        [Tooltip("한 발 쏠 때 나는 소리. 쏠 때마다 이 중 하나를 무작위로 고른다 (같은 소리가 두 번 연달아 나지 않게). 비우면 소리 없음")]
        [SerializeField] private AudioClip[] fireSounds = new AudioClip[0];

        [Tooltip("총소리 크기 (0~1)")]
        [Range(0f, 1f)]
        [SerializeField] private float fireVolume = 0.8f;

        [Tooltip("총소리 뒤에 남는 먼 울림(꼬리). 쏠 때마다 이 중 하나를 처음부터 다시 틀어서, 연사하면 마지막 발 뒤에 길게 울린다. 비우면 꼬리 없음")]
        [SerializeField] private AudioClip[] fireTailSounds = new AudioClip[0];

        [Tooltip("꼬리 소리 크기 (0~1)")]
        [Range(0f, 1f)]
        [SerializeField] private float fireTailVolume = 0.8f;

        [Tooltip("총소리·꼬리의 기본 음높이 (1 = 원래). 같은 소리 파일을 다른 총에 쓸 때 낮추면 묵직하게(저격총), 높이면 가볍게(기관단총)")]
        [Range(0.5f, 2f)]
        [SerializeField] private float firePitch = 1f;

        [Tooltip("쏠 때마다 음높이를 이 비율 안에서 무작위로 흔든다 (0.05 = ±5%). 연사가 기계처럼 똑같이 들리지 않게")]
        [Range(0f, 0.3f)]
        [SerializeField] private float firePitchVariation = 0.05f;

        [Tooltip("재장전 중 정해진 지점마다 내는 소리 (탄창 빼기·넣기·장전 등). 시점 순서대로 넣는다. 재장전이 취소되면(총 교체 등) 남은 소리는 안 나고 울리던 소리도 끊긴다")]
        [SerializeField] private TimedSound[] reloadSounds = new TimedSound[0];

        [Tooltip("재장전 소리 크기 (0~1)")]
        [Range(0f, 1f)]
        [SerializeField] private float reloadVolume = 0.6f;

        [Tooltip("이 총으로 바꿔 들 때 나는 소리. 이 중 하나를 무작위로 고른다 (같은 소리가 두 번 연달아 나지 않게). 판 시작 때 처음 든 총은 소리 없음")]
        [SerializeField] private AudioClip[] equipSounds = new AudioClip[0];

        [Tooltip("꺼내는 소리 크기 (0~1)")]
        [Range(0f, 1f)]
        [SerializeField] private float equipVolume = 1f;

        [Tooltip("빈 탄창으로 방아쇠를 당길 때 나는 딸깍 소리. 비우면 소리 없음")]
        [SerializeField] private AudioClip dryFireSound;

        [Tooltip("딸깍 소리 크기 (0~1)")]
        [Range(0f, 1f)]
        [SerializeField] private float dryFireVolume = 0.8f;

        [Header("총구")]
        [Tooltip("몸 중심에서 위아래로 얼마나 떨어진 곳에서 쏘는지 (m). 0이면 몬스터 캡슐 중심과 같은 높이라 수평 사격이 정확히 맞는다")]
        [SerializeField] private float muzzleHeightOffset = 0f;

        [Tooltip("총구가 몸 중심에서 앞으로 얼마나 나와 있는지 (m). 자기 콜라이더에 막히지 않을 만큼은 필요하다")]
        [Min(0f)]
        [SerializeField] private float muzzleForward = 0.6f;

        public string DisplayName => displayName;
        public string GunId => gunId;
        public WeaponSlot Slot => slot;
        public GameObject ViewModelPrefab => viewModelPrefab;
        public float EquipDuration => equipDuration;
        public float Damage => damage;
        public float HeadDamage => headDamage;
        public float LegDamage => legDamage;

        /// <summary>맞은 부위에 따른 데미지.</summary>
        public float GetDamage(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.Head: return headDamage;
                case BodyPart.Legs: return legDamage;
                default: return damage;
            }
        }

        /// <summary>이 거리(m)에서 맞힌 적에게 거는 감속 비율 (0~1).</summary>
        public float GetTagSlow(float hitDistance)
        {
            bool isFar = farTagDistance > 0f && hitDistance > farTagDistance;
            return isFar ? farTagSlow : tagSlow;
        }

        public float TagDuration => tagDuration;
        public float MoveSpeedMultiplier => moveSpeedMultiplier;
        public float Cooldown => cooldown;
        public bool IsAutomatic => isAutomatic;
        public int PelletsPerShot => Mathf.Max(1, pelletsPerShot);
        public float PelletSpreadAngle => pelletSpreadAngle;
        public float NoiseRadius => noiseRadius;
        public bool CanZoom => zoomFieldOfView > 0f;
        public float ZoomFieldOfView => zoomFieldOfView;
        public float UnzoomedExtraSpread => unzoomedExtraSpread;
        public float ZoomLookSensitivity => zoomLookSensitivity;
        public int AmmoPackSize => ammoPackSize;
        public int MaxReserveAmmo => maxReserveAmmo;
        public float SprayMaxExtraAngle => sprayMaxExtraAngle;
        public float RecoilRecoverySpeed => recoilRecoverySpeed;
        public float RecoilSmoothTime => recoilSmoothTime;
        public bool RecoilRecoversRightAway => recoilRecoversRightAway;
        public IReadOnlyList<AudioClip> FireSounds => fireSounds;
        public float FireVolume => fireVolume;
        public IReadOnlyList<AudioClip> FireTailSounds => fireTailSounds;
        public float FireTailVolume => fireTailVolume;
        public float FirePitchVariation => firePitchVariation;
        public float FirePitch => firePitch;
        public IReadOnlyList<TimedSound> ReloadSounds => reloadSounds;
        public float ReloadVolume => reloadVolume;
        public IReadOnlyList<AudioClip> EquipSounds => equipSounds;
        public float EquipVolume => equipVolume;
        public AudioClip DryFireSound => dryFireSound;
        public float DryFireVolume => dryFireVolume;

        /// <summary>
        /// 연사에서 shotIndex번째(0부터) 발을 쏜 직후의 반동 (도). x = 오른쪽, y = 위.
        /// 패턴이 정해져 있어서 같은 연사는 매번 같은 모양으로 튄다 → 마우스로 잡는 연습이 된다.
        /// </summary>
        public Vector2 GetRecoilKick(int shotIndex)
        {
            if (recoilPattern == null || recoilPattern.Length == 0) { return Vector2.zero; }

            return recoilPattern[Mathf.Clamp(shotIndex, 0, recoilPattern.Length - 1)];
        }
        public int MagazineSize => magazineSize;
        public int StartingTotalAmmo => startingTotalAmmo;
        public float ReloadDuration => reloadDuration;

        /// <summary>탄창째 갈지 않고 빈 만큼 한 발씩 넣는 총인지 (산탄총).</summary>
        public bool LoadsOneByOne => roundInsertEnd > roundInsertStart;
        public float RoundInsertStart => roundInsertStart;
        public float RoundInsertEnd => roundInsertEnd;
        public LayerMask HitMask => hitMask;
        public float StationarySpreadAngle => stationarySpreadAngle;
        public float WalkingSpreadAngle => walkingSpreadAngle;
        public float MovingSpreadAngle => movingSpreadAngle;
        public float AirborneSpreadAngle => airborneSpreadAngle;
        public float LandingSpreadAngle => landingSpreadAngle;
        public float LandingSpreadDuration => landingSpreadDuration;

        /// <summary>
        /// 이동 속도 비율(0 = 멈춤, 1 = 최고 속도)에 따른 최대 퍼짐 각도 (도). 발로란트식 3단계다.
        /// 정확 구간(accurateSpeedRatio 이하)이면 멈춘 것과 같고, 걷기 구간이면 걷기 퍼짐, 그 위는 달리기 퍼짐.
        /// 그래서 완전히 서지 않아도 충분히 느려진 순간부터 정확하다 (멈춰 쏘기·카운터 스트레이핑).
        /// 총의 성질이라 여기 둔다. 실제 무작위 각도는 이 범위 안에서 뽑는다.
        /// </summary>
        public float GetSpreadAngle(float normalizedSpeed)
        {
            float ratio = Mathf.Clamp01(normalizedSpeed);

            if (ratio <= accurateSpeedRatio) { return stationarySpreadAngle; }
            if (ratio <= walkSpeedRatio) { return walkingSpreadAngle; }
            return movingSpreadAngle;
        }

        /// <summary>
        /// 점프까지 따진 퍼짐 (도). 공중이면 공중 퍼짐, 착지하고 landingSpreadDuration 안이면 착지 퍼짐을
        /// 이동 퍼짐과 비교해 큰 쪽을 쓴다. 플레이어(PlayerGunner)가 쓴다. 몬스터는 뛰지 않아 이동 퍼짐만 쓴다.
        /// </summary>
        /// <param name="normalizedSpeed">이동 속도 비율 (0 = 멈춤, 1 = 최고 속도)</param>
        /// <param name="isAirborne">공중에 떠 있는지</param>
        /// <param name="timeSinceLanded">마지막 착지 뒤 지난 시간 (초). 공중이거나 뛴 적 없으면 무한대</param>
        public float GetSpreadAngle(float normalizedSpeed, bool isAirborne, float timeSinceLanded)
        {
            float spread = GetSpreadAngle(normalizedSpeed);

            if (isAirborne) { return Mathf.Max(spread, airborneSpreadAngle); }
            if (timeSinceLanded < landingSpreadDuration) { return Mathf.Max(spread, landingSpreadAngle); }
            return spread;
        }
        /// <summary>
        /// 이번 사격에 연사로 더해지는 퍼짐 (도).
        /// </summary>
        /// <param name="shotsInSpray">이번 연사에서 이미 쏜 발수. 쉬면 소수로 줄어들기도 한다 (부분 회복)</param>
        public float GetSprayExtraAngle(float shotsInSpray)
        {
            // 이번 발은 (shotsInSpray + 1)번째. 정확한 발수 안이면 0이다.
            float shotsOver = shotsInSpray + 1f - sprayAccurateShots;
            return Mathf.Clamp(shotsOver * sprayGrowthPerShot, 0f, sprayMaxExtraAngle);
        }

        /// <summary>
        /// 쉬는 동안 연사 발수가 줄어드는 속도 (발/초). 상한까지 벌어진 퍼짐이 sprayRecoveryTime 만에 0으로 돌아오게 맞춘다.
        /// </summary>
        public float SprayRecoveryShotsPerSecond
        {
            get
            {
                float shotsToMax = sprayGrowthPerShot > 0f
                    ? sprayAccurateShots + sprayMaxExtraAngle / sprayGrowthPerShot
                    : sprayAccurateShots;
                return shotsToMax / sprayRecoveryTime;
            }
        }

        public float MuzzleHeightOffset => muzzleHeightOffset;
        public float MuzzleForward => muzzleForward;
    }
}
