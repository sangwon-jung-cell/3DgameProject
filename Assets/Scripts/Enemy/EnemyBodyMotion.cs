using Allike.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Allike.Enemy
{
    /// <summary>
    /// 좀비 몸의 움직임을 모두 코드로 만든다 (애니메이터 없음). 보여주기 전용이라 데미지·이동에는 관여하지 않는다.
    /// - 걷기: 다리를 번갈아 흔들고 윗몸을 뒤뚱거린다. 한쪽 다리는 덜 움직여 절뚝거린다
    /// - 공격: 윗몸을 앞으로 확 숙였다가 천천히 세운다 (EnemyAttacker가 휘두르는 순간 시작)
    /// - 맞음: 맞은 쪽에서 밀리듯 움찔한다. 머리를 맞으면 더 크게
    /// - 죽음: 맞은 방향으로 통째로 쓰러지고, 사라지기 직전에 땅속으로 가라앉는다
    /// 머리·몸통 콜라이더도 같이 움직이므로 보이는 곳 = 맞는 곳이다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(EnemyAttacker))]
    public class EnemyBodyMotion : MonoBehaviour
    {
        private const string LeftLegName = "Leg_L";
        private const string RightLegName = "Leg_R";
        private const string EyePrefix = "Eye_";
        private const string LeftArmName = "Arm_L";
        private const string RightArmName = "Arm_R";

        /// <summary>쓰러진 뒤 몸이 땅에 파묻히지 않게 띄우는 높이 (몸 두께의 절반쯤, m).</summary>
        private const float LyingLift = 0.17f;
        private const float GroundProbeHeight = 2f;
        private const float BodyLength = 1.7f;
        private const int GroundMask = 1;

        [Header("공격")]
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

        [Tooltip("다시 서는 데 걸리는 시간 (초). 공격 간격보다 짧아야 다음 공격 전에 선다")]
        [SerializeField] private float recoverDuration = 0.3f;

        [Header("걷기")]
        [Tooltip("가장 빠를 때 다리를 앞뒤로 흔드는 각도 (°)")]
        [SerializeField] private float legSwing = 34f;

        [Tooltip("두 걸음(좌우 한 번씩)에 나아가는 거리 (m)")]
        [Min(0.1f)]
        [SerializeField] private float strideLength = 2.1f;

        [Tooltip("걸을 때 윗몸이 좌우로 뒤뚱거리는 각도 (°)")]
        [SerializeField] private float swayAngle = 6f;

        [Tooltip("쫓아올 때 윗몸을 앞으로 기울이는 각도 (°)")]
        [SerializeField] private float chaseLean = 13f;

        [Header("팔")]
        [Tooltip("어슬렁거릴 때 팔이 늘어지는 각도 (°, 0 = 앞으로 뻗음)")]
        [SerializeField] private float armDroop = 66f;

        [Tooltip("때릴 때 팔을 내리치는 각도 (°)")]
        [SerializeField] private float armStrike = 34f;

        [Header("맞음·죽음")]
        [Tooltip("몸통을 맞았을 때 뒤로 밀리는 각도 (°). 머리는 두 배")]
        [SerializeField] private float flinchAngle = 13f;

        [Tooltip("움찔한 뒤 돌아오는 빠르기")]
        [SerializeField] private float flinchRecovery = 7f;

        [Tooltip("쓰러지는 데 걸리는 시간 (초)")]
        [Min(0.05f)]
        [SerializeField] private float fallDuration = 0.65f;

        [Tooltip("사라지기 직전 땅속으로 가라앉는 시간 (초)")]
        [Min(0.05f)]
        [SerializeField] private float sinkDuration = 1.2f;

        private EnemyAttacker attacker;
        private EnemyBrain brain;
        private Health health;
        private Transform leftLeg, rightLeg;
        private Vector3 leftLegRest, rightLegRest;
        private float legHalfLength;
        private Transform leftArm, rightArm;
        private Vector3 leftShoulder, rightShoulder;
        private Quaternion leftArmRest, rightArmRest;
        private float armHalfLength;
        private Quaternion restRotation;
        private Vector3 restPosition;
        private float walkPhase;
        private float walkWeight;
        private float leanWeight;
        private float limp;
        private Vector2 flinch;

        /// <summary>공격 모션이 시작된 뒤 지난 시간 (초). 음수면 쉬는 중.</summary>
        private float attackElapsed = -1f;

        private float deadTime = -1f;
        private Vector3 deathFeet;
        private Quaternion deathRotation;
        private Vector3 fallAxis;
        private float fallAngle;
        private float feetToRoot;

        private float AttackDuration => strikeDuration + holdDuration + recoverDuration;

        private void Awake()
        {
            attacker = GetComponent<EnemyAttacker>();
            brain = GetComponent<EnemyBrain>();
            health = GetComponent<Health>();
            leftLeg = transform.Find(LeftLegName);
            rightLeg = transform.Find(RightLegName);
            if (upperBody == null || leftLeg == null || rightLeg == null)
            {
                Debug.LogError($"[{nameof(EnemyBodyMotion)}] {name}: 허리 축 또는 다리({LeftLegName}·{RightLegName})가 없습니다. 몸 움직임을 끕니다.", this);
                enabled = false;
                return;
            }

            restRotation = upperBody.localRotation;
            restPosition = upperBody.localPosition;
            leftLegRest = leftLeg.localPosition;
            rightLegRest = rightLeg.localPosition;
            legHalfLength = leftLeg.localScale.y * 0.5f;
            leftArm = upperBody.Find(LeftArmName);
            rightArm = upperBody.Find(RightArmName);
            if (leftArm != null && rightArm != null)
            {
                armHalfLength = leftArm.localScale.z * 0.5f;
                leftArmRest = leftArm.localRotation;
                rightArmRest = rightArm.localRotation;
                leftShoulder = leftArm.localPosition + leftArmRest * (Vector3.back * armHalfLength);
                rightShoulder = rightArm.localPosition + rightArmRest * (Vector3.back * armHalfLength);
            }


            var agent = GetComponent<NavMeshAgent>();
            feetToRoot = (agent != null ? agent.baseOffset : 1f) * transform.localScale.y;

            // 여럿이 발맞춰 걷지 않게 박자와 절뚝거림을 흩뜨린다.
            walkPhase = Random.value * Mathf.PI * 2f;
            limp = Random.Range(0.45f, 0.95f);
        }

        private void OnEnable()
        {
            attacker.OnAttacked += HandleAttacked;
            health.OnDamaged += HandleDamaged;
            health.OnDied += HandleDied;
        }

        private void OnDisable()
        {
            attacker.OnAttacked -= HandleAttacked;
            health.OnDamaged -= HandleDamaged;
            health.OnDied -= HandleDied;
        }

        private void HandleAttacked() => attackElapsed = 0f;

        private void HandleDamaged(float amount)
        {
            DamageInfo hit = health.LastHit;
            Vector3 push = PushDirection(hit);
            float strength = flinchAngle * (hit.Part == BodyPart.Head ? 2f : 1f);

            // x = 앞뒤로 젖힘, y = 옆으로 젖힘 (몸 기준).
            Vector3 local = transform.InverseTransformDirection(push);
            flinch += new Vector2(local.z, -local.x) * strength;
            flinch = Vector2.ClampMagnitude(flinch, flinchAngle * 2.5f);
        }

        /// <summary>공격이 밀어낸 수평 방향. 어디서 왔는지 모르면 뒤로.</summary>
        private Vector3 PushDirection(DamageInfo hit)
        {
            Vector3 push = hit.Source.HasValue ? transform.position - hit.Source.Value : -transform.forward;
            push.y = 0f;
            return push.sqrMagnitude > 0.0001f ? push.normalized : -transform.forward;
        }

        private void HandleDied()
        {
            deadTime = 0f;
            foreach (Transform part in upperBody)
            {
                // 눈빛이 꺼지면 어둠 속에서도 죽은 것을 알 수 있다.
                if (part.name.StartsWith(EyePrefix)) { part.gameObject.SetActive(false); }
            }

            deathFeet = transform.position + Vector3.down * feetToRoot;
            deathRotation = transform.rotation;
            Vector3 direction = PushDirection(health.LastHit);
            fallAxis = Vector3.Cross(Vector3.up, direction);

            // 비탈에서는 땅의 기울기에 맞춰 눕는다.
            float drop = 0f;
            Vector3 head = deathFeet + direction * BodyLength * transform.localScale.y;
            if (Physics.Raycast(head + Vector3.up * GroundProbeHeight, Vector3.down, out RaycastHit ground, GroundProbeHeight * 2f, GroundMask, QueryTriggerInteraction.Ignore))
            {
                drop = Mathf.Atan2(deathFeet.y - ground.point.y, BodyLength) * Mathf.Rad2Deg;
            }

            fallAngle = 90f + Mathf.Clamp(drop, -40f, 40f);
        }

        private void LateUpdate()
        {
            if (deadTime >= 0f) { TickDeath(); }
            else { TickAlive(Time.deltaTime); }
        }

        private void TickAlive(float deltaTime)
        {
            float speed = brain.GroundSpeed;
            walkPhase += speed / strideLength * Mathf.PI * 2f * deltaTime;
            walkWeight = Mathf.MoveTowards(walkWeight, Mathf.Clamp01(speed / 2.5f), deltaTime * 5f);
            bool isHunting = brain.State == EnemyState.Chase || brain.State == EnemyState.Attack;
            leanWeight = Mathf.MoveTowards(leanWeight, isHunting ? 1f : 0f, deltaTime * 3f);
            flinch = Vector2.Lerp(flinch, Vector2.zero, 1f - Mathf.Exp(-flinchRecovery * deltaTime));

            float swing = Mathf.Sin(walkPhase) * legSwing * walkWeight;
            SwingLeg(leftLeg, leftLegRest, swing);
            SwingLeg(rightLeg, rightLegRest, -swing * limp);

            if (attackElapsed >= 0f)
            {
                attackElapsed += deltaTime;
                if (attackElapsed >= AttackDuration) { attackElapsed = -1f; }
            }

            float lunge = attackElapsed >= 0f ? EvaluateLunge(attackElapsed) : 0f;
            float sway = Mathf.Sin(walkPhase) * swayAngle * walkWeight + Mathf.Sin(Time.time * 0.9f + limp * 10f) * 1.5f;
            var pose = Quaternion.Euler(lungeAngle * lunge + chaseLean * leanWeight + flinch.x, 0f, sway + flinch.y);
            // 어슬렁거릴 땐 늘어뜨린 팔이 걸음에 흔들리고, 쫓을 땐 앞으로 뻗어 허우적거린다.
            float droop = Mathf.Lerp(armDroop, 0f, leanWeight) + armStrike * lunge;
            float dangle = Mathf.Lerp(swing * 0.4f, Mathf.Sin(Time.time * 5.3f + limp * 9f) * 7f, leanWeight);
            SwingArm(leftArm, leftShoulder, leftArmRest, droop + dangle);
            SwingArm(rightArm, rightShoulder, rightArmRest, droop * (0.86f + limp * 0.16f) - dangle);

            float bob = Mathf.Abs(Mathf.Cos(walkPhase)) * 0.035f * walkWeight;
            upperBody.localRotation = restRotation * pose;
            upperBody.localPosition = restPosition + new Vector3(0f, bob - 0.035f * walkWeight, lungeForward * lunge);
        }

        private void SwingArm(Transform arm, Vector3 shoulder, Quaternion rest, float angle)
        {
            if (arm == null) { return; }

            Quaternion turn = Quaternion.Euler(angle, 0f, 0f) * rest;
            arm.localRotation = turn;
            arm.localPosition = shoulder + turn * (Vector3.forward * armHalfLength);
        }

        /// <summary>다리를 엉덩이(다리 꼭대기)를 축으로 앞뒤로 흔든다.</summary>
        private void SwingLeg(Transform leg, Vector3 rest, float angle)
        {
            Quaternion turn = Quaternion.Euler(-angle, 0f, 0f);
            Vector3 hip = rest + Vector3.up * legHalfLength;
            leg.localPosition = hip + turn * (Vector3.down * legHalfLength);
            leg.localRotation = turn;
        }

        /// <summary>숙인 정도 (0 = 선 자세, 1 = 다 숙임).</summary>
        private float EvaluateLunge(float time)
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

        private void TickDeath()
        {
            deadTime += Time.deltaTime;

            // 처음엔 천천히, 갈수록 빠르게 넘어가다 바닥에서 한 번 살짝 튄다.
            float t = Mathf.Clamp01(deadTime / fallDuration);
            float fall = t < 0.86f ? Mathf.Pow(t / 0.86f, 2.2f) : 1f - Mathf.Sin((t - 0.86f) / 0.14f * Mathf.PI) * 0.045f;
            Quaternion turn = Quaternion.AngleAxis(fallAngle * fall, fallAxis);

            float sinkStart = brain.Stats.DespawnDelay - sinkDuration;
            float sink = Mathf.Clamp01((deadTime - sinkStart) / sinkDuration) * 0.6f;
            Vector3 lift = Vector3.up * (LyingLift * transform.localScale.y * fall - sink);
            transform.SetPositionAndRotation(deathFeet + lift + turn * (Vector3.up * feetToRoot), turn * deathRotation);

            // 넘어지며 다리와 허리가 풀린다.
            SwingLeg(leftLeg, leftLegRest, 14f * t);
            SwingLeg(rightLeg, rightLegRest, -9f * t);
            SwingArm(leftArm, leftShoulder, leftArmRest, Mathf.Lerp(0f, armDroop * 0.5f, t));
            SwingArm(rightArm, rightShoulder, rightArmRest, Mathf.Lerp(0f, armDroop * 1.1f, t));
            upperBody.localRotation = Quaternion.Slerp(upperBody.localRotation, restRotation * Quaternion.Euler(-7f, 0f, 9f), t * 0.2f);
        }
    }
}
