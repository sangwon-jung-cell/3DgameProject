using System.Collections.Generic;
using System.IO;
using Allike.Stage;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Allike.EditorTools.Mountain
{
    /// <summary>
    /// 사람이 만든 것들: 갈림길 표지판, 출발점 지도판, 막다른 길 끝의 볼거리(야영지·전망대·산장·돌탑).
    /// 볼거리마다 줍는 물건을 놓을 자리도 알려 준다 → 막다른 길로 돌아갈 이유가 된다.
    /// </summary>
    internal static class MountainStructures
    {
        private const string SignFolder = "Assets/Scenes/Mountain/Signs";
        private const string CairnStonePrefix = "Mesh_Rock_Mossy_";

        /// <summary>표지판 글씨 높이와 획 굵기 (m). 손전등으로 5m쯤에서 읽힌다.</summary>
        private const float LetterHeight = 0.13f, LetterStroke = 0.021f;

        public static void BuildAll(MountainLayout layout)
        {
            MountainTextures.TrailMapBoard(layout);
            MountainMaterials.BuildTrailMap();
            BuildMapBoard();
            BuildTent();
            BuildCampfire();
            BuildCrate();
            BuildBench();
            BuildRailing();
            BuildHut();
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- 표지판

        /// <summary>갈림길마다 기둥 하나에 화살표 판을 단다. 판은 실제로 그 길 쪽을 가리킨다.</summary>
        public static void PlaceSigns(MountainLayout layout, System.Func<float, float, float> groundAt, Transform parent)
        {
            Directory.CreateDirectory(SignFolder);
            Transform group = new GameObject("Signs").transform;
            group.SetParent(parent, false);
            foreach (MountainLayout.Sign sign in MountainLayout.Signs)
            {
                Vector2 at = sign.At + ClearSide(layout, sign.At) * 2.5f;
                GameObject post = BuildSign(layout, sign, at);
                post.transform.SetParent(group, false);
                post.transform.position = new Vector3(at.x, groundAt(at.x, at.y), at.y);
                if (sign.Fallen) { post.transform.SetPositionAndRotation(post.transform.position + Vector3.up * 0.16f, Quaternion.Euler(83f, 205f, 0f)); }
            }
        }

        /// <summary>갈림길 가운데에서 어느 길도 지나가지 않는 가장 넓은 쪽. 표지판이 길을 막지 않게 거기 세운다.</summary>
        private static Vector2 ClearSide(MountainLayout layout, Vector2 center)
        {
            var angles = new List<float>();
            foreach (MountainLayout.Trail trail in layout.Trails)
            {
                foreach (Vector2 p in trail.Points)
                {
                    float d = Vector2.Distance(p, center);
                    if (d > 5.5f && d < 6.6f) { angles.Add(Mathf.Atan2(p.y - center.y, p.x - center.x)); }
                }
            }

            angles.Sort();
            float best = 0f, widest = -1f;
            for (int i = 0; i < angles.Count; i++)
            {
                float next = i + 1 < angles.Count ? angles[i + 1] : angles[0] + Mathf.PI * 2f;
                if (next - angles[i] > widest) { widest = next - angles[i]; best = (angles[i] + next) * 0.5f; }
            }

            return new Vector2(Mathf.Cos(best), Mathf.Sin(best));
        }

        private static GameObject BuildSign(MountainLayout layout, MountainLayout.Sign sign, Vector2 at)
        {
            // 판은 눈높이(1.6m) 둘레에 띄엄띄엄 단다. 높거나 붙어 있으면 앞쪽 판이 뒤쪽 판의 글씨를 가린다.
            const float PostHeight = 2.4f, BoardHeight = 0.27f, BoardGap = 0.42f, Thick = 0.04f;
            var wood = new MeshBuilder();
            var paint = new MeshBuilder();
            wood.Box(Matrix4x4.Translate(Vector3.up * (PostHeight * 0.5f - 0.2f)), new Vector3(0.12f, PostHeight + 0.4f, 0.12f), 0.8f);

            for (int i = 0; i < sign.Boards.Length; i++)
            {
                (string text, Vector2 toward, Vector2? distanceTo) = sign.Boards[i];
                if (distanceTo.HasValue)
                {
                    float meters = MountainLayout.Length(layout.ShortestPath(sign.At, distanceTo.Value, false));
                    text += $" {Mathf.RoundToInt(meters / 10f) * 10}M";
                }

                // 판의 +x가 가리키는 쪽. 기둥은 판의 뒤쪽 끝에 있고, 글씨는 기둥을 지난 곳부터 쓴다 → 뒤에서 봐도 안 가린다.
                const float Back = -0.17f, TextStart = 0.13f, Tip = 0.17f, Near = 0.06f, Far = Near + Thick, HalfHeight = BoardHeight * 0.5f;
                Vector2 direction = (toward - at).normalized;
                float front = TextStart + StrokeFont.Width(text, LetterHeight) + 0.06f;
                Matrix4x4 place = Matrix4x4.TRS(Vector3.up * (PostHeight - 0.24f - i * BoardGap), Quaternion.LookRotation(new Vector3(-direction.y, 0f, direction.x)), Vector3.one);
                Vector3[] Outline(float z) => new[]
                {
                    place.MultiplyPoint3x4(new Vector3(Back, -HalfHeight, z)), place.MultiplyPoint3x4(new Vector3(front, -HalfHeight, z)),
                    place.MultiplyPoint3x4(new Vector3(front + Tip, 0f, z)), place.MultiplyPoint3x4(new Vector3(front, HalfHeight, z)),
                    place.MultiplyPoint3x4(new Vector3(Back, HalfHeight, z)),
                };

                Vector3[] near = Outline(Near), far = Outline(Far);
                Vector3 outward = place.MultiplyVector(Vector3.forward), middle = place.MultiplyPoint3x4(new Vector3((Back + front) * 0.5f, 0f, Near));
                wood.Polygon(far, outward, p => PlankUv(place, p));
                wood.Polygon(near, -outward, p => PlankUv(place, p));
                for (int k = 0; k < near.Length; k++)
                {
                    int n = (k + 1) % near.Length;
                    Vector3 edge = Vector3.Cross(near[n] - near[k], outward).normalized;
                    if (Vector3.Dot(edge, (near[k] + near[n]) * 0.5f - middle) < 0f) { edge = -edge; }
                    wood.Polygon(new[] { near[k], near[n], far[n], far[k] }, edge, p => PlankUv(place, p));
                }

                // 글씨는 양쪽에서 똑바로 읽히게 한쪽은 좌우를 뒤집어 놓는다.
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = side > 0 ? Far + 0.003f : Near - 0.003f, mirror = side > 0 ? -1f : 1f;
                    var center = new Vector3((TextStart + front) * 0.5f, 0f, z);
                    foreach ((Vector2 a, Vector2 b) in StrokeFont.Lines(text, LetterHeight))
                    {
                        Ribbon(paint, place, center + new Vector3(a.x * mirror, a.y, 0f), center + new Vector3(b.x * mirror, b.y, 0f), outward * side);
                    }
                }
            }

            var root = new GameObject("Sign_" + sign.Name);
            Part(root.transform, "Wood", wood.Save($"{SignFolder}/Mesh_Sign_{sign.Name}_Wood.asset", true), MountainMaterials.Planks, true);
            Part(root.transform, "Paint", paint.Save($"{SignFolder}/Mesh_Sign_{sign.Name}_Paint.asset", false), MountainMaterials.SignPaint, false);
            if (!sign.Fallen)
            {
                var post = root.AddComponent<CapsuleCollider>();
                post.center = Vector3.up * PostHeight * 0.5f;
                post.height = PostHeight;
                post.radius = 0.09f;
            }

            return root;
        }

        private static Vector2 PlankUv(Matrix4x4 place, Vector3 p)
        {
            Vector3 local = place.inverse.MultiplyPoint3x4(p);
            return new Vector2(local.x * 0.9f, local.y * 0.85f + local.z + 0.12f);
        }

        private static void Ribbon(MeshBuilder builder, Matrix4x4 place, Vector3 from, Vector3 to, Vector3 normal, float stroke = LetterStroke)
        {
            Vector3 along = (to - from).normalized * (stroke * 0.5f), across = new Vector3(-along.y, along.x, 0f);
            builder.Polygon(new[]
            {
                place.MultiplyPoint3x4(from - along - across), place.MultiplyPoint3x4(to + along - across),
                place.MultiplyPoint3x4(to + along + across), place.MultiplyPoint3x4(from - along + across),
            }, normal, _ => Vector2.zero);
        }

        /// <summary>얇은 판의 앞뒤 양쪽에 가운데 맞춰 글씨를 쓴다. thickness는 판의 두께.</summary>
        internal static void Lettering(MeshBuilder paint, Matrix4x4 place, string text, float height, float stroke, float thickness)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (thickness * 0.5f + 0.004f);
                foreach ((Vector2 a, Vector2 b) in StrokeFont.Lines(text, height))
                {
                    Ribbon(paint, place, new Vector3(-a.x * side, a.y, z), new Vector3(-b.x * side, b.y, z), place.MultiplyVector(Vector3.forward) * side, stroke);
                }
            }
        }

        // ---------------------------------------------------------------- 지도판

        private static void BuildMapBoard()
        {
            const float Width = 1.7f, Height = 1.5f, Bottom = 0.75f;
            var wood = new MeshBuilder();
            for (int side = -1; side <= 1; side += 2) { wood.Box(Matrix4x4.Translate(new Vector3(side * (Width * 0.5f + 0.06f), 1.15f, 0f)), new Vector3(0.12f, 2.7f, 0.12f), 0.8f); }
            wood.Box(Matrix4x4.Translate(new Vector3(0f, Bottom + Height * 0.5f, 0f)), new Vector3(Width, Height + 0.1f, 0.05f), 1f);
            wood.Box(Matrix4x4.TRS(new Vector3(0f, 2.53f, 0.16f), Quaternion.Euler(24f, 0f, 0f), Vector3.one), new Vector3(Width + 0.5f, 0.045f, 0.46f), 1f);
            wood.Box(Matrix4x4.TRS(new Vector3(0f, 2.53f, -0.16f), Quaternion.Euler(-24f, 0f, 0f), Vector3.one), new Vector3(Width + 0.5f, 0.045f, 0.46f), 1f);

            // 그림은 +z 쪽 면에 붙는다. 앞에서 보면 +x가 왼쪽이라 가로를 뒤집어야 똑바로 보인다.
            var picture = new MeshBuilder();
            float half = Height * 0.5f - 0.03f;
            Vector3 center = new Vector3(0f, Bottom + Height * 0.5f, 0.03f);
            picture.Polygon(new[] { center + new Vector3(-half, -half, 0f), center + new Vector3(half, -half, 0f), center + new Vector3(half, half, 0f), center + new Vector3(-half, half, 0f) },
                Vector3.forward, p => new Vector2(0.5f - (p.x - center.x) / (half * 2f), 0.5f + (p.y - center.y) / (half * 2f)));

            var root = new GameObject("MapBoard");
            Part(root.transform, "Wood", wood.Save(MeshPath("MapBoard"), true), MountainMaterials.Planks, true);
            Part(root.transform, "Map", picture.Save(MeshPath("MapBoard_Map"), false), MountainMaterials.TrailMap, false);
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.25f, 0f);
            box.size = new Vector3(Width + 0.25f, 2.5f, 0.14f);
            Save(root);
        }

        // ---------------------------------------------------------------- 볼거리

        private static void BuildTent()
        {
            const float HalfWidth = 1.15f, Height = 1.5f, HalfLength = 1.45f;
            var cloth = new MeshBuilder();
            Vector2 Uv(Vector3 p) => new Vector2(p.z * 0.6f, p.x * 0.6f + p.y * 0.6f);
            Vector3 ridgeBack = new Vector3(0f, Height, -HalfLength), ridgeFront = new Vector3(0f, Height * 0.96f, HalfLength);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 footBack = new Vector3(side * HalfWidth, -0.05f, -HalfLength), footFront = new Vector3(side * HalfWidth, -0.05f, HalfLength);
                // 천이 처지도록 가운데를 안쪽으로 조금 당긴다.
                Vector3 middle = (ridgeBack + ridgeFront + footBack + footFront) * 0.25f + new Vector3(-side * 0.09f, -0.06f, 0f);
                Vector3 normal = new Vector3(side * Height, HalfWidth, 0f).normalized;
                Vector3[] ring = { ridgeBack, ridgeFront, footFront, footBack };
                for (int i = 0; i < 4; i++) { cloth.Polygon(new[] { middle, ring[i], ring[(i + 1) % 4] }, normal, Uv); }
                // 앞쪽 천은 반쯤 젖혀 놓는다.
                cloth.Polygon(new[] { ridgeFront, footFront, new Vector3(side * HalfWidth * 0.62f, -0.05f, HalfLength + 0.35f) }, new Vector3(side * 0.3f, 0.2f, 1f).normalized, Uv);
            }

            cloth.Polygon(new[] { ridgeBack, new Vector3(-HalfWidth, -0.05f, -HalfLength), new Vector3(HalfWidth, -0.05f, -HalfLength) }, Vector3.back, Uv);

            var poles = new MeshBuilder();
            foreach (float z in new[] { -HalfLength, HalfLength }) { poles.Box(Matrix4x4.Translate(new Vector3(0f, Height * 0.5f, z)), new Vector3(0.05f, Height + 0.12f, 0.05f), 0.8f); }

            var root = new GameObject("Tent");
            Part(root.transform, "Cloth", cloth.Save(MeshPath("Tent"), false), MountainMaterials.TentCloth, true);
            Part(root.transform, "Poles", poles.Save(MeshPath("Tent_Poles"), true), MountainMaterials.Planks, true);
            for (int side = -1; side <= 1; side += 2)
            {
                var wall = new GameObject(side < 0 ? "Wall_L" : "Wall_R");
                wall.transform.SetParent(root.transform, false);
                wall.transform.SetLocalPositionAndRotation(new Vector3(side * HalfWidth * 0.5f, Height * 0.5f, 0f), Quaternion.Euler(0f, 0f, side * Mathf.Atan2(HalfWidth, Height) * Mathf.Rad2Deg));
                wall.AddComponent<BoxCollider>().size = new Vector3(0.06f, Mathf.Sqrt(Height * Height + HalfWidth * HalfWidth), HalfLength * 2f);
            }

            NotWalkable(root);
            Save(root);
        }

        private static void BuildCampfire()
        {
            var charred = new MeshBuilder();
            for (int i = 0; i < 5; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 72f + 11f, 0f);
                Vector3 outer = turn * new Vector3(0f, 0.03f, 0.42f), inner = turn * new Vector3(0.03f, 0.27f, 0.02f);
                charred.Tube(new[] { outer, Vector3.Lerp(outer, inner, 0.5f), inner }, k => 0.05f - k * 0.008f, 7);
            }

            var root = new GameObject("Campfire");
            Part(root.transform, "Logs", charred.Save(MeshPath("Campfire"), true), MountainMaterials.Charred, true);
            var stone = AssetDatabase.LoadAssetAtPath<Mesh>($"{MountainPlants.Folder}/Meshes/{CairnStonePrefix}1.asset");
            for (int i = 0; i < 9; i++)
            {
                GameObject ring = Part(root.transform, $"Stone_{i + 1}", stone, MountainMaterials.Rock, true);
                Quaternion turn = Quaternion.Euler(0f, i * 40f, 0f);
                ring.transform.SetLocalPositionAndRotation(turn * new Vector3(0f, 0.04f, 0.58f), Quaternion.Euler(0f, i * 97f, 0f));
                ring.transform.localScale = Vector3.one * (0.15f + (i % 3) * 0.025f);
            }

            for (int i = 0; i < 6; i++)
            {
                GameObject ember = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(ember.GetComponent<Collider>());
                ember.name = $"Ember_{i + 1}";
                ember.transform.SetParent(root.transform, false);
                ember.transform.SetLocalPositionAndRotation(Quaternion.Euler(0f, i * 61f, 0f) * new Vector3(0f, 0.035f, 0.1f + i % 3 * 0.05f), Quaternion.Euler(i * 40f, i * 70f, 20f));
                ember.transform.localScale = new Vector3(0.07f, 0.04f, 0.05f);
                MountainPlants.SetUpRenderer(ember.GetComponent<MeshRenderer>(), MountainMaterials.Ember, false);
            }

            Glow(root.transform, new Vector3(0f, 0.55f, 0f), new Color(1f, 0.42f, 0.16f), 7f, 8f, 0.45f);
            Save(root);
        }

        private static void BuildCrate()
        {
            var wood = new MeshBuilder();
            wood.Box(Matrix4x4.Translate(Vector3.up * 0.3f), new Vector3(0.78f, 0.56f, 0.56f), 0.9f);
            foreach (float y in new[] { 0.05f, 0.55f })
            {
                foreach (float z in new[] { -0.29f, 0.29f }) { wood.Box(Matrix4x4.Translate(new Vector3(0f, y, z)), new Vector3(0.84f, 0.09f, 0.035f), 0.7f); }
                foreach (float x in new[] { -0.4f, 0.4f }) { wood.Box(Matrix4x4.Translate(new Vector3(x, y, 0f)), new Vector3(0.035f, 0.09f, 0.6f), 0.7f); }
            }

            var root = new GameObject("Crate");
            Part(root.transform, "Wood", wood.Save(MeshPath("Crate"), true), MountainMaterials.Planks, true);
            var box = root.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.3f;
            box.size = new Vector3(0.84f, 0.6f, 0.62f);
            NotWalkable(root);
            Save(root);
        }

        private static void BuildBench()
        {
            var wood = new MeshBuilder();
            for (int i = -1; i <= 1; i++) { wood.Box(Matrix4x4.Translate(new Vector3(0f, 0.47f, i * 0.15f)), new Vector3(1.8f, 0.05f, 0.135f), 0.9f); }
            for (int i = 0; i < 2; i++) { wood.Box(Matrix4x4.TRS(new Vector3(0f, 0.72f + i * 0.2f, -0.27f - i * 0.03f), Quaternion.Euler(-9f, 0f, 0f), Vector3.one), new Vector3(1.8f, 0.14f, 0.04f), 0.9f); }
            for (int side = -1; side <= 1; side += 2)
            {
                wood.Box(Matrix4x4.Translate(new Vector3(side * 0.75f, 0.2f, 0.12f)), new Vector3(0.09f, 0.5f, 0.09f), 0.8f);
                wood.Box(Matrix4x4.TRS(new Vector3(side * 0.75f, 0.44f, -0.24f), Quaternion.Euler(-6f, 0f, 0f), Vector3.one), new Vector3(0.09f, 1.05f, 0.07f), 0.8f);
            }

            var root = new GameObject("Bench");
            Part(root.transform, "Wood", wood.Save(MeshPath("Bench"), true), MountainMaterials.Planks, true);
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.25f, 0f);
            box.size = new Vector3(1.8f, 0.5f, 0.5f);
            NotWalkable(root);
            Save(root);
        }

        /// <summary>전망대 난간 한 칸 (2m).</summary>
        private static void BuildRailing()
        {
            var wood = new MeshBuilder();
            wood.Box(Matrix4x4.Translate(new Vector3(-1f, 0.45f, 0f)), new Vector3(0.11f, 1.5f, 0.11f), 0.8f);
            wood.Box(Matrix4x4.Translate(new Vector3(0f, 1.08f, 0f)), new Vector3(2.1f, 0.1f, 0.07f), 0.9f);
            wood.Box(Matrix4x4.Translate(new Vector3(0f, 0.6f, 0f)), new Vector3(2.1f, 0.08f, 0.05f), 0.9f);
            var root = new GameObject("Railing");
            Part(root.transform, "Wood", wood.Save(MeshPath("Railing"), true), MountainMaterials.Planks, true);
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.6f, 0f);
            box.size = new Vector3(2.1f, 1.3f, 0.12f);
            NotWalkable(root);
            Save(root);
        }

        /// <summary>산장: 문이 열려 있는 오두막. 안에 등불이 켜져 있어 어둠 속에서 문과 창이 보인다. +z 쪽이 문.</summary>
        private static void BuildHut()
        {
            const float W = 4.8f, D = 4f, H = 2.6f, T = 0.14f, DoorHalf = 0.75f, DoorHeight = 2.25f, Rise = 1.25f, Eave = 0.45f, Sink = 0.5f;
            var wood = new MeshBuilder();
            var root = new GameObject("RangerHut");
            void Wall(Vector3 center, Vector3 size)
            {
                wood.Box(Matrix4x4.Translate(center), size, 1.1f);
                var box = root.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;
            }

            float full = H + Sink, middle = (H - Sink) * 0.5f;
            Wall(new Vector3(0f, middle, -D * 0.5f), new Vector3(W, full, T));
            Wall(new Vector3(W * 0.5f, middle, 0f), new Vector3(T, full, D));

            // 왼쪽 벽엔 창 (가로 1.1, 세로 0.8, 바닥에서 1.1m).
            const float WindowHalf = 0.55f, WindowLow = 1.1f, WindowHigh = 1.9f;
            float sideLength = D * 0.5f - WindowHalf;
            foreach (int side in new[] { -1, 1 }) { Wall(new Vector3(-W * 0.5f, middle, side * (WindowHalf + sideLength * 0.5f)), new Vector3(T, full, sideLength)); }
            Wall(new Vector3(-W * 0.5f, (WindowLow - Sink) * 0.5f, 0f), new Vector3(T, WindowLow + Sink, WindowHalf * 2f));
            Wall(new Vector3(-W * 0.5f, (WindowHigh + H) * 0.5f, 0f), new Vector3(T, H - WindowHigh, WindowHalf * 2f));

            float frontLength = W * 0.5f - DoorHalf;
            foreach (int side in new[] { -1, 1 }) { Wall(new Vector3(side * (DoorHalf + frontLength * 0.5f), middle, D * 0.5f), new Vector3(frontLength, full, T)); }
            Wall(new Vector3(0f, (DoorHeight + H) * 0.5f, D * 0.5f), new Vector3(DoorHalf * 2f, H - DoorHeight, T));

            // 문틀·열린 문짝
            foreach (int side in new[] { -1, 1 }) { wood.Box(Matrix4x4.Translate(new Vector3(side * DoorHalf, DoorHeight * 0.5f, D * 0.5f)), new Vector3(0.1f, DoorHeight, 0.22f), 0.8f); }
            wood.Box(Matrix4x4.TRS(new Vector3(DoorHalf + 0.42f, DoorHeight * 0.5f, D * 0.5f + 0.62f), Quaternion.Euler(0f, -62f, 0f), Vector3.one), new Vector3(1.35f, DoorHeight - 0.05f, 0.05f), 1f);

            // 박공지붕
            float slope = Mathf.Atan2(Rise, D * 0.5f) * Mathf.Rad2Deg, length = Mathf.Sqrt(Rise * Rise + D * D * 0.25f) + Eave;
            foreach (int side in new[] { -1, 1 })
            {
                Quaternion tilt = Quaternion.Euler(side * slope, 0f, 0f);
                Vector3 center = new Vector3(0f, H + Rise, 0f) + tilt * new Vector3(0f, 0.05f, side * length * 0.5f);
                wood.Box(Matrix4x4.TRS(center, tilt, Vector3.one), new Vector3(W + Eave * 2f, 0.08f, length), 1.3f);
                var roof = new GameObject(side < 0 ? "Roof_Back" : "Roof_Front");
                roof.transform.SetParent(root.transform, false);
                roof.transform.SetLocalPositionAndRotation(center, tilt);
                roof.AddComponent<BoxCollider>().size = new Vector3(W + Eave * 2f, 0.08f, length);
                foreach (int face in new[] { -1, 1 })
                {
                    float x = side * W * 0.5f + face * T * 0.4f;
                    wood.Polygon(new[] { new Vector3(x, H, -D * 0.5f), new Vector3(x, H, D * 0.5f), new Vector3(x, H + Rise, 0f) }, Vector3.right * face, p => new Vector2(p.y, p.z) * 0.9f);
                }
            }

            // 살림: 탁자, 침상, 선반
            wood.Box(Matrix4x4.Translate(new Vector3(-1.2f, 0.78f, -1.35f)), new Vector3(1.7f, 0.06f, 0.75f), 0.9f);
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 }) { wood.Box(Matrix4x4.Translate(new Vector3(-1.2f + x * 0.75f, 0.36f, -1.35f + z * 0.28f)), new Vector3(0.08f, 0.8f, 0.08f), 0.8f); }
            }

            wood.Box(Matrix4x4.Translate(new Vector3(1.75f, 0.34f, -0.75f)), new Vector3(1f, 0.12f, 2.1f), 0.9f);
            wood.Box(Matrix4x4.Translate(new Vector3(1.75f, 0.12f, -0.75f)), new Vector3(0.9f, 0.4f, 1.9f), 0.9f);
            wood.Box(Matrix4x4.Translate(new Vector3(0.5f, 1.5f, -1.8f)), new Vector3(1.3f, 0.05f, 0.26f), 0.9f);
            AddBox(root, new Vector3(-1.2f, 0.4f, -1.35f), new Vector3(1.7f, 0.82f, 0.75f));
            AddBox(root, new Vector3(1.75f, 0.2f, -0.75f), new Vector3(1f, 0.45f, 2.1f));

            Part(root.transform, "Wood", wood.Save(MeshPath("RangerHut"), true), MountainMaterials.Planks, true);
            Lantern(root.transform, new Vector3(0f, 2.3f, -0.2f));
            Glow(root.transform, new Vector3(0f, 2.05f, -0.2f), new Color(1f, 0.66f, 0.32f), 9f, 9f, 0.12f);
            NotWalkable(root);
            Save(root);
        }

        /// <summary>볼거리를 놓고, 줍는 물건 자리를 돌려준다. 자리는 물건 밑바닥이 닿는 점이다.</summary>
        public static List<LootArea> PlaceLandmarks(MountainLayout layout, System.Func<float, float, float> groundAt, Transform parent)
        {
            Transform group = new GameObject("Landmarks").transform;
            group.SetParent(parent, false);
            var areas = new List<LootArea>();

            // 막다른 길은 마지막 점에서 길이 들어온다 → 볼거리는 들어오는 쪽을 향한다.
            Quaternion Facing(Vector2 at)
            {
                Vector2 entry = at;
                foreach (MountainLayout.Trail trail in layout.Trails)
                {
                    int last = trail.Points.Count - 1;
                    if (Vector2.Distance(trail.Points[last], at) < 1.5f) { entry = trail.Points[last - 9]; }
                }

                return Quaternion.LookRotation(new Vector3(entry.x - at.x, 0f, entry.y - at.y));
            }

            Transform Put(string prefab, Vector2 center, Quaternion facing, Vector3 offset, float turn, float scale = 1f)
            {
                Vector3 p = new Vector3(center.x, 0f, center.y) + facing * offset;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(Load(prefab), group);
                instance.transform.SetPositionAndRotation(new Vector3(p.x, groundAt(p.x, p.z) + offset.y, p.z), facing * Quaternion.Euler(0f, turn, 0f));
                instance.transform.localScale = Vector3.one * scale;
                return instance.transform;
            }

            Vector3 Ground(Vector2 center, Quaternion facing, float x, float z)
            {
                Vector3 p = new Vector3(center.x, 0f, center.y) + facing * new Vector3(x, 0f, z);
                return new Vector3(p.x, groundAt(p.x, p.z), p.z);
            }

            // 출발점 지도판
            Quaternion startFacing = Quaternion.LookRotation(new Vector3(MountainLayout.Start.x - layout.Trails[0].Points[9].x, 0f, MountainLayout.Start.y - layout.Trails[0].Points[9].y));
            Put("MapBoard", MountainLayout.Start, startFacing, new Vector3(2.6f, 0f, -4.6f), 24f);

            // 야영지
            Vector2 camp = MountainLayout.Camp;
            Quaternion face = Facing(camp);
            Put("Tent", camp, face, new Vector3(-2.4f, 0f, -2.6f), 24f);
            Put("Tent", camp, face, new Vector3(2.7f, 0f, -2.9f), -31f);
            Put("Campfire", camp, face, Vector3.zero, 0f);
            Put("Log_Mossy", camp, face, new Vector3(2.7f, 0f, 1f), 62f, 0.55f);
            Transform campCrate = Put("Crate", camp, face, new Vector3(0.2f, 0f, -3.6f), 8f);
            areas.Add(new LootArea("Campsite", new List<Vector3>
            {
                campCrate.position + Vector3.up * 0.61f, Ground(camp, face, -2.1f, -1.9f), Ground(camp, face, 2.4f, -2.2f), Ground(camp, face, -1.6f, 1.4f),
            }));

            // 전망대: 난간은 산 아래(남쪽)가 아니라 들어온 길의 반대쪽 가장자리를 두른다.
            Vector2 lookout = MountainLayout.Lookout;
            face = Facing(lookout);
            for (int i = -2; i <= 2; i++) { Put("Railing", lookout, face * Quaternion.Euler(0f, 180f + i * 24f, 0f), new Vector3(0f, 0f, 4.9f), 0f); }
            Transform bench = Put("Bench", lookout, face, new Vector3(0f, 0f, -1.2f), 180f);
            Transform lookoutCrate = Put("Crate", lookout, face, new Vector3(-2.8f, 0f, -2.6f), 35f);
            areas.Add(new LootArea("Lookout", new List<Vector3>
            {
                lookoutCrate.position + Vector3.up * 0.61f, bench.position + bench.right * 0.35f + Vector3.up * 0.5f, Ground(lookout, face, 2.6f, -2.4f), Ground(lookout, face, 1.9f, 1.2f),
            }));

            // 산장
            Vector2 hutAt = MountainLayout.Hut;
            face = Facing(hutAt);
            Transform hut = Put("RangerHut", hutAt, face, new Vector3(0f, 0f, -2.2f), 0f);
            Put("Crate", hutAt, face, new Vector3(-3.4f, 0f, 0.7f), 80f);
            areas.Add(new LootArea("RangerHut", new List<Vector3>
            {
                hut.TransformPoint(new Vector3(-1.2f, 0.82f, -1.35f)), hut.TransformPoint(new Vector3(1.75f, 0.42f, -0.5f)),
                hut.TransformPoint(new Vector3(-0.55f, 0.82f, -1.3f)), Ground(hutAt, face, 1.2f, -2.4f),
            }));

            // 돌탑
            Vector2 cairns = MountainLayout.Cairns;
            face = Facing(cairns);
            var random = new System.Random(77);
            var spots = new[] { new Vector2(-3.4f, -1.2f), new Vector2(-2.2f, -3.4f), new Vector2(0f, -4.2f), new Vector2(2.3f, -3.3f), new Vector2(3.6f, -1f), new Vector2(-4f, 1.3f), new Vector2(3.9f, 1.6f), new Vector2(0.6f, -2f) };
            for (int i = 0; i < spots.Length; i++)
            {
                Vector3 at = Ground(cairns, face, spots[i].x, spots[i].y);
                PlaceCairn(group, random, at, i == 2 ? 2.3f : 1.1f + (float)random.NextDouble() * 0.7f);
            }

            areas.Add(new LootArea("Cairns", new List<Vector3>
            {
                Ground(cairns, face, 0f, -3.1f), Ground(cairns, face, -1.6f, -1.9f), Ground(cairns, face, 2f, -1.6f), Ground(cairns, face, 0.2f, 0.4f),
            }));
            return areas;
        }

        /// <summary>납작한 돌을 쌓은 탑 하나.</summary>
        private static void PlaceCairn(Transform parent, System.Random random, Vector3 at, float height)
        {
            var root = new GameObject("Cairn");
            root.transform.SetParent(parent, false);
            root.transform.position = at;
            var stones = new Mesh[2];
            for (int i = 0; i < stones.Length; i++) { stones[i] = AssetDatabase.LoadAssetAtPath<Mesh>($"{MountainPlants.Folder}/Meshes/{CairnStonePrefix}{i + 1}.asset"); }

            float y = 0f, width = 0.34f + height * 0.17f;
            for (int i = 0; y < height && i < 16; i++)
            {
                Mesh mesh = stones[random.Next(stones.Length)];
                float reach = Mathf.Max(mesh.bounds.extents.x, mesh.bounds.extents.z), size = width / reach;
                float thick = size * mesh.bounds.extents.y * 0.62f;
                GameObject stone = Part(root.transform, $"Stone_{i + 1}", mesh, MountainMaterials.Rock, true);
                stone.transform.SetLocalPositionAndRotation(
                    new Vector3(((float)random.NextDouble() - 0.5f) * width * 0.25f, y + thick * 0.75f, ((float)random.NextDouble() - 0.5f) * width * 0.25f),
                    Quaternion.Euler(((float)random.NextDouble() - 0.5f) * 10f, (float)random.NextDouble() * 360f, ((float)random.NextDouble() - 0.5f) * 10f));
                stone.transform.localScale = new Vector3(size, size * 0.62f, size);
                y += thick * 1.55f;
                width = Mathf.Max(0.09f, width * 0.86f);
            }

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.radius = 0.3f + height * 0.08f;
            capsule.height = height + 0.3f;
            capsule.center = Vector3.up * height * 0.5f;
            NotWalkable(root);
        }

        // ---------------------------------------------------------------- 도우미

        private static string MeshPath(string name) => $"{MountainPlants.Folder}/Meshes/Mesh_{name}.asset";
        private static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{MountainPlants.Folder}/{name}.prefab");

        private static GameObject Part(Transform parent, string name, Mesh mesh, Material material, bool shadows)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            MountainPlants.SetUpRenderer(part.AddComponent<MeshRenderer>(), material, shadows);
            return part;
        }

        private static void AddBox(GameObject root, Vector3 center, Vector3 size)
        {
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
        }

        private static void Lantern(Transform parent, Vector3 at)
        {
            GameObject lantern = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(lantern.GetComponent<Collider>());
            lantern.name = "Lantern";
            lantern.transform.SetParent(parent, false);
            lantern.transform.localPosition = at;
            lantern.transform.localScale = new Vector3(0.15f, 0.23f, 0.15f);
            MountainPlants.SetUpRenderer(lantern.GetComponent<MeshRenderer>(), MountainMaterials.Lantern, false);
        }

        private static void Glow(Transform parent, Vector3 at, Color color, float intensity, float range, float flicker)
        {
            var glow = new GameObject("Glow");
            glow.transform.SetParent(parent, false);
            glow.transform.localPosition = at;
            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            glow.AddComponent<UniversalAdditionalLightData>();
            glow.AddComponent<LightFlicker>().SetUp(flicker);
        }

        private static void NotWalkable(GameObject root)
        {
            var modifier = root.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1;
        }

        private static void Save(GameObject root)
        {
            PrefabUtility.SaveAsPrefabAsset(root, $"{MountainPlants.Folder}/{root.name}.prefab");
            Object.DestroyImmediate(root);
        }
    }
}
