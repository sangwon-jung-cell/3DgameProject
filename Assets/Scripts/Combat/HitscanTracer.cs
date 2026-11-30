using UnityEngine;

namespace Allike.Combat
{
    /// <summary>
    /// 히트스캔은 즉시 판정이라 화면에 아무 변화가 없다.
    /// 발사 방향으로 아주 짧게 가는 선을 띄워 '탄이 나갔다'는 것만 보여준다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public class HitscanTracer : MonoBehaviour
    {
        [Tooltip("선이 보이는 시간 (초). 길면 잔상처럼 보이고 짧으면 번쩍하고 만다")]
        [Min(0.01f)]
        [SerializeField] private float duration = 0.06f;

        private LineRenderer line;
        private float remaining;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.enabled = false;
        }

        /// <summary>두 지점을 잇는 선을 잠깐 띄운다.</summary>
        public void Show(Vector3 from, Vector3 to)
        {
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.enabled = true;
            remaining = duration;
        }

        private void Update()
        {
            if (!line.enabled) { return; }

            remaining -= Time.deltaTime;
            if (remaining <= 0f) { line.enabled = false; }
        }
    }
}
