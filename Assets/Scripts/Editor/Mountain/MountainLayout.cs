using System.Collections.Generic;
using UnityEngine;

namespace Allike.EditorTools.Mountain
{
    /// <summary>
    /// 산의 모양: 등산로가 어디로 지나가는지, 땅 높이가 얼마인지. 좌표는 (x, z) 미터, 원점은 남서쪽 구석이다.
    /// 북쪽(z 큰 쪽)이 높고 남쪽이 낮다. 북쪽에서 시작해 남쪽 끝으로 내려가면 탈출이다.
    /// 길은 주변보다 낮은 골을 따라 가고, 길과 길 사이는 능선이라 대부분 가파르다 → 길을 벗어나 가로지르기 어렵다.
    /// </summary>
    internal sealed class MountainLayout
    {
        public const float Size = 240f;
        public const float MaxHeight = 90f;

        /// <summary>흙길 반폭 (m).</summary>
        public const float TrailHalfWidth = 1.2f;

        /// <summary>한 칸 = 거리표 간격 (m).</summary>
        private const int FieldResolution = 481;

        private const float BaseHeight = 12f;
        private const float MountainDrop = 40f;
        private const float EdgeBand = 16f;
        private const int Seed = 20261222;

        public static readonly Vector2 Start = new Vector2(120f, 214f);
        public static readonly Vector2 Exit = new Vector2(104f, 10f);

        /// <summary>본길: 출발 → 탈출. 탈출 지점을 지나 맵 끝까지 이어져서 산을 빠져나가는 길처럼 보인다.</summary>
        private static readonly Vector2[] MainTrail =
        {
            Start, new Vector2(98f, 202f), new Vector2(76f, 186f), new Vector2(60f, 166f), new Vector2(66f, 144f),
            new Vector2(90f, 130f), new Vector2(118f, 124f), new Vector2(146f, 116f), new Vector2(166f, 98f), new Vector2(158f, 74f),
            new Vector2(134f, 60f), new Vector2(108f, 52f), new Vector2(94f, 34f), Exit, new Vector2(108f, 1f),
        };

        /// <summary>갈림길들. 첫 점과 (돌아오는 길은) 끝 점이 다른 길 위에 있다.</summary>
        private static readonly Vector2[][] SideTrails =
        {
            // 서쪽으로 내려가다 막다른 공터
            new[] { new Vector2(66f, 144f), new Vector2(44f, 130f), new Vector2(30f, 108f), new Vector2(34f, 82f), new Vector2(46f, 62f) },
            // 서쪽 길에서 갈라져 본길로 되돌아온다 (빙빙 돌게 하는 길)
            new[] { new Vector2(30f, 108f), new Vector2(54f, 100f), new Vector2(82f, 96f), new Vector2(106f, 104f), new Vector2(118f, 124f) },
            // 동쪽으로 다시 올라가는 막다른 길
            new[] { new Vector2(146f, 116f), new Vector2(172f, 126f), new Vector2(196f, 144f), new Vector2(204f, 170f), new Vector2(190f, 194f) },
            // 탈출구 근처에서 동쪽으로 빠지는 막다른 길
            new[] { new Vector2(158f, 74f), new Vector2(184f, 64f), new Vector2(206f, 46f), new Vector2(202f, 24f) },
        };

        /// <summary>둥근 공터 (자리, 반지름).</summary>
        private static readonly (Vector2 Center, float Radius)[] Clearings =
        {
            (Start, 6f), (Exit, 5f), (new Vector2(46f, 62f), 6f), (new Vector2(190f, 194f), 6.5f), (new Vector2(202f, 24f), 5.5f),
            (new Vector2(66f, 144f), 3.6f), (new Vector2(118f, 124f), 3.6f), (new Vector2(146f, 116f), 3.6f), (new Vector2(158f, 74f), 3.6f), (new Vector2(30f, 108f), 3.2f),
        };

        /// <summary>1m 간격으로 자른 길 하나.</summary>
        public sealed class Trail
        {
            public readonly List<Vector2> Points = new List<Vector2>();
            public readonly List<float> Heights = new List<float>();
        }

        public readonly List<Trail> Trails = new List<Trail>();

