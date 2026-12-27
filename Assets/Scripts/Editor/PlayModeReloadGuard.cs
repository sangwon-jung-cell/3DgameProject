using UnityEditor;

namespace Allike.EditorTools
{
    /// <summary>
    /// Play 중에는 코드를 다시 읽지 않게 막고, Play를 끄면 그때 밀린 것을 읽게 한다.
    /// Play 도중에 다시 읽으면 Awake에서 찾아 둔 것과 입력 상태가 비워져 NullReferenceException이 매 프레임 쏟아진다.
    /// .cs를 고쳤을 때뿐 아니라 MCP 플러그인이 스스로 업데이트될 때도 일어난다.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeReloadGuard
    {
        // 잠금은 횟수로 세므로 두 번 잠그지 않게 기억한다. 잠긴 동안엔 다시 읽지 않아 이 값도 지워지지 않는다.
        private static bool isLocked;

        static PlayModeReloadGuard()
        {
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        private static void HandlePlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.EnteredPlayMode && !isLocked)
            {
                EditorApplication.LockReloadAssemblies();
                isLocked = true;
            }
            else if (change == PlayModeStateChange.EnteredEditMode && isLocked)
            {
                isLocked = false;
                EditorApplication.UnlockReloadAssemblies();
            }
        }
    }
}
