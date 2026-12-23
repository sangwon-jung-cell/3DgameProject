using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Allike.Combat
{
    /// <summary>
    /// 히트스캔은 즉시 판정이라 화면에 아무 변화가 없다.
    /// 발사 방향으로 아주 짧게 가는 선을 띄워 '탄이 나갔다'는 것만 보여준다.
    /// 산탄총처럼 한 번에 여러 줄이 필요하면 자기 LineRenderer를 본뜬 선을 자식으로 더 만들어 돌려 쓴다.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public class HitscanTracer : MonoBehaviour
    {
        /// <summary>동시에 보일 수 있는 선의 최대 수 (산탄 8알 + 여유).</summary>
        private const int MaxLines = 12;

        [Tooltip("선이 보이는 시간 (초). 길면 잔상처럼 보이고 짧으면 번쩍하고 만다")]
        [Min(0.01f)]
        [SerializeField] private float duration = 0.06f;

        [Tooltip("총구에서 이만큼(m) 떨어진 곳부터 그린다. 눈앞의 굵은 선이 화면을 가리지 않게")]
        [Min(0f)]
        [SerializeField] private float startGap = 0.5f;

        private readonly List<LineRenderer> lines = new List<LineRenderer>();
        private readonly List<float> remaining = new List<float>();
        private int nextLine;

        private void Awake()
        {
            LineRenderer line = GetComponent<LineRenderer>();
            line.positionCount = 2;
            line.useWorldSpace = true;
            line.enabled = false;

            lines.Add(line);
            remaining.Add(0f);
        }

        /// <summary>두 지점을 잇는 선을 잠깐 띄운다. 이미 보이는 선이 있으면 다른 선을 쓴다 (모자라면 만든다).</summary>
        public void Show(Vector3 from, Vector3 to)
        {
            int index = PickLine();
            LineRenderer line = lines[index];
            line.SetPosition(0, Vector3.MoveTowards(from, to, Mathf.Min(startGap, Vector3.Distance(from, to) * 0.5f)));
            line.SetPosition(1, to);
            line.enabled = true;
            remaining[index] = duration;
        }

        private int PickLine()
        {
            for (int i = 0; i < lines.Count; i++)
            {
                if (!lines[i].enabled) { return i; }
            }

            if (lines.Count < MaxLines)
            {
                lines.Add(CreateCopyLine());
                remaining.Add(0f);
                return lines.Count - 1;
            }

            // 다 쓰고 있으면 돌아가며 덮어쓴다.
            nextLine = (nextLine + 1) % lines.Count;
            return nextLine;
        }

        /// <summary>처음 선(이 오브젝트의 LineRenderer)과 같은 모양의 선을 자식으로 만든다.</summary>
        private LineRenderer CreateCopyLine()
        {
            LineRenderer source = lines[0];
            var child = new GameObject($"{name}_Line{lines.Count}");
            child.layer = gameObject.layer;
            child.transform.SetParent(transform, false);

            LineRenderer copy = child.AddComponent<LineRenderer>();
            copy.sharedMaterial = source.sharedMaterial;
            copy.widthCurve = source.widthCurve;
            copy.widthMultiplier = source.widthMultiplier;
            copy.colorGradient = source.colorGradient;
            copy.numCapVertices = source.numCapVertices;
            copy.alignment = source.alignment;
            copy.textureMode = source.textureMode;
            copy.shadowCastingMode = ShadowCastingMode.Off;
            copy.receiveShadows = false;
            copy.positionCount = 2;
            copy.useWorldSpace = true;
            copy.enabled = false;
            return copy;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            for (int i = 0; i < lines.Count; i++)
            {
                if (!lines[i].enabled) { continue; }

                remaining[i] -= deltaTime;
                if (remaining[i] <= 0f) { lines[i].enabled = false; }
            }
        }
    }
}
