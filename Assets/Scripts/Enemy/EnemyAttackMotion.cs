using UnityEngine;

namespace Allike.Enemy
{
    /// <summary>
    /// 공격할 때 윗몸(머리·몸통·눈)을 허리를 축으로 앞으로 확 숙였다가 천천히 다시 세운다. 보여주기 전용.
    /// 애니메이터 없이 코드로 움직인다. 데미지는 EnemyAttacker가 휘두르는 순간 이미 넣었고, 이 모션은 그 순간에 시작한다.
    /// 머리·몸통 콜라이더도 같이 움직이므로 숙인 동안엔 머리 판정이 앞으로 나와 있다 (보이는 곳 = 맞는 곳).
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyAttacker))]
    public class EnemyAttackMotion : MonoBehaviour
    {
        [Tooltip("허리 축 (다리 꼭대기 높이). 머리·몸통·눈이 이 아래 자식으로 있어야 같이 숙여진다")]
        [SerializeField] private Transform upperBody;

        [Tooltip("앞으로 숙이는 최대 각도 (°)")]
        [SerializeField] private float lungeAngle = 35f;

        [Tooltip("숙일 때 허리를 앞으로 내미는 거리 (m)")]
        [SerializeField] private float lungeForward = 0.12f;

        [Tooltip("다 숙이는 데 걸리는 시간 (초). 짧을수록 '확' 덮친다")]
        [SerializeField] private float strikeDuration = 0.08f;

        [Tooltip("다 숙인 채 멈춰 있는 시간 (초)")]
        [SerializeField] private float holdDuration = 0.06f;

        [Tooltip("다시 서는 데 걸리는 시간 (초). 공격 간격(1.2초)보다 짧아야 다음 공격 전에 선다")]
        [SerializeField] private float recoverDuration = 0.3f;

        private EnemyAttacker attacker;
        private Quaternion restRotation;
        private Vector3 restPosition;

        /// <summary>모션이 시작된 뒤 흐른 시간 (초). 음수면 쉬는 중.</summary>
        private float elapsed = -1f;

        private float TotalDuration => strikeDuration + holdDuration + recoverDuration;

        private void Awake()
        {
            attacker = GetComponent<EnemyAttacker>();

            if (upperBody == null)
            {
                Debug.LogError($"[{nameof(EnemyAttackMotion)}] {name}: upperBody(허리 축)가 비어 있습니다. 공격 모션을 끕니다.", this);
                enabled = false;
                return;
            }

            restRotation = upperBody.localRotation;
            restPosition = upperBody.localPosition;
        }

        private void OnEnable()
        {
            if (attacker != null) { attacker.OnAttacked += Play; }
        }

        private void OnDisable()
        {
            if (attacker != null) { attacker.OnAttacked -= Play; }
            if (upperBody != null) { ApplyPose(0f); }
            elapsed = -1f;
        }

        /// <summary>처음부터 다시 숙인다. 모션 도중에 또 휘두르면(쿨다운이 짧을 때) 처음부터 다시 시작한다.</summary>
        private void Play()
        {
            elapsed = 0f;
        }

        private void Update()
        {
            if (elapsed < 0f) { return; }

            elapsed += Time.deltaTime;
            if (elapsed >= TotalDuration)
            {
                elapsed = -1f;
                ApplyPose(0f);
                return;
            }

            ApplyPose(EvaluateLean(elapsed));
        }

        /// <summary>시간 → 숙인 정도 (0 = 서 있음, 1 = 다 숙임). 확 숙이고(감속), 잠깐 멈췄다가, 부드럽게 선다.</summary>
        private float EvaluateLean(float time)
        {
            if (time < strikeDuration)
            {
                float t = time / strikeDuration;
                return 1f - (1f - t) * (1f - t);
            }

            time -= strikeDuration;
            if (time < holdDuration) { return 1f; }

            time -= holdDuration;
            return 1f - Mathf.SmoothStep(0f, 1f, time / recoverDuration);
        }

        private void ApplyPose(float lean)
        {
            // 로컬 X축으로 +회전하면 앞(+Z)으로 숙인다.
            upperBody.localRotation = restRotation * Quaternion.Euler(lungeAngle * lean, 0f, 0f);
            upperBody.localPosition = restPosition + Vector3.forward * (lungeForward * lean);
        }
    }
}
