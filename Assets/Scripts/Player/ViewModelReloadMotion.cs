using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 1인칭 총 모델 프리팹 루트에 붙어 재장전 모션을 보여 준다 (보여주기 전용, 판정·탄 수와 무관).
    /// WeaponHolder가 지금 든 총의 재장전 진행도를 매 프레임 넘기면, ReloadMotionTimeline이 계산한 자세대로
    /// 모델 루트(총 전체)·탄창·슬라이드를 옮긴다. 쉬는 자세는 프리팹에 놓인 그대로다.
    /// 모델 루트만 움직이므로 받침(mount)의 킥·꺼내기 모션과 겹치지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    public class ViewModelReloadMotion : MonoBehaviour
    {
        /// <summary>재장전이 끊겼을 때 (산탄총을 넣다가 쏘면) 기울었던 총이 쏘는 자세로 돌아오는 시간 (초). 순간이동하듯 튀지 않게 한다.</summary>
        private const float SettleDuration = 0.12f;

        [Tooltip("손잡이에 꽂힌 탄창. 이 오브젝트의 아래(-y) 방향으로 빠진다. 비우면 탄창은 움직이지 않는다")]
        [SerializeField] private Transform magazine;

        [Tooltip("뒤로 당겼다 놓는 슬라이드(또는 장전 손잡이). 비우면 움직이지 않는다")]
        [SerializeField] private Transform slide;

        [Tooltip("슬라이드를 끝까지 당겼을 때 옮겨 가는 거리 (모델 기준, m)")]
        [SerializeField] private Vector3 slideTravel = new Vector3(0f, 0f, -0.028f);

        [Tooltip("켜면 탄창이 넣는 동안에만 보인다 (산탄총의 탄)")]
        [SerializeField] private bool magazineOnlyWhileInserting;

        [Header("쏜 뒤 (권총 슬라이드·산탄총 펌프·저격총 노리쇠)")]
        [Tooltip("발사 간격의 이 비율부터 움직이기 시작한다. 끝과 같으면 움직이지 않는다")]
        [Range(0f, 1f)]
        [SerializeField] private float cycleStart;

        [Tooltip("발사 간격의 이 비율에 제자리로 돌아온다")]
        [Range(0f, 1f)]
        [SerializeField] private float cycleEnd;

        [Tooltip("움직이는 동안 총이 기우는 각도 (도)")]
        [SerializeField] private Vector3 cycleEuler;

        [SerializeField] private ReloadMotionTimeline timeline = new ReloadMotionTimeline();

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Renderer magazineRenderer;
        private Vector3 magazineRestPosition;
        private Vector3 magazineOutAxis;
        private Vector3 slideRestPosition;
        private bool isPosed;

        /// <summary>마지막으로 보여 준 것이 재장전 자세인지. 여기서 빠져나올 때 그 자세부터 부드럽게 돌아온다.</summary>
        private bool isInReloadPose;
        private float settleRemaining;
        private Vector3 settleFromPosition;
        private Quaternion settleFromRotation;
        private Vector3 settleFromSlidePosition;

        private void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;

            if (magazine != null)
            {
                magazineRenderer = magazine.GetComponent<Renderer>();
                magazineRestPosition = magazine.localPosition;
                // 탄창 자신의 아래쪽 = 손잡이에서 빠지는 방향 (모델 기준).
                magazineOutAxis = magazine.localRotation * Vector3.down;
            }

            if (slide != null) { slideRestPosition = slide.localPosition; }
            SetMagazineVisible(!magazineOnlyWhileInserting);
        }

        /// <summary>바꿔 들거나 꺼질 때는 쉬는 자세로 돌려놓는다 (다시 들 때 반쯤 빠진 탄창이 보이지 않게).</summary>
        private void OnDisable()
        {
            ResetToRest();
        }

        /// <summary>재장전 진행도(0~1)의 자세를 적용한다. hasInsertedRound = 한 발씩 넣는 총이 이번에 이미 한 발 이상 넣었는지.</summary>
        public void Apply(float progress, bool hasInsertedRound)
        {
            ReloadMotionPose pose = timeline.Evaluate(progress, hasInsertedRound);

            transform.localPosition = restPosition + pose.GunOffset;
            transform.localRotation = restRotation * Quaternion.Euler(pose.GunEuler);

            if (magazine != null)
            {
                // 화면 아래 = 받침의 아래. 총이 기울어도 탄창은 화면 아래로 떨어진다.
                Vector3 screenDown = Quaternion.Inverse(transform.localRotation) * Vector3.down;
                magazine.localPosition = magazineRestPosition
                    + magazineOutAxis * pose.MagazineOut
                    + screenDown * pose.MagazineDrop;
            }

            if (slide != null) { slide.localPosition = slideRestPosition + slideTravel * pose.SlideBack; }

            SetMagazineVisible(!magazineOnlyWhileInserting || timeline.IsInserting(progress));
            isPosed = true;
            isInReloadPose = true;
        }

        /// <summary>쏜 뒤의 자세. progress는 발사 간격의 진행도(0~1). 재장전 자세에서 막 빠져나왔으면 그 자세부터 이어서 돌아온다.</summary>
        public void ApplyShotCycle(float progress)
        {
            if (isInReloadPose) { BeginSettle(); }

            bool isCycling = cycleEnd > cycleStart && progress > cycleStart && progress < cycleEnd;
            if (!isCycling && settleRemaining <= 0f)
            {
                ResetToRest();
                return;
            }

            float pull = isCycling ? Mathf.Sin(Mathf.InverseLerp(cycleStart, cycleEnd, progress) * Mathf.PI) : 0f;
            Vector3 position = restPosition;
            Quaternion rotation = restRotation * Quaternion.Euler(cycleEuler * pull);
            Vector3 slidePosition = slideRestPosition + slideTravel * pull;

            if (settleRemaining > 0f)
            {
                settleRemaining -= Time.deltaTime;
                float weight = Mathf.SmoothStep(0f, 1f, settleRemaining / SettleDuration);
                position = Vector3.Lerp(position, settleFromPosition, weight);
                rotation = Quaternion.Slerp(rotation, settleFromRotation, weight);
                slidePosition = Vector3.Lerp(slidePosition, settleFromSlidePosition, weight);
            }

            transform.localPosition = position;
            transform.localRotation = rotation;
            if (slide != null) { slide.localPosition = slidePosition; }
            isPosed = true;
        }

        /// <summary>지금 자세를 기억하고 쉬는 자세로 돌아가기 시작한다. 손에 든 탄은 바로 치운다.</summary>
        private void BeginSettle()
        {
            isInReloadPose = false;
            settleRemaining = SettleDuration;
            settleFromPosition = transform.localPosition;
            settleFromRotation = transform.localRotation;
            if (slide != null) { settleFromSlidePosition = slide.localPosition; }

            if (magazine != null) { magazine.localPosition = magazineRestPosition; }
            SetMagazineVisible(!magazineOnlyWhileInserting);
        }

        /// <summary>그리기만 켜고 끈다. 오브젝트째(SetActive) 끄면 에디터의 Hierarchy 창이 다시 그려져 그 순간 끊긴다.</summary>
        private void SetMagazineVisible(bool visible)
        {
            if (magazineRenderer != null) { magazineRenderer.enabled = visible; }
        }

        /// <summary>쉬는 자세로 되돌린다. 이미 쉬는 자세면 아무것도 하지 않는다.</summary>
        public void ResetToRest()
        {
            if (!isPosed) { return; }

            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
            if (magazine != null) { magazine.localPosition = magazineRestPosition; }
            if (slide != null) { slide.localPosition = slideRestPosition; }

            SetMagazineVisible(!magazineOnlyWhileInserting);
            isPosed = false;
            isInReloadPose = false;
            settleRemaining = 0f;
        }
    }
}
