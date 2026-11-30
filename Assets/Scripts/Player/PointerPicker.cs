using UnityEngine;

namespace Allike.Player
{
    /// <summary>
    /// 화면 포인터가 가리키는 월드 지점을 찾는다.
    /// 이동(PlayerMover)과 조준(PlayerGunner)이 같은 방식으로 지점을 구하도록 한 곳에 모아둔다.
    /// </summary>
    public static class PointerPicker
    {
        /// <summary>카메라에서 바닥을 찾을 때 쏘는 레이의 최대 길이 (m).</summary>
        public const float PickRayDistance = 300f;

        /// <summary>
        /// 포인터 아래의 월드 지점을 구한다.
        /// </summary>
        /// <param name="camera">화면 좌표를 레이로 바꿀 카메라</param>
        /// <param name="screenPosition">픽셀 단위 포인터 위치</param>
        /// <param name="mask">레이가 맞출 레이어. 플레이어 자신은 제외해야 한다</param>
        /// <param name="worldPoint">맞은 지점</param>
        /// <returns>무언가에 맞았으면 true</returns>
        public static bool TryPickWorldPoint(Camera camera, Vector2 screenPosition, LayerMask mask, out Vector3 worldPoint)
        {
            worldPoint = Vector3.zero;

            if (camera == null) { return false; }

            Ray ray = camera.ScreenPointToRay(screenPosition);
            if (!Physics.Raycast(ray, out RaycastHit hit, PickRayDistance, mask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            worldPoint = hit.point;
            return true;
        }
    }
}
