using System;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>재장전 진행도 한 지점에서의 1인칭 총 모델 자세. 모두 쉬는 자세 기준의 차이다.</summary>
    public readonly struct ReloadMotionPose
    {
        /// <summary>총 전체 이동 (받침 기준, m).</summary>
        public readonly Vector3 GunOffset;

        /// <summary>총 전체 회전 (총 자신의 축 기준, 도). x 음수 = 총구가 들림, y 음수 = 총구가 왼쪽으로 돎, z 음수 = 시계 방향으로 기욺.</summary>
        public readonly Vector3 GunEuler;

        /// <summary>탄창이 손잡이에서 빠져나온 거리 (탄창 축 방향, m).</summary>
        public readonly float MagazineOut;

        /// <summary>탄창이 화면 아래로 떨어진 거리 (m). 빠진 탄창이 떨어지고, 새 탄창이 아래에서 올라온다.</summary>
        public readonly float MagazineDrop;

        /// <summary>슬라이드가 뒤로 당겨진 정도 (0 = 제자리, 1 = 끝까지).</summary>
        public readonly float SlideBack;

        public ReloadMotionPose(Vector3 gunOffset, Vector3 gunEuler, float magazineOut, float magazineDrop, float slideBack)
        {
            GunOffset = gunOffset;
            GunEuler = gunEuler;
            MagazineOut = magazineOut;
            MagazineDrop = magazineDrop;
            SlideBack = slideBack;
        }
    }

    /// <summary>
    /// 탄창식 총의 재장전 모션 시간표. 시점은 모두 재장전 시간에 대한 비율(0~1)이라
    /// 재장전 소리(GunData.reloadSounds의 at)와 같은 자로 맞춘다. 애니메이션 클립 없이 코드로 계산한다.
    /// 순서: 총을 들어 기울임 → 탄창이 빠져 떨어짐 → 새 탄창이 아래에서 올라와 꽂힘(총이 툭 들림)
    /// → 슬라이드를 당겼다 놓음(총이 툭) → 쏘는 자세로 돌아옴.
    /// 기본값은 권총(재장전 1.75초)의 소리에 맞춘 값이다.
    /// </summary>
    [Serializable]
    public class ReloadMotionTimeline
    {
        [Header("총 자세")]
        [Tooltip("재장전할 때 총을 옮기는 거리 (받침 기준, m). x = 오른쪽, y = 위, z = 앞")]
        [SerializeField] private Vector3 reloadOffset = new Vector3(-0.015f, 0.12f, 0.025f);

        [Tooltip("재장전할 때 총을 돌리는 각도 (총 자신의 축, 도). x 음수 = 총구가 들림, y 음수 = 총구가 왼쪽으로 돌아 옆면이 보임, z 음수 = 시계 방향으로 기울어 손잡이 밑이 화면 가운데로 옴")]
        [SerializeField] private Vector3 reloadEuler = new Vector3(-6f, -26f, -15f);

        [Tooltip("이 지점까지 재장전 자세로 들어간다")]
        [Range(0f, 1f)]
        [SerializeField] private float poseInEnd = 0.12f;

        [Tooltip("이 지점부터 끝까지 쏘는 자세로 돌아온다")]
        [Range(0f, 1f)]
        [SerializeField] private float poseOutStart = 0.8f;

        [Header("빠지는 탄창")]
        [Tooltip("탄창이 빠지기 시작하는 지점 (탄창 빠지는 딸깍 소리)")]
        [Range(0f, 1f)]
        [SerializeField] private float magReleaseAt = 0.095f;

        [Tooltip("이 지점까지 손잡이에서 미끄러져 나온다")]
        [Range(0f, 1f)]
        [SerializeField] private float magPullOutEnd = 0.14f;

        [Tooltip("미끄러져 나오는 거리 (m)")]
        [SerializeField] private float magPullOutDistance = 0.04f;

        [Tooltip("이 지점까지 화면 밖으로 떨어진다")]
        [Range(0f, 1f)]
        [SerializeField] private float magFallEnd = 0.3f;

        [Tooltip("떨어지는 거리 (m). 화면 밖으로 충분히 나가야 한다")]
        [SerializeField] private float magFallDistance = 0.35f;

        [Header("새 탄창")]
        [Tooltip("새 탄창이 아래에서 올라오기 시작하는 지점 (탄창 꺼내는 소리 뒤)")]
        [Range(0f, 1f)]
        [SerializeField] private float newMagRiseStart = 0.4f;

        [Tooltip("이 지점에 손잡이 입구에 닿는다")]
        [Range(0f, 1f)]
        [SerializeField] private float newMagRiseEnd = 0.58f;

        [Tooltip("올라오기 시작하는 곳 = 입구에서 화면 아래로 이 거리 (m)")]
        [SerializeField] private float newMagRiseDistance = 0.3f;

        [Tooltip("입구에서 기다릴 때 아직 덜 들어간 길이 (m)")]
        [SerializeField] private float newMagEntranceDepth = 0.045f;

        [Tooltip("밀어 넣기 시작하는 지점")]
        [Range(0f, 1f)]
        [SerializeField] private float magInsertStart = 0.6f;

        [Tooltip("끝까지 꽂히는 지점 (탄창 넣는 딸깍 소리)")]
        [Range(0f, 1f)]
        [SerializeField] private float magSeatedAt = 0.634f;

        [Tooltip("새 탄창(산탄총은 탄 한 발)을 넣는 동작을 이 횟수만큼 되풀이한다. '올라오기 시작'부터 '다 꽂힘'까지를 나눠 쓴다")]
        [Range(1, 8)]
        [SerializeField] private int insertRepeats = 1;

        [Header("슬라이드")]
        [Tooltip("슬라이드를 당기기 시작하는 지점 (장전 소리의 처음)")]
        [Range(0f, 1f)]
        [SerializeField] private float slideBackStart = 0.75f;

        [Tooltip("이 지점에 끝까지 당겨진다")]
        [Range(0f, 1f)]
        [SerializeField] private float slideBackEnd = 0.84f;

        [Tooltip("슬라이드를 놓는 지점")]
        [Range(0f, 1f)]
        [SerializeField] private float slideReleaseAt = 0.925f;

        [Tooltip("슬라이드가 제자리로 철컥 돌아오는 지점 (장전 소리에서 가장 큰 소리)")]
        [Range(0f, 1f)]
        [SerializeField] private float slideHomeAt = 0.943f;

        [Header("툭 하는 충격 (탄창이 꽂힐 때·슬라이드가 돌아올 때)")]
        [Tooltip("충격이 이어지는 길이 (재장전 시간에 대한 비율)")]
        [Range(0.01f, 0.3f)]
        [SerializeField] private float joltDuration = 0.07f;

        [Tooltip("탄창이 꽂힐 때 총이 밀리는 거리 (m)")]
        [SerializeField] private Vector3 insertJoltOffset = new Vector3(0f, 0.012f, 0f);

        [Tooltip("탄창이 꽂힐 때 총이 도는 각도 (도)")]
        [SerializeField] private Vector3 insertJoltEuler = new Vector3(-5f, 0f, 2f);

        [Tooltip("슬라이드가 돌아올 때 총이 밀리는 거리 (m)")]
        [SerializeField] private Vector3 slideJoltOffset = new Vector3(0f, 0f, 0.01f);

        [Tooltip("슬라이드가 돌아올 때 총이 도는 각도 (도)")]
        [SerializeField] private Vector3 slideJoltEuler = new Vector3(3f, 0f, 0f);

        /// <summary>새 탄창(탄)이 손에 들려 있는 동안인지. 산탄총의 탄은 이때만 보인다.</summary>
        public bool IsInserting(float progress) => progress >= newMagRiseStart && progress < magSeatedAt;

        /// <summary>재장전 진행도(0~1)에서의 자세. 0과 1은 쉬는 자세와 같다.</summary>
        public ReloadMotionPose Evaluate(float progress)
        {
            float t = Mathf.Clamp01(progress);

            float poseIn = EaseOutCubic(Phase(t, 0f, poseInEnd));
            float poseOut = Mathf.SmoothStep(0f, 1f, Phase(t, poseOutStart, 1f));
            float poseWeight = poseIn * (1f - poseOut);

            float insertJolt = 0f;
            float insertSpan = magSeatedAt - newMagRiseStart;
            for (int i = 1; i <= insertRepeats; i++) { insertJolt += Jolt(t, newMagRiseStart + insertSpan * i / insertRepeats); }
            float slideJolt = Jolt(t, slideHomeAt);

            Vector3 gunOffset = reloadOffset * poseWeight + insertJoltOffset * insertJolt + slideJoltOffset * slideJolt;
            Vector3 gunEuler = reloadEuler * poseWeight + insertJoltEuler * insertJolt + slideJoltEuler * slideJolt;

            float magazineOut;
            float magazineDrop;
            if (t < newMagRiseStart)
            {
                // 빠지는 탄창: 축을 따라 미끄러져 나온 뒤 점점 빨라지며 화면 아래로 떨어진다.
                magazineOut = magPullOutDistance * EaseOutCubic(Phase(t, magReleaseAt, magPullOutEnd));
                float fall = Phase(t, magPullOutEnd, magFallEnd);
                magazineDrop = magFallDistance * fall * fall;
            }
            else
            {
                // 새 탄창: 아래에서 입구까지 올라와 잠깐 멈췄다가, 빠르게 밀려 들어간다.
                float local = t < magSeatedAt ? newMagRiseStart + Mathf.Repeat((t - newMagRiseStart) * insertRepeats, insertSpan) : t;
                float rise = EaseOutCubic(Phase(local, newMagRiseStart, newMagRiseEnd));
                float insert = Phase(local, magInsertStart, magSeatedAt);
                magazineOut = newMagEntranceDepth * (1f - insert * insert);
                magazineDrop = newMagRiseDistance * (1f - rise);
            }

            // 슬라이드: 부드럽게 당겼다가 놓으면 빠르게 돌아온다.
            float back = Mathf.SmoothStep(0f, 1f, Phase(t, slideBackStart, slideBackEnd));
            float home = Phase(t, slideReleaseAt, slideHomeAt);
            float slideBack = back * (1f - home * home);

            return new ReloadMotionPose(gunOffset, gunEuler, magazineOut, magazineDrop, slideBack);
        }

        /// <summary>그 지점에서 시작해 순식간에 커졌다가 서서히 사라지는 충격 (0~1).</summary>
        private float Jolt(float t, float at)
        {
            float s = Phase(t, at, at + joltDuration);
            if (s <= 0f || s >= 1f) { return 0f; }

            const float RiseFraction = 0.15f;
            if (s < RiseFraction) { return s / RiseFraction; }

            float fade = 1f - (s - RiseFraction) / (1f - RiseFraction);
            return fade * fade;
        }

        /// <summary>start~end 구간에서 t가 어디쯤인지 (0~1, 구간 밖은 끝값).</summary>
        private static float Phase(float t, float start, float end)
        {
            if (end <= start) { return t >= end ? 1f : 0f; }

            return Mathf.Clamp01((t - start) / (end - start));
        }

        private static float EaseOutCubic(float x)
        {
            float inverse = 1f - x;
            return 1f - inverse * inverse * inverse;
        }
    }
}
