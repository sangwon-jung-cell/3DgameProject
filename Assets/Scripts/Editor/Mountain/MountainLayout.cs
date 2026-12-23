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
        public const float Size = 340f;
        public const float MaxHeight = 110f;

        /// <summary>흙길 반폭 (m).</summary>
        public const float TrailHalfWidth = 1.2f;

        /// <summary>한 칸 = 거리표 간격 (m).</summary>
        private const int FieldResolution = 601;

        private const float BaseHeight = 12f;
        private const float MountainDrop = 56f;
        private const float EdgeBand = 16f;
        private const int Seed = 20261222;

        public static readonly Vector2 Start = new Vector2(176f, 312f);
        public static readonly Vector2 Exit = new Vector2(156f, 12f);

        // 갈림길
        private static readonly Vector2 West = new Vector2(66f, 210f);
        private static readonly Vector2 Center = new Vector2(178f, 220f);
        private static readonly Vector2 East = new Vector2(216f, 214f);
        private static readonly Vector2 OldTrailEnd = new Vector2(184f, 130f);
        private static readonly Vector2 HutFork = new Vector2(222f, 122f);
        private static readonly Vector2 HutLoop = new Vector2(284f, 96f);
        private static readonly Vector2 SouthWest = new Vector2(78f, 76f);
        private static readonly Vector2 SouthMerge = new Vector2(140f, 50f);

        // 막다른 길 끝의 볼거리
        public static readonly Vector2 Camp = new Vector2(36f, 128f);
        public static readonly Vector2 Lookout = new Vector2(252f, 294f);
        public static readonly Vector2 Hut = new Vector2(298f, 38f);
        public static readonly Vector2 Cairns = new Vector2(32f, 26f);

        /// <summary>본길: 출발 → 탈출 (약 790m). 탈출 지점을 지나 맵 끝까지 이어져서 산을 빠져나가는 길처럼 보인다.</summary>
        private static readonly Vector2[] MainTrail =
        {
            Start, new Vector2(140f, 304f), new Vector2(102f, 292f), new Vector2(66f, 272f), new Vector2(48f, 240f), West,
            new Vector2(102f, 202f), new Vector2(140f, 212f), Center, East, new Vector2(250f, 196f), new Vector2(272f, 166f),
            new Vector2(258f, 134f), HutFork, OldTrailEnd, new Vector2(148f, 138f), new Vector2(112f, 130f), new Vector2(84f, 108f),
            SouthWest, new Vector2(104f, 54f), SouthMerge, new Vector2(164f, 34f), Exit, new Vector2(158f, 1f),
        };

        /// <summary>갈림길들. 첫 점과 (돌아오는 길은) 끝 점이 다른 길 위에 있다.</summary>
        private static readonly Vector2[][] SideTrails =
        {
            // 서쪽 야영지 (막다른 길)
            new[] { West, new Vector2(40f, 192f), new Vector2(28f, 162f), Camp },
            // 옛길: 본길보다 130m쯤 짧지만 좀비가 모여 있다
            new[] { Center, new Vector2(170f, 196f), new Vector2(186f, 172f), new Vector2(174f, 150f), OldTrailEnd },
            // 북동쪽으로 다시 올라가는 전망대 (막다른 길)
            new[] { East, new Vector2(240f, 236f), new Vector2(264f, 262f), Lookout },
            // 남동쪽 산장 (막다른 길)
            new[] { HutFork, new Vector2(250f, 104f), HutLoop, new Vector2(308f, 70f), Hut },
            // 산장 길에서 갈라져 남쪽 본길로 이어지는 다른 길
            new[] { HutLoop, new Vector2(256f, 70f), new Vector2(220f, 60f), new Vector2(182f, 72f), SouthMerge },
            // 남서쪽 돌탑 (막다른 길)
            new[] { SouthWest, new Vector2(48f, 70f), new Vector2(26f, 50f), Cairns },
        };

        /// <summary>옛길의 번호 (Trails에서). 좀비가 모이는 곳을 정할 때 쓴다.</summary>
        public const int OldTrailIndex = 2;

        /// <summary>둥근 공터 (자리, 반지름).</summary>
        private static readonly (Vector2 Center, float Radius)[] Clearings =
        {
            (Start, 6f), (Exit, 5f), (Camp, 7f), (Lookout, 6.5f), (Hut, 7.5f), (Cairns, 6.5f),
            (West, 3.6f), (Center, 3.6f), (East, 3.6f), (OldTrailEnd, 3.6f), (HutFork, 3.6f), (HutLoop, 3.4f), (SouthWest, 3.6f), (SouthMerge, 3.6f),
        };

        /// <summary>갈림길 표지판 하나: 어디에 서 있고, 판마다 무슨 글자가 어느 길을 가리키는지.</summary>
        public readonly struct Sign
        {
            public readonly string Name;
            public readonly Vector2 At;
            public readonly bool Fallen;
            public readonly (string Text, Vector2 Toward, Vector2? DistanceTo)[] Boards;

            public Sign(string name, Vector2 at, bool fallen, params (string, Vector2, Vector2?)[] boards)
            {
                Name = name;
                At = at;
                Fallen = fallen;
                Boards = boards;
            }
        }

        /// <summary>갈림길마다 하나. 쓰러진 표지판(Fallen)은 방향을 못 믿으니 나침반을 봐야 한다.</summary>
        public static readonly Sign[] Signs =
        {
            new Sign("Start", Start, false, ("EXIT", new Vector2(140f, 304f), Exit)),
            new Sign("West", West, false, ("EXIT", new Vector2(102f, 202f), Exit), ("CAMPSITE", new Vector2(40f, 192f), Camp)),
            new Sign("Center", Center, false, ("EXIT", East, Exit), ("OLD TRAIL", new Vector2(170f, 196f), null), ("CLOSED", new Vector2(170f, 196f), null)),
            new Sign("East", East, false, ("EXIT", new Vector2(250f, 196f), Exit), ("LOOKOUT", new Vector2(240f, 236f), Lookout)),
            new Sign("HutFork", HutFork, false, ("EXIT", OldTrailEnd, Exit), ("RANGER HUT", new Vector2(250f, 104f), Hut)),
            new Sign("OldTrailEnd", OldTrailEnd, false, ("EXIT", new Vector2(148f, 138f), Exit), ("OLD TRAIL", new Vector2(174f, 150f), null)),
            new Sign("HutLoop", HutLoop, true, ("EXIT", new Vector2(256f, 70f), Exit), ("RANGER HUT", new Vector2(308f, 70f), Hut)),
            new Sign("SouthWest", SouthWest, false, ("EXIT", new Vector2(104f, 54f), Exit), ("CAIRNS", new Vector2(48f, 70f), Cairns)),
            new Sign("SouthMerge", SouthMerge, false, ("EXIT", new Vector2(164f, 34f), Exit), ("RANGER HUT", new Vector2(182f, 72f), Hut)),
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
            yield return ("Junction_West", West);
            yield return ("Junction_Center", Center);
            yield return ("Junction_East", East);
            yield return ("Junction_HutFork", HutFork);
            yield return ("Junction_OldTrailEnd", OldTrailEnd);
            yield return ("Junction_HutLoop", HutLoop);
            yield return ("Junction_SouthWest", SouthWest);
            yield return ("Junction_SouthMerge", SouthMerge);
            yield return ("DeadEnd_Camp", Camp);
            yield return ("DeadEnd_Lookout", Lookout);
            yield return ("DeadEnd_Hut", Hut);
            yield return ("DeadEnd_Cairns", Cairns);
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

        /// <summary>길을 따라 걸을 때 from에서 to까지 가장 짧은 길 (1m 간격 점들). 표지판의 거리와 시험용 봇이 쓴다.</summary>
        /// <param name="allowOldTrail">false면 옛길(지름길)은 빼고 찾는다</param>
        public List<Vector2> ShortestPath(Vector2 from, Vector2 to, bool allowOldTrail)
        {
            // 점마다 이웃 = 같은 길의 앞뒤 점 + 다른 길의 아주 가까운 점(갈림길).
            const float JunctionReach = 2.2f;
            var points = new List<Vector2>();
            var owners = new List<int>();
            for (int t = 0; t < Trails.Count; t++)
            {
                if (t == OldTrailIndex && !allowOldTrail) { continue; }
                foreach (Vector2 p in Trails[t].Points) { points.Add(p); owners.Add(t); }
            }

            int count = points.Count, start = Nearest(points, from), goal = Nearest(points, to);
            var cost = new float[count];
            var previous = new int[count];
            var done = new bool[count];
            for (int i = 0; i < count; i++) { cost[i] = float.MaxValue; previous[i] = -1; }
            cost[start] = 0f;
            for (int round = 0; round < count; round++)
            {
                int current = -1;
                for (int i = 0; i < count; i++)
                {
                    if (!done[i] && cost[i] < float.MaxValue && (current < 0 || cost[i] < cost[current])) { current = i; }
                }

                if (current < 0 || current == goal) { break; }

                done[current] = true;
                for (int i = 0; i < count; i++)
                {
                    if (done[i]) { continue; }

                    float step = Vector2.Distance(points[i], points[current]);
                    bool neighbour = owners[i] == owners[current] ? Mathf.Abs(i - current) == 1 : step < JunctionReach;
                    if (!neighbour || cost[current] + step >= cost[i]) { continue; }

                    cost[i] = cost[current] + step;
                    previous[i] = current;
                }
            }

            var path = new List<Vector2>();
            for (int i = goal; i >= 0; i = previous[i]) { path.Add(points[i]); }
            path.Reverse();
            return path;
        }

        public static float Length(List<Vector2> path)
        {
            float sum = 0f;
            for (int i = 1; i < path.Count; i++) { sum += Vector2.Distance(path[i], path[i - 1]); }
            return sum;
        }

        private static int Nearest(List<Vector2> points, Vector2 to)
        {
            int best = 0;
            for (int i = 1; i < points.Count; i++)
            {
                if ((points[i] - to).sqrMagnitude < (points[best] - to).sqrMagnitude) { best = i; }
            }

            return best;
        }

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

        /// <summary>산의 큰 모양만 본 높이 (지도판의 등고선용).</summary>
        public static float MacroHeightAt(float x, float z) => MacroHeight(x, z);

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