        public static IEnumerable<(string Name, Vector2 Position)> Markers()
        {
            yield return ("Start", Start);
            yield return ("Exit", Exit);
            yield return ("Junction_West", new Vector2(66f, 144f));
            yield return ("Junction_Center", new Vector2(118f, 124f));
            yield return ("Junction_East", new Vector2(146f, 116f));
            yield return ("Junction_South", new Vector2(158f, 74f));
            yield return ("Junction_WestLoop", new Vector2(30f, 108f));
            yield return ("DeadEnd_West", new Vector2(46f, 62f));
            yield return ("DeadEnd_NorthEast", new Vector2(190f, 194f));
            yield return ("DeadEnd_SouthEast", new Vector2(202f, 24f));
        }

        private readonly float[,] distances = new float[FieldResolution, FieldResolution];
        private readonly float[,] trailHeights = new float[FieldResolution, FieldResolution];

        public MountainLayout()
        {
            AddTrail(MainTrail);
            foreach (Vector2[] side in SideTrails) { AddTrail(side); }
            BuildFields();
        }

        /// <summary>가장 가까운 길(또는 공터)의 가운데까지 거리 (m). 공터 안은 길 위로 친다.</summary>
        public float TrailDistance(float x, float z) => Sample(distances, x, z);

        /// <summary>땅 높이 (m).</summary>
        public float HeightAt(float x, float z)
        {
            float distance = TrailDistance(x, z);
            float trail = Sample(trailHeights, x, z);

            float rough = MapNoise.WorldFbm(x, z, 19f, 4, Seed + 3) * 2.6f + MapNoise.WorldFbm(x, z, 5f, 2, Seed + 5) * 0.35f;
            float ridgeVariety = 0.95f + MapNoise.WorldFbm(x, z, 38f, 2, Seed + 9) * 0.8f;
            float bank = MapNoise.Smooth(1.6f, 6.5f, distance) * 1.5f;
            float ridge = MapNoise.Smooth(7f, 17f, distance) * 10f * Mathf.Max(0.35f, ridgeVariety);
            float natural = Mathf.Lerp(trail, MacroHeight(x, z), MapNoise.Smooth(6f, 24f, distance)) + rough + bank + ridge;

            float onTrail = trail + MapNoise.WorldFbm(x, z, 2.2f, 2, Seed + 7) * 0.09f - 0.12f * (1f - MapNoise.Smooth(0f, 1.6f, distance));
            float height = Mathf.Lerp(onTrail, natural, MapNoise.Smooth(TrailHalfWidth, 7f, distance));
            return Mathf.Clamp(height + EdgeWall(x, z, distance), 0f, MaxHeight);
        }

        /// <summary>맵 가장자리는 가파른 비탈로 막는다. 길이 닿는 곳(탈출구)은 비워 둔다.</summary>
        private static float EdgeWall(float x, float z, float trailDistance)
        {
            float edge = Mathf.Min(Mathf.Min(x, Size - x), Mathf.Min(z, Size - z));
            float wall = 1f - Mathf.Clamp01(edge / EdgeBand);
            return wall * wall * 17f * MapNoise.Smooth(3f, 9f, trailDistance);
        }

        private static float MacroHeight(float x, float z)
        {
            float slope = Mathf.Clamp01(z / Size);
            return BaseHeight + MountainDrop * (slope * 0.75f + slope * slope * 0.25f) + MapNoise.WorldFbm(x, z, 75f, 2, Seed) * 7f;
        }

