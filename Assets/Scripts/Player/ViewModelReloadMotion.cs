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
        [Tooltip("손잡이에 꽂힌 탄창. 이 오브젝트의 아래(-y) 방향으로 빠진다. 비우면 탄창은 움직이지 않는다")]
        [SerializeField] private Transform magazine;

        [Tooltip("뒤로 당겼다 놓는 슬라이드(또는 장전 손잡이). 비우면 움직이지 않는다")]
        [SerializeField] private Transform slide;

        [Tooltip("슬라이드를 끝까지 당겼을 때 옮겨 가는 거리 (모델 기준, m)")]
        [SerializeField] private Vector3 slideTravel = new Vector3(0f, 0f, -0.028f);

        [SerializeField] private ReloadMotionTimeline timeline = new ReloadMotionTimeline();

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Vector3 magazineRestPosition;
        private Vector3 magazineOutAxis;
        private Vector3 slideRestPosition;
        private bool isPosed;

        private void Awake()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;

            if (magazine != null)
            {
                magazineRestPosition = magazine.localPosition;
                // 탄창 자신의 아래쪽 = 손잡이에서 빠지는 방향 (모델 기준).
                magazineOutAxis = magazine.localRotation * Vector3.down;
            }

            if (slide != null) { slideRestPosition = slide.localPosition; }
        }

        /// <summary>바꿔 들거나 꺼질 때는 쉬는 자세로 돌려놓는다 (다시 들 때 반쯤 빠진 탄창이 보이지 않게).</summary>
        private void OnDisable()
        {
            ResetToRest();
        }

        /// <summary>재장전 진행도(0~1)의 자세를 적용한다.</summary>
        public void Apply(float progress)
        {
            ReloadMotionPose pose = timeline.Evaluate(progress);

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

            isPosed = true;
        }

        /// <summary>쉬는 자세로 되돌린다. 이미 쉬는 자세면 아무것도 하지 않는다.</summary>
        public void ResetToRest()
        {
            if (!isPosed) { return; }

            transform.localPosition = restPosition;
            transform.localRotation = restRotation;
            if (magazine != null) { magazine.localPosition = magazineRestPosition; }
            if (slide != null) { slide.localPosition = slideRestPosition; }

            isPosed = false;
        }
    }
}
