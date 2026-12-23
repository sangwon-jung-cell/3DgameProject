using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Allike.EditorTools.Mountain
{
    /// <summary>
    /// 밤 산길 맵(Mountain 씬)을 통째로 만든다. 메뉴 Allike → Map → Rebuild Mountain.
    /// 다시 만들면 씬의 "Mountain" 오브젝트 아래가 전부 새로 생긴다 → 손으로 옮긴 것은 그 밖에 두어야 남는다.
    /// 같은 seed라 값을 안 바꾸면 늘 같은 산이 나온다.
    /// </summary>
    public static class MountainMapBuilder
    {
        public const string ScenePath = "Assets/Scenes/Mountain.unity";
        private const string DataFolder = "Assets/Scenes/Mountain";
        private const string RootName = "Mountain";
        private const int Seed = 20261222;

        private const int HeightResolution = 513;
        private const int SplatResolution = 1024;
        private const int DetailResolution = 688;
        private const int DetailPatch = 16;

        /// <summary>고사리·풀이 보이는 거리 (m). 안개로 17m에서 90%가 가려지므로 그보다 조금 멀게.</summary>
        private const float DetailDistance = 26f;

        /// <summary>이보다 가파른 곳(도)엔 나무를 심지 않는다. 뿌리가 허공에 뜬다.</summary>
        private const float MaxTreeSlope = 43f;

        /// <summary>출구 문 둘레 이만큼(m)은 나무·바위를 심지 않는다. 가지가 문을 가리지 않게.</summary>
        private const float ExitTreeClearance = 9f;

        /// <summary>이 산에서의 손전등 세기. 흙·이끼가 숲의 단색 바닥보다 어두워 더 밝아야 비슷하게 보인다.</summary>
        private const float FlashlightIntensity = 70f;

        [MenuItem("Allike/Map/Rebuild Mountain")]
        private static void RebuildFromMenu()
        {
            if (EditorApplication.isPlaying) { return; }
            if (!EditorUtility.DisplayDialog("Rebuild Mountain", "산 맵을 처음부터 다시 만듭니다. 씬의 'Mountain' 아래에서 손으로 고친 것은 사라집니다.", "다시 만들기", "취소")) { return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) { return; }

            BuildAssets();
            BuildScene();
            BakeNavMesh();
        }

        /// <summary>1단계: 무늬·머티리얼·나무 프리팹.</summary>
        public static void BuildAssets()
        {
            MountainTextures.BuildAll();
            MountainMaterials.BuildAll();
            MountainPlants.BuildAll();
            MountainStructures.BuildAll(new MountainLayout());
        }

        /// <summary>2단계: 산 씬을 열어 지형·나무·달빛·출구·좀비 자리를 놓는다. 플레이어·카메라·UI·진행 담당은 씬에 있는 것을 그대로 쓴다.</summary>
        public static void BuildScene()
        {
            Directory.CreateDirectory(DataFolder);
            Scene scene = EditorSceneManager.OpenScene(ScenePath);
            GameObject old = FindRoot(scene);
            if (old != null) { Object.DestroyImmediate(old); }

            var layout = new MountainLayout();
            var root = new GameObject(RootName);
            var surface = root.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.buildHeightMesh = true;

            Terrain terrain = BuildTerrain(layout, root.transform);
            PlantTrees(layout, terrain, root.transform);
            LayTrailRoots(layout, terrain, root.transform);
            PlaceMoonBeams(layout, terrain, root.transform);
            PlaceMarkers(terrain, root.transform);
            PlaceExitGate(layout, terrain, root.transform);
            MountainStructures.PlaceSigns(layout, (x, z) => GroundHeight(terrain, x, z), root.transform);
            List<Allike.Stage.LootArea> areas = MountainStructures.PlaceLandmarks(layout, (x, z) => GroundHeight(terrain, x, z), root.transform);
            SetUpTrailMap(layout, terrain, root, areas);
            PlacePlayer(layout, terrain);
            SetNightLight();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }

        /// <summary>3단계: 걸을 수 있는 곳 굽기.</summary>
        public static void BakeNavMesh()
        {
            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            surface.navMeshData = null;
            surface.BuildNavMesh();
            string path = $"{DataFolder}/NavMesh-Mountain.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
            EditorUtility.SetDirty(surface);
            EditorSceneManager.MarkSceneDirty(surface.gameObject.scene);
            EditorSceneManager.SaveScene(surface.gameObject.scene);
            AssetDatabase.SaveAssets();
        }

        private static GameObject FindRoot(Scene scene)
        {
            foreach (GameObject candidate in scene.GetRootGameObjects())
            {
                if (candidate.name == RootName) { return candidate; }
            }

            return null;
        }

        // ---------------------------------------------------------------- 지형

        private static Terrain BuildTerrain(MountainLayout layout, Transform parent)
        {
            string path = $"{DataFolder}/Terrain_Mountain.asset";
            AssetDatabase.DeleteAsset(path);
            var data = new TerrainData { heightmapResolution = HeightResolution, alphamapResolution = SplatResolution, baseMapResolution = 256 };
            data.size = new Vector3(MountainLayout.Size, MountainLayout.MaxHeight, MountainLayout.Size);
            AssetDatabase.CreateAsset(data, path);

            var heights = new float[HeightResolution, HeightResolution];
            for (int z = 0; z < HeightResolution; z++)
            {
                for (int x = 0; x < HeightResolution; x++)
                {
                    float wx = x / (float)(HeightResolution - 1) * MountainLayout.Size, wz = z / (float)(HeightResolution - 1) * MountainLayout.Size;
                    heights[z, x] = layout.HeightAt(wx, wz) / MountainLayout.MaxHeight;
                }
            }

            data.SetHeights(0, 0, heights);
            PaintGround(layout, data);
            ScatterDetails(layout, data);

            GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = "Terrain";
            terrainObject.transform.SetParent(parent, false);
            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.materialTemplate = MountainMaterials.Terrain;
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 60f;
            terrain.detailObjectDistance = DetailDistance;
            terrain.detailObjectDensity = 1f;
            terrain.drawInstanced = false;
            terrain.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return terrain;
        }

        private static void PaintGround(MountainLayout layout, TerrainData data)
        {
            data.terrainLayers = MountainMaterials.TerrainLayers;
            var weights = new float[SplatResolution, SplatResolution, 4];
            for (int z = 0; z < SplatResolution; z++)
            {
                for (int x = 0; x < SplatResolution; x++)
                {
                    float u = (x + 0.5f) / SplatResolution, v = (z + 0.5f) / SplatResolution;
                    float wx = u * MountainLayout.Size, wz = v * MountainLayout.Size;
                    float ragged = MapNoise.WorldFbm(wx, wz, 2.4f, 3, Seed + 41) * 0.7f;
                    float distance = layout.TrailDistance(wx, wz);

                    float trail = 1f - MapNoise.Smooth(0.6f, 1.75f, distance + ragged);
                    float rock = MapNoise.Smooth(38f, 50f, data.GetSteepness(u, v) + ragged * 8f) * (1f - trail);
                    float moss = MapNoise.Smooth(-0.08f, 0.28f, MapNoise.WorldFbm(wx, wz, 6f, 3, Seed + 43) + (distance < 5f ? 0.12f : 0f)) * (1f - trail) * (1f - rock);
                    weights[z, x, 0] = Mathf.Max(0f, 1f - trail - rock - moss);
                    weights[z, x, 1] = trail;
                    weights[z, x, 2] = moss;
                    weights[z, x, 3] = rock;
                }
            }

            data.SetAlphamaps(0, 0, weights);
        }

        /// <summary>고사리·풀·꽃덤불을 뿌린다. 길가가 가장 빽빽하고 길 위는 비운다.</summary>
        private static void ScatterDetails(MountainLayout layout, TerrainData data)
        {
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.SetDetailResolution(DetailResolution, DetailPatch);
            data.detailPrototypes = new[]
            {
                Detail(MountainPlants.FernDetail, 0.75f, 1.3f, 0.6f),
                Detail(MountainPlants.FernSmallDetail, 0.7f, 1.25f, 0.8f),
                Detail(MountainPlants.GrassDetail, 0.6f, 1.2f, 0.6f),
                Detail(MountainPlants.BushDetail, 0.8f, 1.35f, 0.2f),
            };

            var random = new System.Random(Seed + 51);
            int[][,] counts = { NewLayer(), NewLayer(), NewLayer(), NewLayer() };
            float cell = MountainLayout.Size / DetailResolution;
            for (int z = 0; z < DetailResolution; z++)
            {
                for (int x = 0; x < DetailResolution; x++)
                {
                    float wx = (x + 0.5f) * cell, wz = (z + 0.5f) * cell;
                    float distance = layout.TrailDistance(wx, wz);
                    if (distance < 1.45f || data.GetSteepness(wx / MountainLayout.Size, wz / MountainLayout.Size) > 52f) { continue; }

                    float patch = MapNoise.WorldFbm(wx, wz, 7f, 3, Seed + 53) * 0.5f + 0.5f;
                    float roadside = 1f - MapNoise.Smooth(4f, 11f, distance);
                    Drop(random, counts[0], z, x, distance < 1.9f ? 0f : Mathf.Lerp(0.05f, 0.2f, roadside) * patch * 1.5f);
                    Drop(random, counts[1], z, x, Mathf.Lerp(0.04f, 0.2f, roadside) * patch * 1.4f);
                    Drop(random, counts[2], z, x, Mathf.Lerp(0.08f, 0.3f, roadside) * (1.2f - patch));
                    float flowers = Mathf.Max(0f, MapNoise.WorldFbm(wx, wz, 11f, 2, Seed + 57));
                    Drop(random, counts[3], z, x, distance < 2.6f ? 0f : flowers * Mathf.Lerp(0.03f, 0.16f, roadside));
                }
            }

            for (int i = 0; i < counts.Length; i++) { data.SetDetailLayer(0, 0, i, counts[i]); }
        }

        private static int[,] NewLayer() => new int[DetailResolution, DetailResolution];

        private static void Drop(System.Random random, int[,] layer, int z, int x, float chance)
        {
            if (random.NextDouble() < chance) { layer[z, x] = 1; }
        }

        private static DetailPrototype Detail(GameObject prefab, float minScale, float maxScale, float alignToGround)
        {
            return new DetailPrototype
            {
                prototype = prefab,
                usePrototypeMesh = true,
                useInstancing = true,
                renderMode = DetailRenderMode.VertexLit,
                minWidth = minScale,
                maxWidth = maxScale,
                minHeight = minScale,
                maxHeight = maxScale,
                healthyColor = Color.white,
                dryColor = Color.white,
                noiseSpread = 0.3f,
                alignToGround = alignToGround,
                positionJitter = 1f,
                density = 1f,
            };
        }

        // ---------------------------------------------------------------- 나무·바위

        private static void PlantTrees(MountainLayout layout, Terrain terrain, Transform parent)
        {
            var random = new System.Random(Seed + 61);
            var big = new Spacing(8f);
            var thin = new Spacing(8f);
            Transform bigParent = Group(parent, "Trees_Mossy"), thinParent = Group(parent, "Trees_Thin");
            Transform rockParent = Group(parent, "Rocks"), logParent = Group(parent, "Logs");

            // 길가부터 심는다: 사진처럼 굵은 나무가 길 양옆에 바짝 서게.
            Scatter(random, 18000, (x, z) =>
            {
                float distance = layout.TrailDistance(x, z);
                if (distance < 2.7f || distance > 5f || !big.IsFree(x, z, 6.2f) || Steepness(terrain, x, z) > MaxTreeSlope) { return; }
                big.Add(x, z);
                Place(MountainPlants.BigTree(random.Next(MountainPlants.BigTreeCount)), bigParent, terrain, random, x, z, Next(random, 0.9f, 1.25f), 0.3f, 0.05f);
            });
            Scatter(random, 28000, (x, z) =>
            {
                float distance = layout.TrailDistance(x, z);
                if (distance < 5f || !big.IsFree(x, z, 7.4f) || Steepness(terrain, x, z) > MaxTreeSlope) { return; }
                big.Add(x, z);
                Place(MountainPlants.BigTree(random.Next(MountainPlants.BigTreeCount)), bigParent, terrain, random, x, z, Next(random, 0.8f, 1.2f), 0.2f, 0.05f);
            });
            // 쓰러진 나무와 바위는 자리를 많이 차지하니 잔나무보다 먼저 놓는다.
            var low = new Spacing(8f);
            Scatter(random, 10000, (x, z) =>
            {
                float distance = layout.TrailDistance(x, z);
                if (distance < 4.6f || distance > 15f || !big.IsFree(x, z, 2.9f) || !low.IsFree(x, z, 17f) || Steepness(terrain, x, z) > 30f) { return; }
                low.Add(x, z);
                Place(MountainPlants.Log, logParent, terrain, random, x, z, Next(random, 0.85f, 1.15f), 1f, 0.02f);
            });
            Scatter(random, 7000, (x, z) =>
            {
                int kind = random.Next(MountainPlants.RockCount);
                float scale = Next(random, 0.7f, 1.2f), reach = MountainPlants.RockReach(kind) * scale;
                // 바위는 크기만큼 길에서 떨어뜨린다 (안 그러면 큰 바위가 길을 막는다).
                if (layout.TrailDistance(x, z) < reach + 2f || !big.IsFree(x, z, reach + 0.8f) || !low.IsFree(x, z, 8f)) { return; }
                low.Add(x, z);
                Place(MountainPlants.Rock(kind), rockParent, terrain, random, x, z, scale, 0.7f, -0.05f);
            });
            Scatter(random, 52000, (x, z) =>
            {
                if (layout.TrailDistance(x, z) < 3.6f || !big.IsFree(x, z, 2.6f) || !low.IsFree(x, z, 2.4f) || !thin.IsFree(x, z, 4.3f) || Steepness(terrain, x, z) > MaxTreeSlope) { return; }
                thin.Add(x, z);
                Place(MountainPlants.ThinTree(random.Next(MountainPlants.ThinTreeCount)), thinParent, terrain, random, x, z, Next(random, 0.8f, 1.25f), 0.1f, 0.05f);
            });
        }

        /// <param name="lean">비탈을 따라 기우는 정도 (0 = 곧게, 1 = 땅과 같이)</param>
        private static void Place(GameObject prefab, Transform parent, Terrain terrain, System.Random random, float x, float z, float scale, float lean, float sink)
        {
            Vector3 normal = terrain.terrainData.GetInterpolatedNormal(x / MountainLayout.Size, z / MountainLayout.Size);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            Quaternion tilt = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), lean);
            instance.transform.SetPositionAndRotation(new Vector3(x, GroundHeight(terrain, x, z) - sink, z), tilt * Quaternion.Euler(0f, Next(random, 0f, 360f), 0f));
            instance.transform.localScale = Vector3.one * scale;
        }

        /// <summary>길을 가로지르는 나무뿌리. 땅 모양을 따라 구불거리며 반쯤 묻혀 있다. 보여 주기만 하고 충돌은 없다.</summary>
        private static void LayTrailRoots(MountainLayout layout, Terrain terrain, Transform parent)
        {
            var random = new System.Random(Seed + 71);
            Transform group = Group(parent, "TrailRoots");
            const int ChunkLength = 40;
            int chunkIndex = 0;
            Directory.CreateDirectory(DataFolder + "/Roots");
            foreach (MountainLayout.Trail trail in layout.Trails)
            {
                for (int start = 0; start < trail.Points.Count - 8; start += ChunkLength)
                {
                    var builder = new MeshBuilder();
                    Vector2 pivot = trail.Points[Mathf.Min(start + ChunkLength / 2, trail.Points.Count - 1)];
                    var origin = new Vector3(pivot.x, GroundHeight(terrain, pivot.x, pivot.y), pivot.y);
                    for (int i = start; i < Mathf.Min(start + ChunkLength, trail.Points.Count - 2); i += random.Next(1, 3))
                    {
                        AddRoot(builder, random, terrain, trail.Points[i], (trail.Points[i + 1] - trail.Points[i]).normalized, origin);
                    }

                    Mesh mesh = builder.Save($"{DataFolder}/Roots/Mesh_TrailRoots_{chunkIndex:00}.asset", true);
                    var chunk = new GameObject($"TrailRoots_{chunkIndex:00}");
                    chunk.transform.SetParent(group, false);
                    chunk.transform.position = origin;
                    chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MountainPlants.SetUpRenderer(chunk.AddComponent<MeshRenderer>(), MountainMaterials.Bark, true);
                    chunkIndex++;
                }
            }
        }

        private static void AddRoot(MeshBuilder builder, System.Random random, Terrain terrain, Vector2 onTrail, Vector2 forward, Vector3 origin)
        {
            var side = new Vector2(-forward.y, forward.x) * (random.Next(2) == 0 ? 1f : -1f);
            Vector2 position = onTrail + side * Next(random, 1.4f, 2.6f);
            Vector2 direction = (-side + forward * Next(random, -0.9f, 0.9f)).normalized;
            float length = Next(random, 1.6f, 4.2f), thick = Next(random, 0.045f, 0.12f), wiggle = Next(random, 0f, 6f);
            const int Steps = 14;
            var path = new List<Vector3>();
            for (int i = 0; i <= Steps; i++)
            {
                float t = i / (float)Steps;
                float rise = Mathf.Sin(t * Mathf.PI) * 0.035f + Mathf.Sin(t * 11f + wiggle) * 0.03f - (i == 0 || i == Steps ? 0.12f : 0f);
                path.Add(new Vector3(position.x, GroundHeight(terrain, position.x, position.y) + rise, position.y) - origin);
                float turn = (Mathf.Sin(t * 8f + wiggle) * 0.35f + Next(random, -0.2f, 0.2f));
                direction = new Vector2(direction.x * Mathf.Cos(turn) - direction.y * Mathf.Sin(turn), direction.x * Mathf.Sin(turn) + direction.y * Mathf.Cos(turn));
                position += direction * (length / Steps);
            }

            builder.Tube(path, i => Mathf.Lerp(thick, thick * 0.3f, i / (float)Steps), 6, null, null, 1f);
        }

        // ---------------------------------------------------------------- 달빛·표시·플레이어

        /// <summary>나무 사이로 내려오는 희미한 달빛 줄기. 길을 따라 드문드문, 공터엔 꼭 하나.</summary>
        private static void PlaceMoonBeams(MountainLayout layout, Terrain terrain, Transform parent)
        {
            var random = new System.Random(Seed + 81);
            Transform group = Group(parent, "MoonBeams");
            Mesh mesh = BuildBeamMesh();
            void Beam(Vector2 at, float scale)
            {
                var beam = new GameObject("MoonBeam");
                beam.transform.SetParent(group, false);
                beam.transform.SetPositionAndRotation(new Vector3(at.x, GroundHeight(terrain, at.x, at.y) - 0.4f, at.y),
                    Quaternion.Euler(Next(random, 14f, 20f), 35f + Next(random, -6f, 6f), 0f));
                beam.transform.localScale = new Vector3(scale, Next(random, 0.9f, 1.2f), scale);
                beam.AddComponent<MeshFilter>().sharedMesh = mesh;
                MountainPlants.SetUpRenderer(beam.AddComponent<MeshRenderer>(), MountainMaterials.MoonBeam, false);
            }

            foreach ((string _, Vector2 position) in MountainLayout.Markers()) { Beam(position + new Vector2(Next(random, -1.5f, 1.5f), Next(random, -1.5f, 1.5f)), Next(random, 1.8f, 2.6f)); }
            foreach (MountainLayout.Trail trail in layout.Trails)
            {
                for (int i = 14; i < trail.Points.Count - 10; i += random.Next(17, 30))
                {
                    int count = random.Next(1, 4);
                    for (int k = 0; k < count; k++) { Beam(trail.Points[i] + new Vector2(Next(random, -3.5f, 3.5f), Next(random, -3.5f, 3.5f)), Next(random, 0.9f, 2.1f)); }
                }
            }
        }

        private static Mesh BuildBeamMesh()
        {
            var builder = new MeshBuilder();
            for (int i = 0; i < 3; i++)
            {
                Vector3 right = Quaternion.Euler(0f, i * 60f, 0f) * Vector3.right;
                builder.Card(Vector3.up * 6f, right * 0.9f, Vector3.up * 6f, _ => Vector3.up);
            }

            return builder.Save($"{MountainPlants.Folder}/Meshes/Mesh_MoonBeam.asset", false, true);
        }

        /// <summary>출발·탈출·갈림길·막다른 곳의 자리. 표지판과 탈출 판정을 만들 때 쓴다.</summary>
        private static void PlaceMarkers(Terrain terrain, Transform parent)
        {
            Transform group = Group(parent, "TrailPoints");
            foreach ((string name, Vector2 position) in MountainLayout.Markers())
            {
                Transform marker = Group(group, name);
                marker.position = new Vector3(position.x, GroundHeight(terrain, position.x, position.y), position.y);
            }
        }

        /// <summary>탈출 지점에 길을 가로질러 나무 문을 세운다. 등불이 켜져 있어 어둠 속에서 '여기가 끝'이라는 걸 알 수 있다.</summary>
        private static void PlaceExitGate(MountainLayout layout, Terrain terrain, Transform parent)
        {
            List<Vector2> trail = layout.Trails[0].Points;
            int nearest = 0;
            for (int i = 1; i < trail.Count; i++)
            {
                if ((trail[i] - MountainLayout.Exit).sqrMagnitude < (trail[nearest] - MountainLayout.Exit).sqrMagnitude) { nearest = i; }
            }

            Vector2 forward = trail[Mathf.Min(nearest + 3, trail.Count - 1)] - trail[Mathf.Max(nearest - 3, 0)];
            var gate = (GameObject)PrefabUtility.InstantiatePrefab(MountainPlants.ExitGate, parent);
            gate.transform.SetPositionAndRotation(
                new Vector3(MountainLayout.Exit.x, GroundHeight(terrain, MountainLayout.Exit.x, MountainLayout.Exit.y), MountainLayout.Exit.y),
                Quaternion.LookRotation(new Vector3(forward.x, 0f, forward.y)));
        }

        /// <summary>판 진행이 읽을 자리들(탈출 지점, 좀비 후보, 좀비가 모이는 곳, 물건 자리)을 적어 둔다.</summary>
        private static void SetUpTrailMap(MountainLayout layout, Terrain terrain, GameObject root, List<Allike.Stage.LootArea> areas)
        {
            const int ZombieStep = 9, DenStep = 6, LootStep = 11;
            const float ExitClearance = 14f, SideReach = 3.2f, LootSideMin = 0.9f, LootSideMax = 1.5f, StartClearance = 18f;
            var random = new System.Random(Seed + 91);
            List<Vector3> zombies = new List<Vector3>(), dens = new List<Vector3>(), loot = new List<Vector3>();
            Vector3 OnGround(Vector2 p) => new Vector3(p.x, GroundHeight(terrain, p.x, p.y), p.y);
            for (int t = 0; t < layout.Trails.Count; t++)
            {
                List<Vector2> points = layout.Trails[t].Points;
                bool old = t == MountainLayout.OldTrailIndex;
                for (int i = 6; i < points.Count - 4; i += old ? DenStep : ZombieStep)
                {
                    Vector2 point = points[i] + new Vector2(Next(random, -SideReach, SideReach), Next(random, -SideReach, SideReach));
                    if (Vector2.Distance(point, MountainLayout.Exit) < ExitClearance) { continue; }
                    (old ? dens : zombies).Add(OnGround(point));
                }

                for (int i = 8; i < points.Count - 12; i += LootStep)
                {
                    Vector2 along = (points[i + 1] - points[i - 1]).normalized, side = new Vector2(-along.y, along.x) * (random.Next(2) == 0 ? 1f : -1f);
                    Vector2 point = points[i] + side * Next(random, LootSideMin, LootSideMax);
                    if (Vector2.Distance(point, MountainLayout.Exit) < ExitClearance || Vector2.Distance(point, MountainLayout.Start) < StartClearance) { continue; }
                    loot.Add(OnGround(point));
                }
            }

            // 볼거리마다 둘레에 두 자리씩.
            foreach (Vector2 landmark in new[] { MountainLayout.Camp, MountainLayout.Lookout, MountainLayout.Hut, MountainLayout.Cairns })
            {
                for (int i = 0; i < 2; i++) { dens.Add(OnGround(landmark + new Vector2(Next(random, -4f, 4f), Next(random, 1f, 4.5f)))); }
            }

            root.AddComponent<Allike.Stage.TrailMap>().SetUp(root.transform.Find("TrailPoints/Exit"), zombies, dens, loot, areas);
        }

        /// <summary>시험용: 출발점에서 탈출 지점까지 길을 따라가는 점들 (1m 간격, 땅 높이).</summary>
        public static List<Vector3> RouteToExit(bool useOldTrail)
        {
            var layout = new MountainLayout();
            Terrain terrain = Terrain.activeTerrain;
            var route = new List<Vector3>();
            foreach (Vector2 p in layout.ShortestPath(MountainLayout.Start, MountainLayout.Exit, useOldTrail))
            {
                route.Add(new Vector3(p.x, GroundHeight(terrain, p.x, p.y), p.y));
            }

            return route;
        }

        private static void PlacePlayer(MountainLayout layout, Terrain terrain)
        {
            GameObject player = GameObject.FindWithTag("Player");
            Vector2 start = MountainLayout.Start, next = layout.Trails[0].Points[9];
            player.transform.SetPositionAndRotation(
                new Vector3(start.x, GroundHeight(terrain, start.x, start.y) + 1f, start.y),
                Quaternion.LookRotation(new Vector3(next.x - start.x, 0f, next.y - start.y)));
            player.transform.Find("Weapon/Flashlight").GetComponent<Light>().intensity = FlashlightIntensity;
        }

        /// <summary>숲보다 달빛을 조금 더 준다: 나무가 빽빽해 숲과 같은 값이면 손전등 밖이 새까맣다. 안개(보이는 거리)는 숲과 같다.</summary>
        private static void SetNightLight()
        {
            RenderSettings.ambientSkyColor = new Color(0.075f, 0.1f, 0.145f);
            RenderSettings.ambientEquatorColor = new Color(0.055f, 0.075f, 0.1f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.05f, 0.06f);
            RenderSettings.sun.intensity = 0.22f;
        }

        // ---------------------------------------------------------------- 도우미

        private static float GroundHeight(Terrain terrain, float x, float z) => terrain.terrainData.GetInterpolatedHeight(x / MountainLayout.Size, z / MountainLayout.Size);
        private static float Steepness(Terrain terrain, float x, float z) => terrain.terrainData.GetSteepness(x / MountainLayout.Size, z / MountainLayout.Size);

        private static void Scatter(System.Random random, int attempts, System.Action<float, float> tryPlace)
        {
            for (int i = 0; i < attempts; i++)
            {
                var point = new Vector2(Next(random, 2f, MountainLayout.Size - 2f), Next(random, 2f, MountainLayout.Size - 2f));
                if (Vector2.Distance(point, MountainLayout.Exit) < ExitTreeClearance) { continue; }
                tryPlace(point.x, point.y);
            }
        }

        private static Transform Group(Transform parent, string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static float Next(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);

        /// <summary>이미 심은 것과의 간격을 빨리 확인하는 격자.</summary>
        private sealed class Spacing
        {
            private readonly float cell;
            private readonly Dictionary<Vector2Int, List<Vector2>> cells = new Dictionary<Vector2Int, List<Vector2>>();

            public Spacing(float cell) { this.cell = cell; }

            public void Add(float x, float z)
            {
                Vector2Int key = Key(x, z);
                if (!cells.TryGetValue(key, out List<Vector2> list)) { cells[key] = list = new List<Vector2>(); }
                list.Add(new Vector2(x, z));
            }

            public bool IsFree(float x, float z, float distance)
            {
                int reach = Mathf.CeilToInt(distance / cell);
                Vector2Int key = Key(x, z);
                for (int dz = -reach; dz <= reach; dz++)
                {
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        if (!cells.TryGetValue(new Vector2Int(key.x + dx, key.y + dz), out List<Vector2> list)) { continue; }
                        foreach (Vector2 p in list)
                        {
                            if ((p - new Vector2(x, z)).sqrMagnitude < distance * distance) { return false; }
                        }
                    }
                }

                return true;
            }

            private Vector2Int Key(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / cell), Mathf.FloorToInt(z / cell));
        }
    }
}
