using System.Collections.Generic;
using UnityEngine;

namespace Allike.Core
{
    /// <summary>
    /// 발소리가 바뀌는 바닥 영역 (예: 집 안 나무 마루). 콜라이더 없이 이 오브젝트 기준의 상자(size)로만 판정해
    /// 탄·이동·NavMesh에 끼지 않는다. FootstepEmitter가 걸음마다 발 위치가 들어 있는 영역을 찾아 그 소리를 쓴다.
    /// </summary>
    public class FootstepSurfaceArea : MonoBehaviour
    {
        private static readonly List<FootstepSurfaceArea> ActiveAreas = new List<FootstepSurfaceArea>();

        [Tooltip("이 영역 안에서 낼 발소리")]
        [SerializeField] private AudioClip[] stepSounds;

        [Tooltip("이 바닥 소리 크기 배율 (FootstepData의 크기에 곱함). 소리 파일마다 원래 크기가 달라 맞출 때 쓴다")]
        [Range(0f, 2f)]
        [SerializeField] private float volumeScale = 1f;

        [Tooltip("영역 크기 (이 오브젝트 기준, m). 가운데가 이 오브젝트 위치")]
        [SerializeField] private Vector3 size = new Vector3(7.5f, 3f, 7.5f);

        public IReadOnlyList<AudioClip> StepSounds => stepSounds;
        public float VolumeScale => volumeScale;

        /// <summary>Play 시작 때 도메인 리로드를 건너뛰는 설정이라, 지난 Play의 목록이 남지 않게 비운다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveAreas.Clear();
        }

        private void OnEnable() => ActiveAreas.Add(this);

        private void OnDisable() => ActiveAreas.Remove(this);

        /// <summary>그 위치가 들어 있는 영역 (소리가 있는 것만). 없으면 null.</summary>
        public static FootstepSurfaceArea Find(Vector3 worldPosition)
        {
            foreach (FootstepSurfaceArea area in ActiveAreas)
            {
                if (area.stepSounds != null && area.stepSounds.Length > 0 && area.Contains(worldPosition)) { return area; }
            }

            return null;
        }

        private bool Contains(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            Vector3 half = size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.8f, 0.55f, 0.25f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
