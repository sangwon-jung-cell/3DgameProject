using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Allike.Player
{
    /// <summary>
    /// 1인칭 화면을 위한 플레이어 쪽 준비: 마우스 커서를 잠그고, 카메라를 가리는 내 몸을 숨긴다 (그림자까지).
    /// 커서도 여기서만 다룬다:
    /// - 일시정지·결과 화면이 열리면(SetUiOpen) 커서를 풀고 게임 조작을 막는다
    /// - 화면이 없는데 커서가 풀려 있으면(다른 창에 다녀온 경우 등) 게임 조작을 막고, 클릭하면 다시 잠근다 (OnCursorFreeChanged → "CLICK TO PLAY")
    /// 시선·사격·카메라 위치는 PlayerMover·PlayerGunner·FirstPersonCameraFollow가 맡는다.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerFirstPersonView : MonoBehaviour
    {
        [Tooltip("숨길 몸 렌더러 (그림자도 같이 사라진다). 비우면 이 오브젝트 자신의 Renderer. 자식 예광선·손에 든 총은 넣지 않는다")]
        [SerializeField] private Renderer[] bodyRenderers;

        [Tooltip("비워두면 같은 오브젝트의 PlayerInputReader. 커서가 풀려 있는 동안 게임 조작을 막는다")]
        [SerializeField] private PlayerInputReader inputReader;

        /// <summary>열린 화면이 막고 있음을 나타내는 표 (PlayerInputReader.AddBlock에 넘김).</summary>
        private readonly object uiBlockToken = new object();

        /// <summary>커서가 풀려 있어 막고 있음을 나타내는 표.</summary>
        private readonly object cursorBlockToken = new object();

        private bool isUiOpen;
        private bool isCursorFree;

        /// <summary>화면(일시정지 등)이 열려 있지 않은데 커서가 풀려 있어 클릭을 기다리는 중인지.</summary>
        public bool IsCursorFree => isCursorFree;

        /// <summary>커서가 풀려 클릭을 기다리는 상태가 바뀌었다 (HUD의 CLICK TO PLAY 안내).</summary>
        public event Action<bool> OnCursorFreeChanged;

        private void Awake()
        {
            if (bodyRenderers == null || bodyRenderers.Length == 0)
            {
                bodyRenderers = GetComponents<Renderer>();
            }

            if (inputReader == null) { inputReader = GetComponent<PlayerInputReader>(); }
        }

        private void OnEnable()
        {
            SetCursorLocked(true);
            SetBodyVisible(false);
        }

        private void OnDisable()
        {
            // 씬이 바뀌거나(타이틀 등) 꺼질 때 커서를 돌려준다. 몸도 다시 보이게 한다.
            SetCursorLocked(false);
            SetBodyVisible(true);
        }

        private void Update()
        {
            if (isUiOpen)
            {
                SetCursorFree(false);
                return;
            }

            bool free = Cursor.lockState != CursorLockMode.Locked;
            SetCursorFree(free);

            // 다른 창에 다녀오면 커서가 풀려 있다. 클릭하면 다시 잠근다. 그 클릭은 막혀 있어서 총이 나가지 않는다.
            if (free && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) { SetCursorLocked(true); }
        }

        /// <summary>일시정지·결과 화면을 열고 닫는다. 열려 있는 동안 커서가 보이고 이동·시선·사격이 막힌다.</summary>
        public void SetUiOpen(bool open)
        {
            if (open == isUiOpen) { return; }

            isUiOpen = open;
            if (inputReader != null)
            {
                if (open) { inputReader.AddBlock(uiBlockToken); }
                else { inputReader.RemoveBlock(uiBlockToken); }
            }

            SetCursorLocked(!open);
        }

        private void SetCursorFree(bool free)
        {
            if (free == isCursorFree) { return; }

            isCursorFree = free;
            if (inputReader != null)
            {
                if (free) { inputReader.AddBlock(cursorBlockToken); }
                else { inputReader.RemoveBlock(cursorBlockToken); }
            }

            OnCursorFreeChanged?.Invoke(free);
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>
        /// 그림자만 남기지 않는다: 그림자를 만드는 빛이 내 손전등뿐이라, 발밑을 비추면 다리 그림자가 검은 네모 두 개로 보인다.
        /// </summary>
        private void SetBodyVisible(bool visible)
        {
            if (bodyRenderers == null) { return; }

            foreach (Renderer body in bodyRenderers)
            {
                if (body == null) { continue; }
                body.enabled = visible;
            }
        }
    }
}