        private void AddTrail(Vector2[] controls)
        {
            var trail = new Trail();
            for (int i = 0; i < controls.Length - 1; i++)
            {
                Vector2 p0 = controls[Mathf.Max(0, i - 1)], p1 = controls[i], p2 = controls[i + 1], p3 = controls[Mathf.Min(controls.Length - 1, i + 2)];
                int steps = Mathf.Max(2, Mathf.RoundToInt(Vector2.Distance(p1, p2)));
                for (int s = 0; s < steps; s++) { trail.Points.Add(CatmullRom(p0, p1, p2, p3, s / (float)steps)); }
            }

            trail.Points.Add(controls[controls.Length - 1]);

            // 잔 굽이를 더해 자로 그은 듯한 곡선을 깬다. 갈림길에서 어긋나지 않게 양 끝은 그대로 둔다.
            int count = trail.Points.Count;
            var bent = new List<Vector2>(count);
            for (int i = 0; i < count; i++)
            {
                Vector2 tangent = (trail.Points[Mathf.Min(i + 1, count - 1)] - trail.Points[Mathf.Max(i - 1, 0)]).normalized;
                float ends = Mathf.Clamp01(Mathf.Min(i, count - 1 - i) / 10f) * JunctionCalm(trail.Points[i]);
                float offset = MapNoise.WorldFbm(i * 1f, controls.Length * 37f, 15f, 2, Seed + 13) * 3.4f * ends;
                bent.Add(trail.Points[i] + new Vector2(-tangent.y, tangent.x) * offset);
            }

            trail.Points.Clear();
            trail.Points.AddRange(bent);

            // 길 높이 = 산 높이를 길을 따라 고르게 편 것 → 갑자기 가팔라지지 않는다.
            const int Window = 14;
            for (int i = 0; i < count; i++)
            {
                float sum = 0f, weight = 0f;
                for (int k = -Window; k <= Window; k++)
                {
                    Vector2 p = trail.Points[Mathf.Clamp(i + k, 0, count - 1)];
                    float w = Window + 1 - Mathf.Abs(k);
                    sum += MacroHeight(p.x, p.y) * w;
                    weight += w;
                }

                trail.Heights.Add(sum / weight);
            }

            PinEndToExistingTrail(trail, 0);
            PinEndToExistingTrail(trail, count - 1);
            Trails.Add(trail);
        }

        /// <summary>갈림길 가까이에선 길을 덜 흔든다 (두 길이 정확히 만나도록).</summary>
        private static float JunctionCalm(Vector2 point)
        {
            float nearest = float.MaxValue;
            foreach ((Vector2 center, float _) in Clearings) { nearest = Mathf.Min(nearest, Vector2.Distance(center, point)); }
            return Mathf.Clamp01((nearest - 2f) / 10f);
        }

        /// <summary>갈림길 끝이 이미 있는 길 위에 있으면 높이를 맞추고 30m에 걸쳐 풀어 준다.</summary>
        private void PinEndToExistingTrail(Trail trail, int end)
        {
            float best = 4f, height = 0f;
            foreach (Trail other in Trails)
            {
                for (int i = 0; i < other.Points.Count; i++)
                {
                    float d = Vector2.Distance(other.Points[i], trail.Points[end]);
                    if (d < best) { best = d; height = other.Heights[i]; }
                }
            }

            if (best >= 4f) { return; }

            float difference = height - trail.Heights[end];
            for (int i = 0; i < trail.Points.Count; i++)
            {
                trail.Heights[i] += difference * (1f - MapNoise.Smooth(0f, 30f, Mathf.Abs(i - end)));
            }
        }

        private void BuildFields()
        {
            float cell = Size / (FieldResolution - 1);
            for (int iz = 0; iz < FieldResolution; iz++)
            {
                for (int ix = 0; ix < FieldResolution; ix++)
                {
                    var p = new Vector2(ix * cell, iz * cell);
                    float nearestSquared = float.MaxValue, sum = 0f, weight = 0f;
                    foreach (Trail trail in Trails)
                    {
                        for (int i = 0; i < trail.Points.Count; i++)
                        {
                            float d = (trail.Points[i] - p).sqrMagnitude;
                            if (d < nearestSquared) { nearestSquared = d; }

                            float w = 1f / (d * d + 0.5f);
                            sum += trail.Heights[i] * w;
                            weight += w;
                        }
                    }

                    float distance = Mathf.Sqrt(nearestSquared);
                    foreach ((Vector2 center, float radius) in Clearings)
                    {
                        distance = Mathf.Min(distance, Mathf.Max(0f, Vector2.Distance(center, p) - radius + TrailHalfWidth));
                    }

                    distances[iz, ix] = distance;
                    trailHeights[iz, ix] = sum / weight;
                }
            }
        }

        private static float Sample(float[,] field, float x, float z)
        {
            float cell = Size / (FieldResolution - 1);
            float fx = Mathf.Clamp(x / cell, 0f, FieldResolution - 1.001f), fz = Mathf.Clamp(z / cell, 0f, FieldResolution - 1.001f);
            int ix = (int)fx, iz = (int)fz;
            float tx = fx - ix, tz = fz - iz;
            return Mathf.Lerp(Mathf.Lerp(field[iz, ix], field[iz, ix + 1], tx), Mathf.Lerp(field[iz + 1, ix], field[iz + 1, ix + 1], tx), tz);
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) + (3f * p1 - p0 - 3f * p2 + p3) * (t * t * t));
        }
    }
}
