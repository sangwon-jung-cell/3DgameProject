using System;
using Allike.Core;
using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 바라보는 쪽 가까이에 있는 것(IInteractable)을 하나 골라 두고, E를 누르면 쓴다.
    /// 정확히 겨누지 않아도 되게 화면 가운데에서 가장 가까운 것을 고른다. 벽·나무 뒤의 것은 고르지 않는다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerMover))]
    public class PlayerInteractor : MonoBehaviour
    {
        private const int HitCapacity = 16;

        [Tooltip("비워두면 같은 오브젝트의 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("눈에서 이 거리(m) 안의 것만 쓸 수 있다")]
        [Min(0.5f)]
        [SerializeField] private float reach = 2.8f;

        [Tooltip("화면 가운데에서 이 각도(°) 안에 있어야 고른다")]
        [Range(5f, 90f)]
        [SerializeField] private float maxAngle = 32f;

        [Tooltip("쓸 수 있는 것들의 레이어 (Pickup)")]
        [SerializeField] private LayerMask interactableMask;

        [Tooltip("사이를 막는 것들의 레이어 (Default)")]
        [SerializeField] private LayerMask obstacleMask = 1;

        private readonly Collider[] hits = new Collider[HitCapacity];
        private PlayerMover mover;
        private Health health;
        private IInteractable current;

        /// <summary>지금 띄울 안내 (없으면 null)와 쓸 수 있는지.</summary>
        public string Prompt { get; private set; }
        public bool CanUse { get; private set; }

        /// <summary>안내가 바뀌었다 (HUD).</summary>
        public event Action OnPromptChanged;

        /// <summary>무언가를 썼다 (줍는 소리).</summary>
        public event Action OnInteracted;

        private void Awake()
        {
            mover = GetComponent<PlayerMover>();
            health = GetComponent<Health>();
            if (inputReader == null) { inputReader = GetComponent<PlayerInputReader>(); }
        }

        private void Update()
        {
            bool canAct = inputReader != null && !inputReader.IsGameplayBlocked && (health == null || health.IsAlive);
            current = canAct ? FindBest() : null;
            if (current != null && inputReader.WasInteractPressedThisFrame && current.TryInteract(gameObject))
            {
                OnInteracted?.Invoke();
                current = null;
            }

            string prompt = null;
            bool canUse = false;
            if (current != null) { prompt = current.GetPrompt(gameObject, out canUse); }
            if (prompt == Prompt && canUse == CanUse) { return; }

            Prompt = prompt;
            CanUse = canUse;
            OnPromptChanged?.Invoke();
        }

        private IInteractable FindBest()
        {
            Vector3 eye = mover.EyePosition, look = mover.LookDirection;
            int count = Physics.OverlapSphereNonAlloc(eye, reach, hits, interactableMask, QueryTriggerInteraction.Collide);
            IInteractable best = null;
            float bestAngle = maxAngle;
            for (int i = 0; i < count; i++)
            {
                Vector3 center = hits[i].bounds.center;
                float angle = Vector3.Angle(look, center - eye);
                if (angle > bestAngle || Physics.Linecast(eye, center, obstacleMask, QueryTriggerInteraction.Ignore)) { continue; }

                var candidate = hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null) { continue; }

                best = candidate;
                bestAngle = angle;
            }

            return best;
        }
    }
}
