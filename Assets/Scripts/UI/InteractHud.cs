using Allike.Player;
using TMPro;
using UnityEngine;

namespace Allike.UI
{
    /// <summary>앞에 쓸 수 있는 것이 있으면 화면 가운데 아래에 안내를 띄운다 ("[E] AMMO").</summary>
    [DisallowMultipleComponent]
    public class InteractHud : MonoBehaviour
    {
        private const string PlayerTag = "Player";
        private static readonly Color UsableColor = new Color(0.95f, 0.95f, 0.9f);
        private static readonly Color UnusableColor = new Color(0.62f, 0.64f, 0.66f);

        [SerializeField] private TMP_Text label;

        private PlayerInteractor interactor;

        private void Awake()
        {
            if (label == null) { label = GetComponent<TMP_Text>(); }

            GameObject player = GameObject.FindGameObjectWithTag(PlayerTag);
            interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
            if (label == null || interactor == null)
            {
                Debug.LogError($"[{nameof(InteractHud)}] {name}: 텍스트 또는 PlayerInteractor를 찾지 못했습니다.", this);
                enabled = false;
                return;
            }

            label.enabled = false;
        }

        private void OnEnable()
        {
            if (interactor != null) { interactor.OnPromptChanged += Refresh; }
        }

        private void OnDisable()
        {
            if (interactor != null) { interactor.OnPromptChanged -= Refresh; }
        }

        private void Refresh()
        {
            label.enabled = interactor.Prompt != null;
            if (interactor.Prompt == null) { return; }

            label.text = interactor.CanUse ? $"<color=#FFD75A>[E]</color>  {interactor.Prompt}" : interactor.Prompt;
            label.color = interactor.CanUse ? UsableColor : UnusableColor;
        }
    }
}
