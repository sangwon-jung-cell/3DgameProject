using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Allike.EditorTools.Mountain;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Allike.EditorTools.Weapons
{
    /// <summary>
    /// 총 5종의 겉모습(메시·무늬·머티리얼)을 코드로 만들어 1인칭 총 프리팹에 입힌다. 모양은 GunModels.
    /// 재장전 때 움직이는 조각은 있던 오브젝트를 그대로 쓴다 → ViewModelReloadMotion의 연결과 시간표가 안 바뀐다.
    /// </summary>
    public static class GunModelMaker
    {
        private const string MeshFolder = "Assets/Models/Weapons";
        private const string TextureFolder = "Assets/Textures/Weapons";
        private const string MaterialFolder = "Assets/Materials";
        private const string PrefabFolder = "Assets/Prefabs/Weapons";
        private const string BodyName = "Body", MuzzleName = "Muzzle";
        private const int Size = 512;

        [MenuItem("Allike/Weapon/Rebuild Gun Models")]
        public static void BuildAll()
        {
            Directory.CreateDirectory(MeshFolder);
            Directory.CreateDirectory(TextureFolder);
            BuildTextures();
            BuildGuns();
        }

        /// <summary>무늬는 두고 머티리얼과 모양만 다시 만든다.</summary>
        public static void BuildGuns()
        {
            Dictionary<GunSkin, Material> skins = BuildMaterials();
            foreach (GunModel gun in GunModels.All()) { Dress(gun, skins); }
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------- 프리팹

        private static void Dress(GunModel gun, IReadOnlyDictionary<GunSkin, Material> skins)
        {
            using var scope = new PrefabUtility.EditPrefabContentsScope($"{PrefabFolder}/VM_{gun.Name}.prefab");
            Transform root = scope.prefabContentsRoot.transform;
            foreach (Transform child in root.Cast<Transform>().ToArray())
            {
                bool isKept = child.name == BodyName || child.name == MuzzleName || gun.Moving.Any(part => part.Name == child.name);
                if (!isKept) { UnityEngine.Object.DestroyImmediate(child.gameObject); }
            }

            Transform body = root.Find(BodyName);
            if (body == null)
            {
                body = new GameObject(BodyName) { layer = root.gameObject.layer }.transform;
                body.SetParent(root, false);
                body.SetAsFirstSibling();
            }

            Put(gun.Name, body, gun.Body, skins);

            foreach (GunModel.Part part in gun.Moving)
            {
                Transform target = root.Find(part.Name);
                if (target == null) { throw new InvalidOperationException($"VM_{gun.Name}에 움직이는 조각 {part.Name}이 없습니다."); }

                foreach (Transform child in target.Cast<Transform>().ToArray()) { UnityEngine.Object.DestroyImmediate(child.gameObject); }
                target.localPosition = part.Position;
                target.localRotation = Quaternion.Euler(part.Tilt, 0f, 0f);
                target.localScale = Vector3.one;
                Put(gun.Name, target, part.Mesh, skins);
            }
        }

        private static void Put(string gun, Transform target, GunMesh shape, IReadOnlyDictionary<GunSkin, Material> skins)
        {
            if (!target.TryGetComponent(out MeshFilter filter)) { filter = target.gameObject.AddComponent<MeshFilter>(); }
            if (!target.TryGetComponent(out MeshRenderer renderer)) { renderer = target.gameObject.AddComponent<MeshRenderer>(); }

            filter.sharedMesh = shape.Save($"{MeshFolder}/Mesh_{gun}_{target.name}.asset");
            renderer.sharedMaterials = shape.Skins.Select(skin => skins[skin]).ToArray();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------------------------------------------------------------- 머티리얼

        private static Dictionary<GunSkin, Material> BuildMaterials() => new Dictionary<GunSkin, Material>
        {
            // 주변 반사가 없는 밤이라 금속(metallic)으로 두면 새까맣게 나온다 → 색과 반들거림으로만 쇠를 흉내 낸다.
            [GunSkin.Steel] = Lit("M_Gun", "Steel", new Color(0.150f, 0.158f, 0.175f), 0.62f, 0.5f),
            [GunSkin.Worn] = Lit("M_GunWorn", "Steel", new Color(0.36f, 0.37f, 0.39f), 0.7f, 0.4f),
            [GunSkin.Magazine] = Lit("M_GunMagazine", "Steel", new Color(0.215f, 0.225f, 0.235f), 0.5f, 0.7f),
            [GunSkin.Polymer] = Lit("M_GunPolymer", "Polymer", new Color(0.088f, 0.092f, 0.098f), 0.36f, 0.18f),
            [GunSkin.Grip] = Lit("M_GunGrip", "Polymer", new Color(0.078f, 0.081f, 0.086f), 0.3f, 0.8f),
            [GunSkin.Wood] = Lit("M_GunWood", "Walnut", new Color(0.56f, 0.54f, 0.5f), 0.46f, 0.5f),
            [GunSkin.Dark] = Lit("M_GunDark", null, new Color(0.012f, 0.012f, 0.014f), 0.25f, 0f),
            [GunSkin.Glass] = Lit("M_GunGlass", null, new Color(0.02f, 0.035f, 0.06f), 0.94f, 0f, new Color(0.004f, 0.010f, 0.018f)),
            [GunSkin.Brass] = Lit("M_GunBrass", "Steel", new Color(0.72f, 0.5f, 0.2f), 0.68f, 0.3f),
            [GunSkin.Hull] = Lit("M_GunHull", null, new Color(0.42f, 0.035f, 0.03f), 0.5f, 0f),
            [GunSkin.Dot] = Lit("M_GunDot", null, new Color(0.15f, 0.36f, 0.18f), 0.2f, 0f, new Color(0.04f, 0.19f, 0.07f)),
        };

        /// <summary>머티리얼을 만들거나 고친다. 있던 머티리얼은 파일을 그대로 써서 연결이 안 끊긴다.</summary>
        private static Material Lit(string name, string texture, Color tint, float smoothness, float relief, Color? glow = null)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", 0f);
            if (texture != null)
            {
                material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{texture}.png"));
                material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{TextureFolder}/{texture}_Normal.png"));
                material.SetFloat("_BumpScale", relief);
                material.EnableKeyword("_NORMALMAP");

                // 무늬의 알파 = 반들거리는 정도 (손때·긁힌 자리가 빛에 드러난다)
                material.SetFloat("_SmoothnessTextureChannel", 1f);
                material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            }

            if (glow.HasValue)
            {
                material.SetColor("_EmissionColor", glow.Value);
                material.EnableKeyword("_EMISSION");
                // None으로 두면 유니티가 저장할 때 _EMISSION을 꺼 버린다.
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------------------------------------------------------------- 무늬

        private delegate Color PixelAt(float u, float v, out float height);

        private static void BuildTextures()
        {
            // 쇠: 옅은 얼룩 + 길이 방향으로 난 가는 긁힘
            Paint("Steel", 1.6f, (float u, float v, out float height) =>
            {
                float cloud = MapNoise.TileFbm(u, v, 4, 4, 4, 11), grain = MapNoise.TileFbm(u, v, 64, 64, 2, 23), brushed = MapNoise.TileFbm(u, v, 5, 120, 2, 37);
                float scratch = Mathf.Clamp01(MapNoise.TileFbm(u, v, 3, 70, 1, 51) * 3.2f - 1.75f) * Mathf.Clamp01(MapNoise.TileFbm(u, v, 6, 5, 2, 67) * 3f);
                height = grain * 0.05f + brushed * 0.03f - scratch * 0.3f;
                float value = 0.82f + cloud * 0.13f + grain * 0.05f + brushed * 0.05f + scratch * 0.4f;
                return new Color(value, value, value, Mathf.Clamp01(0.85f + cloud * 0.35f + scratch * 0.2f));
            });

            // 플라스틱: 오돌토돌한 알갱이
            Paint("Polymer", 3.2f, (float u, float v, out float height) =>
            {
                float bumps = Mathf.Abs(MapNoise.TileFbm(u, v, 40, 40, 2, 5)), cloud = MapNoise.TileFbm(u, v, 5, 5, 3, 9);
                height = Mathf.Sqrt(bumps) * 0.55f;
                float value = 0.86f + cloud * 0.1f + bumps * 0.12f;
                return new Color(value, value, value, Mathf.Clamp01(0.8f + cloud * 0.35f + bumps * 0.2f));
            });

            // 호두나무: 길게 흐르는 결 + 짧고 어두운 물관
            Color dark = new Color(0.17f, 0.085f, 0.045f), light = new Color(0.50f, 0.29f, 0.16f);
            Paint("Walnut", 1.8f, (float u, float v, out float height) =>
            {
                float bend = MapNoise.TileFbm(u, v, 2, 3, 3, 71) * 0.09f;
                float rings = Mathf.Sin((v + bend) * Mathf.PI * 2f * 9f) * 0.5f + 0.5f, streak = MapNoise.TileFbm(u, v + bend, 3, 46, 3, 83);
                float pore = Mathf.Clamp01(MapNoise.TileFbm(u, v + bend, 34, 200, 1, 97) * 2.4f - 0.9f);
                Color color = Color.Lerp(dark, light, Mathf.Clamp01(0.36f + rings * 0.24f + streak * 0.5f)) * (1f - pore * 0.3f);
                height = streak * 0.05f - pore * 0.14f;
                color.a = Mathf.Clamp01(0.85f + streak * 0.2f - pore * 0.5f);
                return color;
            });

            AssetDatabase.Refresh();
            foreach (string name in new[] { "Steel", "Polymer", "Walnut" })
            {
                Import(name, false);
                Import(name + "_Normal", true);
            }
        }

        private static void Paint(string name, float relief, PixelAt pixelAt)
        {
            var colors = new Color[Size * Size];
            var heights = new float[Size * Size];
            for (int i = 0; i < colors.Length; i++) { colors[i] = pixelAt((i % Size + 0.5f) / Size, (i / Size + 0.5f) / Size, out heights[i]); }

            var normals = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = heights[y * Size + (x + 1) % Size] - heights[y * Size + (x + Size - 1) % Size];
                    float dy = heights[(y + 1) % Size * Size + x] - heights[(y + Size - 1) % Size * Size + x];
                    Vector3 n = new Vector3(-dx * relief, -dy * relief, 1f).normalized;
                    normals[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f);
                }
            }

            WritePng(name, colors);
            WritePng(name + "_Normal", normals);
        }

        private static void WritePng(string name, Color[] colors)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.SetPixels(colors);
            File.WriteAllBytes($"{TextureFolder}/{name}.png", texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        private static void Import(string name, bool normalMap)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{TextureFolder}/{name}.png");
            importer.textureType = normalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
        }
    }
}
