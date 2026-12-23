using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Allike.EditorTools.Mountain
{
    /// <summary>
    /// 산 맵의 나무·바위·쓰러진 나무(프리팹, 충돌 있음)와 고사리·풀·꽃덤불(지형 디테일, 충돌 없음)을 만든다.
    /// 잎의 법선은 실제 면 방향이 아니다: 밤이라 빛은 늘 손전등(아래·앞)에서 오므로, 나뭇잎은 아래쪽을 보게 해 올려다볼 때 밝다.
    /// </summary>
    internal static class MountainPlants
    {
        public const string Folder = "Assets/Prefabs/Mountain";
        public const int BigTreeCount = 5;
        public const int ThinTreeCount = 3;
        public const int RockCount = 3;

        private const int WalkableNever = 1;

        /// <summary>바위 가운데에서 가장 먼 끝까지 (m, 크기 1배일 때).</summary>
        public static float RockReach(int index) => RockSize(index) * 1.45f;

        private static float RockSize(int index) => 0.75f + index * 0.4f;

        public static GameObject BigTree(int index) => Load($"Tree_Mossy_{index + 1}");
        public static GameObject ThinTree(int index) => Load($"Tree_Thin_{index + 1}");
        public static GameObject Rock(int index) => Load($"Rock_Mossy_{index + 1}");
        public static GameObject Log => Load("Log_Mossy");
        public static GameObject ExitGate => Load("ExitGate");
        public static GameObject FernDetail => Load("Detail_Fern");
        public static GameObject FernSmallDetail => Load("Detail_FernSmall");
        public static GameObject GrassDetail => Load("Detail_Grass");
        public static GameObject BushDetail => Load("Detail_FlowerBush");

        private static string MeshPath(string name) => $"{Folder}/Meshes/Mesh_{name}.asset";

        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder + "/Meshes");
            AssetDatabase.Refresh();
            for (int i = 0; i < BigTreeCount; i++)
            {
                var random = new System.Random(1000 + i * 7);
                BuildTree($"Tree_Mossy_{i + 1}", random, Range(random, 11f, 14.5f), Range(random, 0.42f, 0.68f), true, i % 2 == 0);
            }

            for (int i = 0; i < ThinTreeCount; i++)
            {
                var random = new System.Random(2000 + i * 7);
                BuildTree($"Tree_Thin_{i + 1}", random, Range(random, 9f, 12f), Range(random, 0.15f, 0.24f), false, false);
            }

            for (int i = 0; i < RockCount; i++) { BuildRock($"Rock_Mossy_{i + 1}", 3000 + i * 11, RockSize(i)); }
            BuildLog();
            BuildExitGate();
            BuildFern("Detail_Fern", 4001, 10, 1.05f, 0.19f);
            BuildFern("Detail_FernSmall", 4002, 7, 0.6f, 0.12f);
            BuildGrass();
            BuildBush();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- 나무

        private static void BuildTree(string name, System.Random random, float height, float baseRadius, bool gnarled, bool flowers)
        {
            var wood = new MeshBuilder();
            var leaves = new MeshBuilder();

            // 줄기: 크게 한 번 휘고 잔 굽이가 더해진다.
            float sway = gnarled ? Range(random, 0.7f, 1.5f) : Range(random, 0.15f, 0.5f);
            float swayAngle = Range(random, 0f, Mathf.PI * 2f), phase = Range(random, 0f, 6f);
            var lean = new Vector3(Mathf.Cos(swayAngle), 0f, Mathf.Sin(swayAngle));
            Vector3 cross = Vector3.Cross(Vector3.up, lean);
            Vector3 TrunkAt(float h)
            {
                float t = h / height;
                return Vector3.up * h
                       + lean * (sway * (Mathf.Sin(t * 3.4f) * 0.9f + t * t * 0.8f))
                       + cross * (sway * 0.35f * (Mathf.Sin(t * 7f + phase) - Mathf.Sin(phase)));
            }

            float TrunkRadius(float h)
            {
                float t = Mathf.Clamp01(h / height);
                return baseRadius * (Mathf.Lerp(1f, 0.22f, Mathf.Pow(t, 0.85f)) + (gnarled ? 0.75f : 0.45f) * Mathf.Exp(-Mathf.Max(0f, h) / 0.45f));
            }

            const float BelowGround = -0.7f;
            var trunkHeights = new List<float>();
            for (float h = BelowGround; h < height;) { trunkHeights.Add(h); h += h < 1.6f ? 0.22f : 0.6f; }
            trunkHeights.Add(height);
            List<Vector3> trunk = trunkHeights.ConvertAll(h => TrunkAt(h));

            int lobes = random.Next(4, 7);
            float lobeSpin = Range(random, 0f, 6f);
            int noiseSeed = random.Next(1, 9999);
            float TrunkShape(int ring, float angle)
            {
                float h = trunkHeights[ring];
                float foot = Mathf.Exp(-Mathf.Max(0f, h) / 0.55f);
                float lobe = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(angle * lobes + lobeSpin), 1.6f);
                // 한 바퀴 돌면 같은 값이 되도록 원 위의 점으로 노이즈를 읽는다.
                float bump = MapNoise.WorldFbm(Mathf.Cos(angle) * 1.6f + h * 0.55f + 50f, Mathf.Sin(angle) * 1.6f + h * 0.4f + 50f, 1f, 3, noiseSeed);
                return 1f + bump * (gnarled ? 0.22f : 0.1f) + foot * (lobe * 0.7f - 0.2f);
            }

            wood.Tube(trunk, i => TrunkRadius(trunkHeights[i]), gnarled ? 16 : 9,
                i => Mathf.Lerp(0.5f, 1f, MapNoise.Smooth(0.4f, gnarled ? 5.5f : 3f, trunkHeights[i])), TrunkShape);

            // 뿌리: 밑동에서 구불구불 뻗어 땅속으로 들어간다. 비탈에서도 끝이 뜨지 않게 깊이 넣는다.
            int roots = gnarled ? random.Next(5, 8) : 3;
            for (int r = 0; r < roots; r++)
            {
                float angle = (r + Range(random, -0.3f, 0.3f)) * Mathf.PI * 2f / roots;
                float length = gnarled ? Range(random, 1.3f, 2.4f) : Range(random, 0.6f, 1f);
                float thick = baseRadius * Range(random, 0.26f, 0.42f), wiggle = Range(random, 0f, 6f);
                var path = new List<Vector3>();
                for (int i = 0; i <= 9; i++)
                {
                    float t = i / 9f;
                    float a = angle + Mathf.Sin(t * 5f + wiggle) * 0.22f;
                    float y = Mathf.Lerp(baseRadius * 0.85f, 0.02f, Mathf.Pow(t, 0.42f)) + Mathf.Sin(t * 9f + wiggle) * 0.05f * (1f - t) - t * t * t * 0.6f;
                    path.Add(TrunkAt(0f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (baseRadius * 0.5f + length * t) + Vector3.up * y);
                }

                wood.Tube(path, i => Mathf.Lerp(thick, thick * 0.25f, i / 9f), 7, i => 0.8f);
            }

            // 가지: 줄기 중간부터 구부러지며 뻗고, 끝에 잎 뭉치가 달린다.
            int branches = gnarled ? random.Next(6, 9) : random.Next(3, 5);
            float firstBranch = gnarled ? 0.27f : 0.5f;
            for (int b = 0; b < branches; b++)
            {
                float t = Mathf.Lerp(firstBranch, 0.95f, (b + Range(random, 0f, 0.7f)) / branches);
                float h = t * height;
                float angle = b * 2.4f + Range(random, -0.5f, 0.5f) + swayAngle;
                float length = gnarled ? Mathf.Lerp(Range(random, 4.5f, 6.5f), 2f, t * t) : Range(random, 1.4f, 2.6f);
                float thick = TrunkRadius(h) * (gnarled ? Range(random, 0.42f, 0.6f) : 0.4f);
                BuildBranch(wood, leaves, random, TrunkAt(h), angle, Range(random, 15f, 55f), length, thick, gnarled ? 2 : 1, gnarled);
            }

            BuildLeafCluster(leaves, random, TrunkAt(height), 1.7f);
            BuildLeafCluster(leaves, random, TrunkAt(height * 0.93f), 1.9f);

            Mesh woodMesh = wood.Save(MeshPath(name + "_Wood"), true);
            Mesh leafMesh = leaves.Save(MeshPath(name + "_Leaves"), false);

            var root = new GameObject(name);
            AddPart(root.transform, "Wood", woodMesh, MountainMaterials.Bark, true);
            // 잎 그림자는 끈다: 손전등은 땅 가까이만 비추는데 잎까지 그림자를 그리면 비싸기만 하다.
            AddPart(root.transform, "Leaves", leafMesh, flowers ? MountainMaterials.LeavesFlower : MountainMaterials.Leaves, false);

            // 충돌: 휜 줄기를 따라 캡슐을 세운다. 탄·몸·NavMesh를 막는 건 이것뿐이고 뿌리와 잎은 지나간다.
            var colliders = new GameObject("Colliders").transform;
            colliders.SetParent(root.transform, false);
            for (float h = -0.4f; h < Mathf.Min(height - 1f, 7f); h += 1.5f)
            {
                Vector3 from = TrunkAt(h), to = TrunkAt(h + 1.5f);
                var part = new GameObject("Trunk");
                part.transform.SetParent(colliders, false);
                part.transform.localPosition = (from + to) * 0.5f;
                part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
                var capsule = part.AddComponent<CapsuleCollider>();
                capsule.radius = TrunkRadius(Mathf.Max(h + 0.75f, 0.9f)) * 1.02f;
                capsule.height = Vector3.Distance(from, to) + capsule.radius * 2f;
            }

            SavePrefab(root, name);
        }

        private static void BuildBranch(MeshBuilder wood, MeshBuilder leaves, System.Random random, Vector3 origin,
            float angle, float pitch, float length, float thick, int splits, bool gnarled)
        {
            const int Segments = 9;
            var path = new List<Vector3> { origin };
            float step = length / Segments;
            for (int i = 1; i <= Segments; i++)
            {
                // 고르게 휘지 않고 마디마다 방향이 바뀐다 → 늙은 나무처럼 비틀린다.
                angle += Range(random, -1f, 1f) * (gnarled ? 0.34f : 0.15f);
                pitch += Range(random, -1f, 1f) * (gnarled ? 19f : 8f) - (gnarled ? 3.2f : 0f);
                pitch = Mathf.Clamp(pitch, -14f, 72f);
                float p = pitch * Mathf.Deg2Rad;
                path.Add(path[i - 1] + new Vector3(Mathf.Cos(angle) * Mathf.Cos(p), Mathf.Sin(p), Mathf.Sin(angle) * Mathf.Cos(p)) * step);
            }

            wood.Tube(path, i => Mathf.Lerp(thick, thick * 0.16f, Mathf.Pow(i / (float)Segments, 0.8f)), splits > 1 ? 8 : 6);

            for (int s = 0; s < splits; s++)
            {
                int at = random.Next(3, Segments - 1);
                float side = (s % 2 == 0 ? 1f : -1f) * Range(random, 0.5f, 1f);
                BuildBranch(wood, leaves, random, path[at], angle + side, Range(random, 5f, 45f), length * Range(random, 0.35f, 0.5f), thick * 0.5f, 0, gnarled);
            }

            BuildLeafCluster(leaves, random, path[Segments], Range(random, 1.1f, 1.5f));
            BuildLeafCluster(leaves, random, path[Segments - 3] + Vector3.up * 0.25f, Range(random, 0.9f, 1.3f));
        }

        /// <summary>서로 엇갈린 잎 카드 3장.</summary>
        private static void BuildLeafCluster(MeshBuilder leaves, System.Random random, Vector3 center, float size)
        {
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(Range(random, -50f, 50f), Range(random, 0f, 360f), Range(random, -50f, 50f));
                Vector3 offset = new Vector3(Range(random, -0.4f, 0.4f), Range(random, -0.25f, 0.35f), Range(random, -0.4f, 0.4f)) * size;
                float scale = size * Range(random, 0.75f, 1.1f);
                leaves.Card(center + offset, turn * Vector3.right * scale, turn * Vector3.up * scale,
                    p => (Vector3.down * 0.8f + (p - center).normalized * 0.6f).normalized);
            }
        }

        // ---------------------------------------------------------------- 바위·쓰러진 나무

        private static void BuildRock(string name, int seed, float size)
        {
            var random = new System.Random(seed);
            var stretch = new Vector3(Range(random, 0.95f, 1.35f), Range(random, 0.65f, 0.9f), Range(random, 0.85f, 1.15f)) * size;
            const int Rings = 12, Sides = 18;
            var points = new Vector3[Rings + 1, Sides + 1];
            for (int i = 0; i <= Rings; i++)
            {
                float polar = i / (float)Rings * Mathf.PI;
                for (int j = 0; j <= Sides; j++)
                {
                    float around = j % Sides / (float)Sides * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around));
                    float bump = MapNoise.WorldFbm(dir.x * 1.4f + dir.y * 0.9f + 20f, dir.z * 1.4f - dir.y * 1.1f + 20f, 1f, 3, seed);
                    // 단계를 지어 깎인 면처럼 보이게 한다.
                    points[i, j] = Vector3.Scale(dir, stretch) * (0.86f + Mathf.Round(bump * 5f) / 5f * 0.22f + bump * 0.2f);
                }
            }

            var builder = new MeshBuilder();
            for (int i = 0; i <= Rings; i++)
            {
                for (int j = 0; j <= Sides; j++)
                {
                    Vector3 around = points[i, j == Sides ? 1 : j + 1] - points[i, j == 0 ? Sides - 1 : j - 1];
                    Vector3 down = points[Mathf.Min(i + 1, Rings), j] - points[Mathf.Max(i - 1, 0), j];
                    Vector3 p = points[i, j], normal = Vector3.Cross(around, down).normalized;
                    if (normal.sqrMagnitude < 0.5f) { normal = p.normalized; }
                    if (Vector3.Dot(normal, p) < 0f) { normal = -normal; }
                    builder.AddVertex(p, normal, new Vector2(normal.y * 0.46f + 0.5f, (p.x + p.z) * 0.55f));
                }
            }

            for (int i = 0; i < Rings; i++)
            {
                for (int j = 0; j < Sides; j++)
                {
                    int a = i * (Sides + 1) + j, c = a + Sides + 1;
                    builder.AddTriangle(a, a + 1, c);
                    builder.AddTriangle(a + 1, c + 1, c);
                }
            }

            Mesh mesh = builder.Save(MeshPath(name), true);
            var root = new GameObject(name);
            AddPart(root.transform, "Visual", mesh, MountainMaterials.Rock, true);
            var collider = root.AddComponent<MeshCollider>();
            collider.sharedMesh = mesh;
            collider.convex = true;
            NotWalkable(root);
            SavePrefab(root, name);
        }

        private static void BuildLog()
        {
            const string Name = "Log_Mossy";
            const float Length = 5f, Radius = 0.3f;
            const int Rings = 14;
            var path = new List<Vector3>();
            for (int i = 0; i <= Rings; i++)
            {
                float t = i / (float)Rings;
                path.Add(new Vector3((t - 0.5f) * Length, Radius * 0.8f + Mathf.Sin(t * 5f) * 0.05f, Mathf.Sin(t * 3f) * 0.14f));
            }

            var builder = new MeshBuilder();
            builder.Tube(path, i => i == 0 || i == Rings ? 0.02f : Mathf.Lerp(Radius, Radius * 0.72f, i / (float)Rings), 12, i => 0.85f,
                (i, a) => 1f + MapNoise.WorldFbm(Mathf.Cos(a) * 1.5f + i * 0.4f + 30f, Mathf.Sin(a) * 1.5f + 30f, 1f, 2, 55) * 0.2f);
            Mesh mesh = builder.Save(MeshPath(Name), true);

            var root = new GameObject(Name);
            AddPart(root.transform, "Visual", mesh, MountainMaterials.Bark, true);
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.direction = 0;
            capsule.center = new Vector3(0f, Radius * 0.8f, 0.05f);
            capsule.radius = Radius;
            capsule.height = Length;
            NotWalkable(root);
            SavePrefab(root, Name);
        }

        /// <summary>산길 입구에 서 있는 낡은 나무 문. 기둥 둘에 가로대, 양쪽에 등불. 통과할 수 있고 기둥만 충돌이 있다.</summary>
        private static void BuildExitGate()
        {
            const string Name = "ExitGate";
            const float HalfWidth = 2.3f, Height = 3.3f, PostRadius = 0.13f;
            var builder = new MeshBuilder();
            void Beam(Vector3 from, Vector3 to, float radius, int seed)
            {
                const int Steps = 6;
                var path = new List<Vector3>();
                for (int i = 0; i <= Steps; i++) { path.Add(Vector3.Lerp(from, to, i / (float)Steps)); }
                builder.Tube(path, i => i == 0 || i == Steps ? radius * 0.85f : radius, 8, null,
                    (i, a) => 1f + MapNoise.WorldFbm(Mathf.Cos(a) + i * 0.3f + 40f, Mathf.Sin(a) + 40f, 1f, 2, seed) * 0.16f);
            }

            Beam(new Vector3(-HalfWidth, -0.5f, 0f), new Vector3(-HalfWidth, Height, 0f), PostRadius, 61);
            Beam(new Vector3(HalfWidth, -0.5f, 0f), new Vector3(HalfWidth, Height, 0f), PostRadius, 62);
            Beam(new Vector3(-HalfWidth - 0.45f, Height - 0.2f, 0f), new Vector3(HalfWidth + 0.45f, Height - 0.12f, 0f), PostRadius * 0.9f, 63);
            Beam(new Vector3(-HalfWidth, Height - 0.75f, 0f), new Vector3(HalfWidth, Height - 0.72f, 0f), PostRadius * 0.6f, 64);
            Mesh mesh = builder.Save(MeshPath(Name), true);

            var root = new GameObject(Name);
            AddPart(root.transform, "Wood", mesh, MountainMaterials.Bark, true);

            // 가로대 사이에 매단 간판. 등불 빛을 받아 멀리서도 읽힌다.
            const float BoardThickness = 0.05f;
            var board = new MeshBuilder();
            var paint = new MeshBuilder();
            Matrix4x4 place = Matrix4x4.TRS(new Vector3(0f, Height - 0.46f, 0f), Quaternion.Euler(0f, 0f, -1.5f), Vector3.one);
            board.Box(place, new Vector3(1.7f, 0.5f, BoardThickness), 1.2f);
            MountainStructures.Lettering(paint, place, "EXIT", 0.3f, 0.05f, BoardThickness);
            AddPart(root.transform, "Board", board.Save(MeshPath(Name + "_Board"), true), MountainMaterials.Planks, true);
            AddPart(root.transform, "BoardPaint", paint.Save(MeshPath(Name + "_BoardPaint"), false), MountainMaterials.SignPaint, false);
            for (int side = -1; side <= 1; side += 2)
            {
                var post = root.AddComponent<CapsuleCollider>();
                post.center = new Vector3(side * HalfWidth, Height * 0.5f, 0f);
                post.radius = PostRadius;
                post.height = Height;

                GameObject lantern = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(lantern.GetComponent<Collider>());
                lantern.name = side < 0 ? "Lantern_L" : "Lantern_R";
                lantern.transform.SetParent(root.transform, false);
                lantern.transform.localPosition = new Vector3(side * (HalfWidth - 0.45f), Height - 1.05f, 0f);
                lantern.transform.localScale = new Vector3(0.17f, 0.26f, 0.17f);
                SetUpRenderer(lantern.GetComponent<MeshRenderer>(), MountainMaterials.Lantern, false);
            }

            // 등불은 둘이어도 빛은 하나로 모은다 (가볍게).
            var glow = new GameObject("Glow");
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = new Vector3(0f, Height - 1f, 0f);
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.68f, 0.34f);
            light.intensity = 22f;
            light.range = 15f;
            light.shadows = LightShadows.None;
            glow.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
            SavePrefab(root, Name);
        }

        // ---------------------------------------------------------------- 지형 디테일 (메시 하나, 충돌 없음)

        private static void BuildFern(string name, int seed, int fronds, float length, float halfWidth)
        {
            var random = new System.Random(seed);
            var builder = new MeshBuilder();
            for (int f = 0; f < fronds; f++)
            {
                float angle = (f + Range(random, -0.3f, 0.3f)) * Mathf.PI * 2f / fronds;
                float reach = length * Range(random, 0.8f, 1.15f), pitch = Range(random, 48f, 74f);
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var path = new List<Vector3> { direction * 0.02f - Vector3.up * 0.05f };
                const int Segments = 6;
                for (int i = 1; i <= Segments; i++)
                {
                    float p = Mathf.Lerp(pitch, -38f, i / (float)Segments) * Mathf.Deg2Rad;
                    path.Add(path[i - 1] + (direction * Mathf.Cos(p) + Vector3.up * Mathf.Sin(p)) * (reach / Segments));
                }

                builder.Frond(path, halfWidth * Range(random, 0.9f, 1.1f), halfWidth * 0.25f);
            }

            SaveDetail(name, builder, MountainMaterials.Fern);
        }

        private static void BuildGrass()
        {
            var builder = new MeshBuilder();
            for (int i = 0; i < 3; i++)
            {
                Vector3 right = Quaternion.Euler(0f, i * 60f + 15f, 0f) * Vector3.right;
                builder.Card(Vector3.up * 0.2f, right * 0.24f, Vector3.up * 0.22f, p => (Vector3.up * 0.7f + new Vector3(p.x, 0f, p.z) * 2.5f).normalized);
            }

            SaveDetail("Detail_Grass", builder, MountainMaterials.Grass);
        }

        /// <summary>길가의 보라색 꽃덤불.</summary>
        private static void BuildBush()
        {
            var random = new System.Random(5001);
            var builder = new MeshBuilder();
            var center = new Vector3(0f, 0.55f, 0f);
            for (int i = 0; i < 11; i++)
            {
                float angle = i * 2.4f, ring = Mathf.Sqrt(i / 11f) * 0.6f;
                var at = new Vector3(Mathf.Cos(angle) * ring, 0.3f + Range(random, 0f, 0.75f) * (1f - ring * 0.6f), Mathf.Sin(angle) * ring);
                Quaternion turn = Quaternion.Euler(Range(random, -35f, 35f), Range(random, 0f, 360f), Range(random, -25f, 25f));
                float scale = Range(random, 0.38f, 0.55f);
                builder.Card(at, turn * Vector3.right * scale, turn * Vector3.up * scale, p => ((p - center).normalized + Vector3.up * 0.35f).normalized);
            }

            SaveDetail("Detail_FlowerBush", builder, MountainMaterials.LeavesFlower);
        }

        private static void SaveDetail(string name, MeshBuilder builder, Material material)
        {
            Mesh mesh = builder.Save(MeshPath(name), false);
            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            SetUpRenderer(root.AddComponent<MeshRenderer>(), material, false);
            SavePrefab(root, name);
        }

        // ---------------------------------------------------------------- 공통

        private static void AddPart(Transform parent, string name, Mesh mesh, Material material, bool shadows)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            SetUpRenderer(part.AddComponent<MeshRenderer>(), material, shadows);
        }

        public static void SetUpRenderer(MeshRenderer renderer, Material material, bool shadows)
        {
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private static void NotWalkable(GameObject root)
        {
            var modifier = root.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = WalkableNever;
        }

        private static void SavePrefab(GameObject root, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{Folder}/{name}.prefab");
            Object.DestroyImmediate(root);
        }

        private static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{name}.prefab");

        private static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
