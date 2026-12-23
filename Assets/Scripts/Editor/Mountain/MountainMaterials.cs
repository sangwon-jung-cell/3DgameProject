using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Allike.EditorTools.Mountain
{
    /// <summary>산 맵의 머티리얼과 지형 바닥 레이어. 이미 있으면 값만 다시 넣어 참조가 안 끊긴다.</summary>
    internal static class MountainMaterials
    {
        public const string Folder = "Assets/Materials/Mountain";
        public const float LeafCutoff = 0.4f;

        /// <summary>달빛 줄기가 완전히 사라지는 / 다 보이는 카메라 거리 (m).</summary>
        private const float BeamFadeNear = 1.5f;
        private const float BeamFadeFar = 7f;

        public static Material Bark => Load("M_BarkMoss");
        public static Material Rock => Load("M_RockMoss");
        public static Material Leaves => Load("M_TreeLeaves");
        public static Material LeavesFlower => Load("M_TreeLeavesFlower");
        public static Material Fern => Load("M_Fern");
        public static Material Grass => Load("M_GrassTuft");
        public static Material MoonBeam => Load("M_MoonBeam");
        public static Material Lantern => Load("M_Lantern");
        public static Material Terrain => Load("M_MountainTerrain");
        public static Material Planks => Load("M_Planks");
        public static Material SignPaint => Load("M_SignPaint");
        public static Material TrailMap => Load("M_TrailMap");
        public static Material TentCloth => Load("M_TentCloth");
        public static Material Charred => Load("M_Charred");
        public static Material Ember => Load("M_Ember");

        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder);
            Solid("M_BarkMoss", "T_BarkMoss", 1f);
            Solid("M_RockMoss", "T_RockMoss", 1f);
            Leaf("M_TreeLeaves", "T_Leaves");
            Leaf("M_TreeLeavesFlower", "T_LeavesFlower");
            Leaf("M_Fern", "T_Fern");
            Leaf("M_GrassTuft", "T_GrassTuft");
            BuildMoonBeam();
            BuildLantern();
            Solid("M_Planks", "T_Planks", 1f);
            Plain("M_SignPaint", new Color(0.92f, 0.88f, 0.74f), false);
            Plain("M_TentCloth", new Color(0.4f, 0.31f, 0.16f), true);
            Plain("M_Charred", new Color(0.035f, 0.03f, 0.028f), false);
            Material ember = GetOrCreate("M_Ember", "Universal Render Pipeline/Unlit");
            ember.SetColor("_BaseColor", new Color(1f, 0.34f, 0.08f));
            EditorUtility.SetDirty(ember);
            GetOrCreate("M_MountainTerrain", "Universal Render Pipeline/Terrain/Lit");

            Layer("TL_ForestFloor", "T_ForestFloor", 2.2f);
            Layer("TL_Trail", "T_TrailDirt", 2.0f);
            Layer("TL_Moss", "T_MossGround", 1.8f);
            Layer("TL_Rock", "T_RockGround", 3.5f);
            AssetDatabase.SaveAssets();
        }

        /// <summary>바닥 무늬 순서: 0 낙엽 흙, 1 흙길, 2 이끼, 3 바위.</summary>
        public static TerrainLayer[] TerrainLayers => new[]
        {
            LoadLayer("TL_ForestFloor"), LoadLayer("TL_Trail"), LoadLayer("TL_Moss"), LoadLayer("TL_Rock"),
        };

        private static void Solid(string name, string texture, float normalScale)
        {
            Material material = GetOrCreate(name, "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", MountainTextures.Load(texture));
            material.SetTexture("_BumpMap", MountainTextures.Load(texture + "_N"));
            material.SetFloat("_BumpScale", normalScale);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Smoothness", 0.12f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        /// <summary>무늬 없는 단색 (페인트·천·숯).</summary>
        private static void Plain(string name, Color color, bool twoSided)
        {
            Material material = GetOrCreate(name, "Universal Render Pipeline/Lit");
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.05f);
            material.SetFloat("_Cull", (float)(twoSided ? CullMode.Off : CullMode.Back));
            material.doubleSidedGI = twoSided;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        /// <summary>지도판 그림은 길 모양이 정해진 뒤에 그려지므로 따로 만든다.</summary>
        public static void BuildTrailMap()
        {
            Material material = GetOrCreate("M_TrailMap", "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", MountainTextures.Load("T_TrailMap"));
            material.SetColor("_BaseColor", new Color(0.8f, 0.8f, 0.8f));
            material.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(material);
        }

        /// <summary>잎: 투명한 곳을 잘라 내고 양면을 그린다.</summary>
        private static void Leaf(string name, string texture)
        {
            Material material = GetOrCreate(name, "Universal Render Pipeline/Lit");
            material.SetTexture("_BaseMap", MountainTextures.Load(texture));
            material.SetFloat("_AlphaClip", 1f);
            material.SetFloat("_Cutoff", LeafCutoff);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_Smoothness", 0.15f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.SetOverrideTag("RenderType", "TransparentCutout");
            material.renderQueue = (int)RenderQueue.AlphaTest;
            material.doubleSidedGI = true;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        /// <summary>
        /// 달빛 줄기: 빛을 더하기만 하는 투명. 값이 작아야 안개 속 빛처럼 보인다.
        /// 파티클용 셰이더를 쓰는 건 카메라 가까이서 옅어지는 기능 때문이다 (빛 안에 들어가도 잘린 면이 안 보이게).
        /// </summary>
        private static void BuildMoonBeam()
        {
            Material material = GetOrCreate("M_MoonBeam", "Universal Render Pipeline/Particles/Unlit");
            material.SetTexture("_BaseMap", MountainTextures.Load("T_MoonBeam"));
            material.SetColor("_BaseColor", new Color(0.42f, 0.52f, 0.72f, 0.045f));
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 2f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.One);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetFloat("_CameraFadingEnabled", 1f);
            material.SetFloat("_CameraNearFadeDistance", BeamFadeNear);
            material.SetFloat("_CameraFarFadeDistance", BeamFadeFar);
            material.SetVector("_CameraFadeParams", new Vector4(BeamFadeNear, 1f / (BeamFadeFar - BeamFadeNear), 0f, 0f));
            material.EnableKeyword("_FADING_ON");
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
        }

        /// <summary>출구 등불. 빛을 안 받아도 스스로 밝다.</summary>
        private static void BuildLantern()
        {
            Material material = GetOrCreate("M_Lantern", "Universal Render Pipeline/Unlit");
            material.SetColor("_BaseColor", new Color(1f, 0.78f, 0.42f));
            EditorUtility.SetDirty(material);
        }

        private static void Layer(string name, string texture, float tileSize)
        {
            string path = $"{Folder}/{name}.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (layer == null)
            {
                layer = new TerrainLayer();
                AssetDatabase.CreateAsset(layer, path);
            }

            layer.diffuseTexture = MountainTextures.Load(texture);
            layer.normalMapTexture = MountainTextures.Load(texture + "_N");
            layer.tileSize = new Vector2(tileSize, tileSize);
            // 기본값은 그림의 투명도를 매끄러움으로 읽어서, 바위 비탈이 젖은 것처럼 반짝였다.
            layer.smoothnessSource = TerrainLayerSmoothnessSource.ConstantOnly;
            layer.smoothness = 0f;
            layer.metallic = 0f;
            EditorUtility.SetDirty(layer);
        }

        private static Material GetOrCreate(string name, string shader)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader.name != shader) { material.shader = Shader.Find(shader); }

            return material;
        }

        private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{name}.mat");
        private static TerrainLayer LoadLayer(string name) => AssetDatabase.LoadAssetAtPath<TerrainLayer>($"{Folder}/{name}.terrainlayer");
    }
}
