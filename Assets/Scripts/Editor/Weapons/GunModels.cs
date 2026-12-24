using System.Collections.Generic;
using UnityEngine;

namespace Allike.EditorTools.Weapons
{
    /// <summary>총 한 자루: 안 움직이는 몸통과, 재장전·발사 때 따로 움직이는 조각들.</summary>
    internal sealed class GunModel
    {
        public sealed class Part
        {
            /// <summary>프리팹에 있는 오브젝트 이름. ViewModelReloadMotion이 이 오브젝트를 움직인다.</summary>
            public string Name;
            public Vector3 Position;

            /// <summary>x축으로 기운 각도 (도). 탄창은 자기 아래쪽으로 빠지므로 꽂힌 각도와 같아야 한다.</summary>
            public float Tilt;
            public GunMesh Mesh;
        }

        public string Name;
        public GunMesh Body;
        public readonly List<Part> Moving = new List<Part>();
    }

    /// <summary>
    /// 총 5종의 모양. 실제 총의 치수를 따르되 특정 제품의 표시는 넣지 않는다.
    /// 1인칭에서는 총의 뒤·위·왼쪽만 보이므로 그쪽에 부품을 더 붙인다. 총구 자리(Muzzle)는 예전 그대로다.
    /// </summary>
    internal static class GunModels
    {
        public static IEnumerable<GunModel> All() => new[] { Pistol(), Smg(), Rifle(), Shotgun(), Sniper() };

        /// <summary>기운 물건(손잡이·탄창)의 자기 좌표 (앞뒤 z, 위아래 y) → 총 좌표.</summary>
        private static Vector2 Tilted(Vector3 pivot, float tilt, float z, float y)
        {
            float cos = Mathf.Cos(tilt * Mathf.Deg2Rad), sin = Mathf.Sin(tilt * Mathf.Deg2Rad);
            return new Vector2(pivot.z + z * cos + y * sin, pivot.y + y * cos - z * sin);
        }

        /// <summary>권총 손잡이 모양의 플라스틱 손잡이. top·bottom은 자기 좌표의 위아래 끝.</summary>
        private static void PistolGrip(GunMesh mesh, GunSkin skin, Vector3 pivot, float tilt, float top, float bottom, float depth, float width)
        {
            float half = depth * 0.5f;
            mesh.Side(skin, new Outline()
                .P(Tilted(pivot, tilt, half * 0.9f, top)).P(Tilted(pivot, tilt, half, top * 0.35f), 0.02f).P(Tilted(pivot, tilt, half * 0.86f, bottom * 0.45f), 0.03f).P(Tilted(pivot, tilt, half * 1.02f, bottom), 0.005f)
                .P(Tilted(pivot, tilt, -half * 1.02f, bottom), 0.006f).P(Tilted(pivot, tilt, -half * 1.12f, bottom * 0.45f), 0.05f).P(Tilted(pivot, tilt, -half * 0.86f, top * 0.55f), 0.02f).P(Tilted(pivot, tilt, -half * 1.15f, top)), width, width * 0.34f, 5);
        }

        // ---------------------------------------------------------------- 권총

        private static GunModel Pistol()
        {
            const float Tilt = 15f;
            var grip = new Vector3(0f, -0.07f, -0.045f);
            var gun = new GunModel { Name = "Pistol" };

            // 슬라이드: 위를 깎은 네모 쇳덩이. 뒤로 밀려도 총열은 몸통에 남는다.
            var slide = new GunMesh();
            slide.Cross(GunSkin.Steel, Outline.Mirrored((0.0135f, 0.0068f, 0.0006f), (0.0135f, 0.0312f, 0.0022f), (0.0088f, 0.0395f, 0.0022f)), -0.075f, 0.115f, 0.0014f);
            for (int side = -1; side <= 1; side += 2)
            {
                slide.Serrations(side, 0.0135f, -0.0695f, 0.0085f, 0.0300f, 8, 0.0043f, 0.0045f);
                slide.Serrations(side, 0.0135f, 0.0780f, 0.0085f, 0.0300f, 6, 0.0043f, 0.0045f);
            }

            // 탄피 나오는 곳 (오른쪽 위): 어두운 틈 안에 총열 윗면이 보인다
            Outline Port(float grow) => new Outline().P(-0.0035f, 0.0390f).P(-0.0035f, 0.0395f + grow).P(0.0089f + grow, 0.0395f + grow, 0.002f).P(0.0135f + grow, 0.0313f + grow, 0.002f).P(0.0135f + grow, 0.0215f).P(0.0125f, 0.0215f).P(0.0125f, 0.0308f).P(0.0082f, 0.0385f);
            slide.Cross(GunSkin.Dark, Port(0.0002f), -0.0055f, 0.0405f, 0f);
            slide.Cross(GunSkin.Worn, Port(0.0005f), -0.0015f, 0.0385f, 0.0003f);
            slide.Box(GunSkin.Worn, new Vector3(0.0134f, 0.0262f, -0.0150f), new Vector3(0.0016f, 0.0042f, 0.0170f), 0.0004f);

            // 뒤판과 가늠자·가늠쇠 (밤에 보이는 옅은 야광 점)
            slide.Cross(GunSkin.Polymer, Outline.Mirrored((0.0108f, 0.0092f, 0.0015f), (0.0108f, 0.0302f, 0.002f), (0.0072f, 0.0364f, 0.002f)), -0.0757f, -0.0740f, 0.0004f);
            slide.Lathe(GunSkin.Dark, new Vector3(0f, 0.0225f, -0.0757f), Vector3.back, 16, (0f, 0.0031f), (0.0002f, 0.0031f), (0.0002f, 0f));
            slide.Cross(GunSkin.Steel, new Outline().P(-0.0105f, 0.0390f).P(0.0105f, 0.0390f).P(0.0092f, 0.0468f, 0.001f).P(0.0019f, 0.0468f).P(0.0019f, 0.0428f).P(-0.0019f, 0.0428f).P(-0.0019f, 0.0468f).P(-0.0092f, 0.0468f, 0.001f), -0.0700f, -0.0590f, 0.0005f);
            slide.Side(GunSkin.Steel, new Outline().P(0.0920f, 0.0390f).P(0.1070f, 0.0390f).P(0.1050f, 0.0425f).P(0.0965f, 0.0466f, 0.0006f).P(0.0935f, 0.0466f, 0.0004f), 0.0038f, 0.0004f);
            foreach (float x in new[] { -0.0056f, 0.0056f }) { Dot(slide, new Vector3(x, 0.0444f, -0.0700f), 0.0012f); }
            Dot(slide, new Vector3(0f, 0.0444f, 0.0933f), 0.0011f);
            gun.Moving.Add(new GunModel.Part { Name = "SlideAssembly", Mesh = slide });

            var body = new GunMesh();
            body.Barrel(GunSkin.Worn, 0.0265f, -0.004f, 0.1185f, 0.0072f, 0.0046f);
            body.Lathe(GunSkin.Dark, new Vector3(0f, 0.0125f, 0f), Vector3.forward, 14, (0.10f, 0.0036f), (0.1162f, 0.0036f), (0.1162f, 0f));

            // 몸통(플라스틱): 앞은 레일, 뒤는 손등을 덮는 꼬리
            body.Side(GunSkin.Polymer, new Outline().P(0.1000f, 0.0054f).P(-0.0790f, 0.0054f, 0.001f).P(-0.0850f, 0.0010f, 0.003f).P(-0.0660f, -0.0120f, 0.012f).P(-0.0620f, -0.0260f).P(-0.0080f, -0.0260f).P(-0.0040f, -0.0125f, 0.008f).P(0.0320f, -0.0100f, 0.01f).P(0.0420f, -0.0078f, 0.01f).P(0.1000f, -0.0078f, 0.004f), 0.0262f, 0.0024f, 3);
            body.Box(GunSkin.Dark, new Vector3(0f, 0.0061f, 0.0110f), new Vector3(0.0236f, 0.0020f, 0.1720f), 0f);
            foreach (float z in new[] { 0.058f, 0.072f, 0.086f }) { body.Box(GunSkin.Dark, new Vector3(0f, -0.0072f, z), new Vector3(0.0215f, 0.0016f, 0.0045f), 0f); }
            for (int side = -1; side <= 1; side += 2) { body.Plate(GunSkin.Dark, side, 0.0131f, Outline.Rect(0.0500f, -0.0036f, 0.0960f, -0.0022f), 0.0001f, 0f); }

            PistolGrip(body, GunSkin.Grip, grip, Tilt, 0.0560f, -0.0530f, 0.0470f, 0.0300f);
            body.Trigger(GunSkin.Polymer, 0.0350f, -0.0120f, -0.0090f, 0.0290f, 0.0110f);

            // 왼쪽: 슬라이드 멈춤쇠, 분해 손잡이, 탄창 멈치 단추, 핀
            body.Plate(GunSkin.Steel, -1f, 0.0131f, new Outline().P(-0.0310f, -0.0022f, 0.0008f).P(-0.0040f, -0.0030f, 0.0008f).P(-0.0040f, 0.0010f, 0.0008f).P(-0.0190f, 0.0014f, 0.001f).P(-0.0210f, 0.0042f, 0.0008f).P(-0.0310f, 0.0042f, 0.0008f), 0.0022f, 0.0006f);
            body.Box(GunSkin.Steel, new Vector3(0f, 0.0014f, 0.0215f), new Vector3(0.0286f, 0.0042f, 0.0090f), 0.0006f);
            body.Lathe(GunSkin.Polymer, new Vector3(-0.0130f, -0.0205f, -0.0125f), Vector3.left, 16, (0f, 0.0044f), (0.0026f, 0.0044f), (0.0032f, 0.0036f), (0.0032f, 0f));
            for (int side = -1; side <= 1; side += 2) { body.Pin(side, 0.0131f, -0.0055f, 0.0060f, 0.0017f); body.Pin(side, 0.0131f, -0.0060f, -0.0560f, 0.0015f); }
            gun.Body = body;

            var magazine = new GunMesh();
            magazine.Side(GunSkin.Magazine, new Outline().P(-0.0170f, -0.0560f).P(0.0170f, -0.0560f).P(0.0170f, 0.0520f, 0.003f).P(-0.0170f, 0.0560f, 0.002f), 0.0215f, 0.003f, 2);
            magazine.Lathe(GunSkin.Brass, new Vector3(0f, 0.0575f, -0.0150f), Vector3.forward, 14, (0f, 0f), (0f, 0.0048f), (0.0190f, 0.0048f), (0.0245f, 0.0042f), (0.0290f, 0.0020f), (0.0295f, 0f));
            magazine.Side(GunSkin.Polymer, new Outline().P(-0.0255f, -0.0630f, 0.002f).P(0.0265f, -0.0630f, 0.003f).P(0.0265f, -0.0545f, 0.002f).P(-0.0255f, -0.0545f, 0.001f), 0.0300f, 0.0025f, 3);
            gun.Moving.Add(new GunModel.Part { Name = "Magazine", Position = grip, Tilt = Tilt, Mesh = magazine });
            return gun;
        }

        /// <summary>뒤에서 보이는 야광 점.</summary>
        private static void Dot(GunMesh mesh, Vector3 at, float radius) => mesh.Lathe(GunSkin.Dot, at, Vector3.back, 12, (-0.0002f, radius), (0.0002f, radius), (0.0002f, 0f));

        // ---------------------------------------------------------------- 기관단총

        private static GunModel Smg()
        {
            var gun = new GunModel { Name = "SMG" };
            var body = new GunMesh();

            // 둥근 철판 몸통 + 그 위 앞쪽으로 나란히 가는 장전 손잡이 관
            body.Cross(GunSkin.Steel, Outline.Mirrored((0.0165f, -0.0140f, 0.002f), (0.0165f, 0.0080f, 0.004f), (0.0185f, 0.0140f, 0.004f), (0.0185f, 0.0300f, 0.012f), (0.0080f, 0.0395f, 0.010f)), -0.1220f, 0.0980f, 0.0012f);
            for (int side = -1; side <= 1; side += 2)
            {
                body.Plate(GunSkin.Steel, side, 0.0185f, Outline.Rect(-0.1100f, 0.0165f, 0.0860f, 0.0205f, 0.0018f), 0.0011f, 0.0008f);
                body.Plate(GunSkin.Steel, side, 0.0165f, Outline.Rect(0.0060f, -0.0085f, 0.0880f, 0.0030f, 0.003f), 0.0012f, 0.0008f);
            }

            body.Plate(GunSkin.Dark, 1f, 0.0185f, Outline.Rect(-0.0080f, 0.0120f, 0.0440f, 0.0290f, 0.003f), 0.0002f, 0f);
            body.Plate(GunSkin.Worn, 1f, 0.0185f, Outline.Rect(-0.0050f, 0.0140f, 0.0410f, 0.0270f, 0.002f), 0.0005f, 0.0002f);
            body.Lathe(GunSkin.Steel, new Vector3(0f, 0.0405f, 0f), Vector3.forward, 20, (0.0780f, 0f), (0.0780f, 0.0085f), (0.0800f, 0.0095f), (0.2080f, 0.0095f), (0.2110f, 0.0080f), (0.2110f, 0f));
            body.Side(GunSkin.Dark, Outline.Rect(0.0850f, 0.0390f, 0.1930f, 0.0420f, 0.0014f), 0.0010f, 0f, 1, -0.0093f);

            // 총열과 총구
            body.Barrel(GunSkin.Steel, 0.015f, 0.0900f, 0.2380f, 0.0080f, 0.0045f);
            body.Lathe(GunSkin.Worn, new Vector3(0f, 0.015f, 0f), Vector3.forward, 20, (0.2130f, 0.0080f), (0.2130f, 0.0098f), (0.2190f, 0.0098f), (0.2190f, 0.0080f));

            // 총열 덮개: 손에 걸리는 줄이 난 플라스틱
            body.Cross(GunSkin.Polymer, Outline.Mirrored((0.0140f, -0.0170f, 0.007f), (0.0205f, -0.0060f, 0.008f), (0.0205f, 0.0240f, 0.008f), (0.0135f, 0.0310f, 0.004f)), 0.0960f, 0.1960f, 0.003f, 3);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++) { body.Plate(GunSkin.Grip, side, 0.0205f, Outline.Rect(0.1080f, -0.0040f + i * 0.0068f, 0.1840f, -0.0005f + i * 0.0068f, 0.0015f), 0.0013f, 0.001f); }
            }

            // 가늠쇠: 둥근 테 안의 기둥
            body.Side(GunSkin.Steel, new Outline().P(0.1960f, 0.0200f).P(0.2110f, 0.0200f).P(0.2080f, 0.0500f).P(0.1990f, 0.0500f), 0.0110f, 0.0012f);
            body.Lathe(GunSkin.Steel, new Vector3(0f, 0.0590f, 0f), Vector3.forward, 24, (0.1985f, 0.0095f), (0.1985f, 0.0120f), (0.2085f, 0.0120f), (0.2085f, 0.0095f), (0.1985f, 0.0095f));
            body.Box(GunSkin.Steel, new Vector3(0f, 0.0535f, 0.2035f), new Vector3(0.0018f, 0.0120f, 0.0022f), 0.0003f);
            Dot(body, new Vector3(0f, 0.0588f, 0.2024f), 0.0010f);

            // 가늠자: 돌리는 원통
            body.Box(GunSkin.Steel, new Vector3(0f, 0.0420f, -0.0920f), new Vector3(0.0170f, 0.0090f, 0.0260f), 0.0015f);
            body.Lathe(GunSkin.Steel, new Vector3(0f, 0.0560f, -0.0990f), Vector3.forward, 24, (0f, 0f), (0f, 0.0100f), (0.0010f, 0.0112f), (0.0130f, 0.0112f), (0.0140f, 0.0100f), (0.0140f, 0f));
            body.Lathe(GunSkin.Dark, new Vector3(0f, 0.0590f, -0.0990f), Vector3.back, 14, (0f, 0.0022f), (0.0002f, 0.0022f), (0.0002f, 0f));
            for (int side = -1; side <= 1; side += 2) { body.Box(GunSkin.Steel, new Vector3(side * 0.0128f, 0.0530f, -0.0920f), new Vector3(0.0020f, 0.0230f, 0.0170f), 0.0007f); }

            // 아래: 탄창 꽂는 틀, 방아쇠 뭉치와 손잡이
            body.Side(GunSkin.Steel, new Outline().P(0.0270f, -0.0120f).P(0.0290f, -0.0420f, 0.002f).P(0.0760f, -0.0480f, 0.003f).P(0.0770f, -0.0120f), 0.0315f, 0.0016f, 2);
            body.Side(GunSkin.Polymer, new Outline().P(0.0260f, -0.0110f).P(-0.1180f, -0.0110f).P(-0.1180f, -0.0240f, 0.004f).P(-0.0950f, -0.0350f, 0.010f).P(-0.0420f, -0.0350f, 0.005f).P(0.0260f, -0.0290f, 0.004f), 0.0350f, 0.0030f, 3);
            PistolGrip(body, GunSkin.Grip, new Vector3(0f, -0.0730f, -0.0720f), 17f, 0.0440f, -0.0480f, 0.0430f, 0.0330f);
            body.Trigger(GunSkin.Polymer, 0.0080f, -0.0440f, -0.0310f, 0.0300f, 0.0120f);
            Selector(body, new Vector3(0.0175f, -0.0200f, -0.0600f), 28f);
            body.Side(GunSkin.Steel, Outline.Rect(0.0120f, -0.0480f, 0.0220f, -0.0330f, 0.003f), 0.0150f, 0.0010f);
            for (int side = -1; side <= 1; side += 2) { body.Pin(side, 0.0175f, -0.0165f, 0.0160f, 0.0028f, true); body.Pin(side, 0.0165f, -0.0050f, -0.1080f, 0.0030f, true); }

            // 개머리판: 뒤 뚜껑에 바로 이어진 플라스틱
            body.Cross(GunSkin.Polymer, Outline.Mirrored((0.0180f, -0.0180f, 0.005f), (0.0200f, 0.0140f, 0.006f), (0.0195f, 0.0310f, 0.012f), (0.0080f, 0.0405f, 0.008f)), -0.1400f, -0.1200f, 0.0020f, 2);
            body.Side(GunSkin.Polymer, new Outline().P(-0.1300f, 0.0330f).P(-0.2400f, 0.0300f, 0.006f).P(-0.2480f, -0.0880f, 0.008f).P(-0.2280f, -0.0900f, 0.010f).P(-0.1950f, -0.0400f, 0.03f).P(-0.1300f, -0.0140f), 0.0300f, 0.0090f, 4);
            body.Side(GunSkin.Dark, new Outline().P(-0.2300f, 0.0305f, 0.004f).P(-0.2500f, 0.0305f, 0.004f).P(-0.2570f, -0.0915f, 0.004f).P(-0.2370f, -0.0915f, 0.004f), 0.0312f, 0.0070f, 4);
            StockDetails(body, 0.0150f, new Outline().P(-0.1520f, 0.0180f, 0.004f).P(-0.2180f, 0.0170f, 0.004f).P(-0.2200f, -0.0420f, 0.006f).P(-0.1900f, -0.0220f, 0.012f).P(-0.1520f, -0.0060f, 0.004f), -0.2090f, 0.0040f);
            gun.Body = body;

            // 앞으로 휜 탄창
            var magazine = new GunMesh();
            CurvedMagazine(magazine, 0.0230f, 0.0370f, 0.0760f, -0.0830f, 0.30f, 0.0330f, 2);
            gun.Moving.Add(new GunModel.Part { Name = "Magazine", Position = new Vector3(0f, -0.1100f, 0.0540f), Tilt = -3f, Mesh = magazine });

            // 장전 손잡이: 관 왼쪽으로 비스듬히 나온 손잡이
            var handle = new GunMesh();
            handle.Place = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, -14f));
            handle.Lathe(GunSkin.Worn, Vector3.zero, Vector3.left, 14, (0f, 0.0034f), (0.0120f, 0.0034f), (0.0125f, 0.0048f), (0.0300f, 0.0056f), (0.0325f, 0.0040f), (0.0325f, 0f));
            gun.Moving.Add(new GunModel.Part { Name = "ChargingHandle", Position = new Vector3(-0.0060f, 0.0405f, 0.1840f), Mesh = handle });
            return gun;
        }

        /// <summary>발사 방식 손잡이 (왼쪽).</summary>
        private static void Selector(GunMesh mesh, Vector3 at, float angle)
        {
            mesh.Lathe(GunSkin.Steel, new Vector3(-at.x, at.y, at.z), Vector3.left, 16, (-0.001f, 0.0058f), (0.0018f, 0.0058f), (0.0024f, 0.0050f), (0.0024f, 0f));
            mesh.Place = Matrix4x4.TRS(new Vector3(0f, at.y, at.z), Quaternion.Euler(angle, 0f, 0f), Vector3.one);
            mesh.Plate(GunSkin.Steel, -1f, at.x, Outline.Rect(-0.0030f, -0.0032f, 0.0220f, 0.0032f, 0.0025f), 0.0034f, 0.0010f);
            mesh.Place = Matrix4x4.identity;
        }

        /// <summary>개머리판 양옆: 살짝 솟은 오돌토돌한 판과 멜빵 구멍.</summary>
        private static void StockDetails(GunMesh mesh, float x, Outline panel, float slotZ, float slotY)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                mesh.Plate(GunSkin.Grip, side, x, panel, 0.0012f, 0.0010f);
                mesh.Plate(GunSkin.Dark, side, x + 0.0012f, Outline.Rect(slotZ - 0.0035f, slotY - 0.0130f, slotZ + 0.0035f, slotY + 0.0090f, 0.0033f), 0.0002f, 0f);
            }
        }

        /// <summary>앞으로 휜 상자 탄창. 자기 좌표에서 위 끝 top, 아래 끝 bottom, 휜 정도 bend(m⁻¹에 비례).</summary>
        private static void CurvedMagazine(GunMesh mesh, float width, float depth, float top, float bottom, float bend, float baseWidth, int ribs)
        {
            float length = top - bottom, half = depth * 0.5f;

            // 위쪽 삼분의 일은 곧고, 그 아래로 앞으로 휜다.
            mesh.Warp = p =>
            {
                float down = Mathf.Max(0f, (top - p.y) / length - 0.3f);
                return new Vector3(p.x, p.y, p.z + down * down * bend * length);
            };

            const int Steps = 14;
            Outline Shape(float back, float front, float from, float to)
            {
                var outline = new Outline();
                for (int i = 0; i <= Steps; i++) { outline.P(back, Mathf.Lerp(from, to, i / (float)Steps)); }
                for (int i = Steps; i >= 0; i--) { outline.P(front, Mathf.Lerp(from, to, i / (float)Steps)); }
                return outline;
            }

            mesh.Side(GunSkin.Magazine, Shape(-half, half, top, bottom), width, 0.0030f, 2);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < ribs; i++)
                {
                    float z = Mathf.Lerp(-half, half, (i + 1f) / (ribs + 1f));
                    mesh.Plate(GunSkin.Magazine, side, width * 0.5f, Shape(z - depth * 0.075f, z + depth * 0.075f, top - length * 0.22f, bottom + length * 0.06f), 0.0009f, 0.0007f);
                }
            }

            mesh.Side(GunSkin.Polymer, new Outline().P(-half - 0.0030f, bottom - 0.0060f, 0.002f).P(half + 0.0040f, bottom - 0.0060f, 0.003f).P(half + 0.0040f, bottom + 0.0040f, 0.002f).P(-half - 0.0030f, bottom + 0.0040f, 0.002f), baseWidth * 0.86f, 0.0020f, 2);
            mesh.Warp = null;

            // 맨 위에 보이는 탄 한 발
            mesh.Lathe(GunSkin.Brass, new Vector3(0f, top + 0.0010f, -half + 0.0030f), Vector3.forward, 14, (0f, 0f), (0f, 0.0050f), (depth * 0.55f, 0.0048f), (depth * 0.64f, 0.0033f), (depth * 0.86f, 0.0010f), (depth * 0.87f, 0f));
        }

        // ---------------------------------------------------------------- 소총

        private static GunModel Rifle()
        {
            const float Bore = 0.015f;
            var gun = new GunModel { Name = "Rifle" };
            var body = new GunMesh();

            // 윗몸통: 위가 평평하고 레일이 끝까지 이어진다
            body.Cross(GunSkin.Steel, Outline.Mirrored((0.0160f, -0.0060f, 0.001f), (0.0185f, 0.0010f, 0.004f), (0.0185f, 0.0240f, 0.008f), (0.0100f, 0.0360f, 0.004f)), -0.1480f, 0.0760f, 0.0014f);
            body.Rail(GunSkin.Steel, 0.0355f, -0.1180f, 0.2660f);
            body.Lathe(GunSkin.Steel, new Vector3(0.0150f, 0.0180f, -0.1050f), new Vector3(0.62f, 0f, -0.78f), 16, (0f, 0.0072f), (0.0160f, 0.0072f), (0.0165f, 0.0058f), (0.0210f, 0.0058f), (0.0220f, 0.0048f), (0.0220f, 0f));
            body.Plate(GunSkin.Dark, 1f, 0.0185f, Outline.Rect(-0.0560f, 0.0040f, 0.0180f, 0.0240f, 0.003f), 0.0002f, 0f);
            body.Plate(GunSkin.Magazine, 1f, 0.0185f, Outline.Rect(-0.0530f, 0.0060f, 0.0150f, 0.0220f, 0.003f), 0.0008f, 0.0005f);
            body.Side(GunSkin.Steel, new Outline().P(-0.0580f, 0.0060f).P(-0.0720f, 0.0060f, 0.002f).P(-0.0660f, 0.0280f, 0.004f).P(-0.0580f, 0.0280f), 0.0100f, 0.0020f, 2, 0.0180f);

            // 아랫몸통: 탄창 꽂는 틀까지 한 덩어리
            body.Side(GunSkin.Steel, new Outline().P(0.0740f, -0.0050f).P(-0.1480f, -0.0050f).P(-0.1520f, 0.0300f, 0.004f).P(-0.1620f, 0.0300f, 0.004f).P(-0.1620f, 0.0000f, 0.006f).P(-0.1350f, -0.0240f, 0.012f).P(-0.0500f, -0.0280f, 0.004f).P(0.0150f, -0.0280f, 0.003f).P(0.0230f, -0.0600f, 0.002f).P(0.0850f, -0.0530f, 0.003f).P(0.0790f, -0.0100f, 0.004f), 0.0330f, 0.0018f, 2);
            for (int side = -1; side <= 1; side += 2)
            {
                body.Plate(GunSkin.Steel, side, 0.0165f, new Outline().P(0.0270f, -0.0520f, 0.002f).P(0.0790f, -0.0460f, 0.002f).P(0.0740f, -0.0160f, 0.003f).P(0.0210f, -0.0180f, 0.003f), 0.0010f, 0.0008f);
                body.Pin(side, 0.0165f, -0.0100f, 0.0670f, 0.0034f);
                body.Pin(side, 0.0165f, -0.0090f, -0.1300f, 0.0034f);
                body.Pin(side, 0.0165f, -0.0160f, -0.0330f, 0.0018f);
                body.Pin(side, 0.0165f, -0.0130f, -0.0560f, 0.0018f);
                Selector(body, new Vector3(0.0165f, -0.0135f, -0.0780f), 0f);
            }

            // 왼쪽의 노리쇠 멈치, 오른쪽의 탄창 멈치
            body.Plate(GunSkin.Worn, -1f, 0.0165f, new Outline().P(-0.0030f, -0.0220f, 0.001f).P(0.0060f, -0.0220f, 0.001f).P(0.0060f, -0.0080f, 0.001f).P(0.0120f, -0.0040f, 0.001f).P(0.0120f, 0.0040f, 0.002f).P(-0.0050f, 0.0040f, 0.002f).P(-0.0050f, -0.0060f, 0.001f), 0.0030f, 0.0010f);
            body.Plate(GunSkin.Steel, 1f, 0.0165f, Outline.Rect(-0.0010f, -0.0200f, 0.0130f, -0.0090f, 0.002f), 0.0030f, 0.0010f);

            PistolGrip(body, GunSkin.Grip, new Vector3(0f, -0.0760f, -0.0930f), 22f, 0.0520f, -0.0500f, 0.0420f, 0.0300f);
            body.Trigger(GunSkin.Steel, 0.0130f, -0.0560f, -0.0260f, 0.0290f, 0.0110f);

            // 총열 덮개: 여덟모, 옆에 길쭉한 구멍들
            body.Cross(GunSkin.Polymer, Outline.Mirrored((0.0100f, -0.0140f, 0.002f), (0.0215f, -0.0030f, 0.002f), (0.0215f, 0.0230f, 0.002f), (0.0110f, 0.0355f, 0.002f)), 0.0790f, 0.2700f, 0.0020f, 2);
            body.Lathe(GunSkin.Steel, new Vector3(0f, 0.0100f, 0f), Vector3.forward, 20, (0.0740f, 0.0190f), (0.0790f, 0.0215f), (0.0840f, 0.0215f));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                {
                    float z = 0.0930f + i * 0.0350f;
                    body.Plate(GunSkin.Dark, side, 0.0215f, Outline.Rect(z, 0.0055f, z + 0.0260f, 0.0145f, 0.0044f), 0.0002f, 0f);
                }
            }

            // 총열, 가늠쇠 탑, 소염기
            body.Barrel(GunSkin.Steel, Bore, 0.2500f, 0.3930f, 0.0085f, 0.0040f);
            body.Lathe(GunSkin.Steel, new Vector3(0f, Bore, 0f), Vector3.forward, 20, (0.2850f, 0.0085f), (0.2850f, 0.0125f), (0.3180f, 0.0125f), (0.3180f, 0.0085f));
            body.Side(GunSkin.Steel, new Outline().P(0.2830f, 0.0180f).P(0.3190f, 0.0180f).P(0.3080f, 0.0560f, 0.003f).P(0.3080f, 0.0660f, 0.001f).P(0.2990f, 0.0660f, 0.001f).P(0.2990f, 0.0560f, 0.003f), 0.0100f, 0.0014f);
            Dot(body, new Vector3(0f, 0.0630f, 0.2990f), 0.0011f);
            body.Lathe(GunSkin.Steel, new Vector3(0f, Bore, 0f), Vector3.forward, 24, (0.3860f, 0.0085f), (0.3860f, 0.0108f), (0.4270f, 0.0108f), (0.4300f, 0.0092f), (0.4300f, 0.0050f));
            body.Lathe(GunSkin.Dark, new Vector3(0f, Bore, 0f), Vector3.forward, 24, (0.4300f, 0.0050f), (0.4120f, 0.0050f), (0.4120f, 0f));
            for (int i = 0; i < 6; i++)
            {
                body.Place = Matrix4x4.TRS(new Vector3(0f, Bore, 0.4090f), Quaternion.Euler(0f, 0f, 30f + i * 60f), Vector3.one);
                body.Box(GunSkin.Dark, new Vector3(0f, 0.0106f, 0f), new Vector3(0.0032f, 0.0006f, 0.0240f), 0f);
            }

            body.Place = Matrix4x4.identity;

            // 작은 조준경 (뒤에서 유리가 보인다)
            body.Box(GunSkin.Steel, new Vector3(0f, 0.0480f, -0.0050f), new Vector3(0.0230f, 0.0100f, 0.0360f), 0.0015f);
            var sight = new Vector3(0f, 0.0660f, -0.0330f);
            body.Lathe(GunSkin.Steel, sight, Vector3.forward, 28, (0.0060f, 0.0120f), (0f, 0.0128f), (0f, 0.0145f), (0.0015f, 0.0155f), (0.0100f, 0.0155f), (0.0115f, 0.0145f), (0.0480f, 0.0145f), (0.0495f, 0.0155f), (0.0600f, 0.0155f), (0.0615f, 0.0145f), (0.0615f, 0.0125f), (0.0560f, 0.0120f));
            body.Lathe(GunSkin.Glass, sight, Vector3.back, 28, (-0.0060f, 0.0121f), (-0.0050f, 0.0060f), (-0.0047f, 0f));
            body.Lathe(GunSkin.Glass, sight, Vector3.forward, 28, (0.0560f, 0.0121f), (0.0562f, 0f));
            body.Lathe(GunSkin.Steel, sight + new Vector3(0f, 0f, 0.0300f), Vector3.up, 18, (0.0100f, 0.0078f), (0.0195f, 0.0078f), (0.0205f, 0.0068f), (0.0205f, 0f));
            body.Lathe(GunSkin.Steel, sight + new Vector3(0f, 0f, 0.0300f), Vector3.right, 18, (0.0100f, 0.0078f), (0.0205f, 0.0078f), (0.0215f, 0.0068f), (0.0215f, 0f));
            body.Pin(-1f, 0.0115f, 0.0480f, -0.0050f, 0.0036f, true);

            // 개머리판: 관 위로 밀어 넣은 플라스틱
            body.Lathe(GunSkin.Steel, new Vector3(0f, Bore, 0f), Vector3.back, 22, (0.1560f, 0.0165f), (0.1610f, 0.0165f), (0.1610f, 0.0142f), (0.2900f, 0.0142f), (0.2900f, 0f));
            for (int i = 0; i < 6; i++)
            {
                body.Place = Matrix4x4.TRS(new Vector3(0f, Bore, 0f), Quaternion.Euler(0f, 0f, i * 60f), Vector3.one);
                body.Box(GunSkin.Dark, new Vector3(0f, 0.0158f, -0.1595f), new Vector3(0.0040f, 0.0018f, 0.0034f), 0f);
            }

            body.Place = Matrix4x4.identity;
            body.Side(GunSkin.Polymer, new Outline().P(-0.1980f, 0.0330f, 0.006f).P(-0.3260f, 0.0330f, 0.004f).P(-0.3320f, -0.0850f, 0.006f).P(-0.3150f, -0.0880f, 0.006f).P(-0.2700f, -0.0220f, 0.03f).P(-0.2050f, -0.0060f, 0.006f), 0.0370f, 0.0080f, 4);
            body.Side(GunSkin.Dark, new Outline().P(-0.3170f, 0.0335f, 0.003f).P(-0.3360f, 0.0335f, 0.004f).P(-0.3420f, -0.0890f, 0.004f).P(-0.3230f, -0.0890f, 0.003f), 0.0380f, 0.0070f, 4);
            StockDetails(body, 0.0185f, new Outline().P(-0.2120f, 0.0210f, 0.004f).P(-0.3060f, 0.0210f, 0.004f).P(-0.3090f, -0.0560f, 0.006f).P(-0.2740f, -0.0080f, 0.02f).P(-0.2120f, 0.0060f, 0.004f), -0.2960f, 0.0020f);
            gun.Body = body;

            var magazine = new GunMesh();
            CurvedMagazine(magazine, 0.0230f, 0.0590f, 0.0720f, -0.0780f, 0.26f, 0.0320f, 3);
            gun.Moving.Add(new GunModel.Part { Name = "Magazine", Position = new Vector3(0f, -0.0990f, 0.0600f), Tilt = -8f, Mesh = magazine });

            // 장전 손잡이: 레일 뒤끝에 걸친 T자
            var handle = new GunMesh();
            handle.Box(GunSkin.Steel, new Vector3(0f, 0f, 0.0200f), new Vector3(0.0120f, 0.0060f, 0.0500f), 0.0010f);
            handle.Cross(GunSkin.Steel, Outline.Mirrored((0.0250f, -0.0042f, 0.002f), (0.0260f, 0.0042f, 0.002f)), -0.0130f, -0.0010f, 0.0016f, 2);
            for (int side = -1; side <= 1; side += 2)
            {
                handle.Box(GunSkin.Steel, new Vector3(side * 0.0205f, 0f, 0.0020f), new Vector3(0.0090f, 0.0064f, 0.0080f), 0.0014f);
                for (int i = 0; i < 4; i++) { handle.Box(GunSkin.Dark, new Vector3(side * (0.0140f + i * 0.0030f), 0.0043f, -0.0070f), new Vector3(0.0011f, 0.0003f, 0.0090f), 0f); }
            }

            gun.Moving.Add(new GunModel.Part { Name = "ChargingHandle", Position = new Vector3(0f, 0.0350f, -0.1490f), Mesh = handle });
            return gun;
        }

        // ---------------------------------------------------------------- 산탄총

        private static GunModel Shotgun()
        {
            const float Bore = 0.020f, Tube = -0.0135f;
            var gun = new GunModel { Name = "Shotgun" };
            var body = new GunMesh();

            // 몸통: 통짜 쇠. 위는 둥글고 뒤는 개머리판 쪽으로 흘러내린다
            body.Side(GunSkin.Steel, new Outline().P(0.1120f, -0.0330f, 0.003f).P(0.1120f, 0.0350f, 0.003f).P(-0.0750f, 0.0350f, 0.02f).P(-0.1080f, 0.0200f, 0.012f).P(-0.1120f, -0.0260f, 0.004f).P(-0.0900f, -0.0330f, 0.006f), 0.0370f, 0.0085f, 5);
            body.Plate(GunSkin.Dark, 1f, 0.0185f, Outline.Rect(-0.0120f, 0.0000f, 0.0620f, 0.0230f, 0.004f), 0.0002f, 0f);
            body.Plate(GunSkin.Worn, 1f, 0.0185f, Outline.Rect(-0.0090f, 0.0025f, 0.0590f, 0.0205f, 0.003f), 0.0006f, 0.0003f);
            body.Box(GunSkin.Dark, new Vector3(0f, -0.0328f, 0.0500f), new Vector3(0.0230f, 0.0012f, 0.0840f), 0f);
            for (int side = -1; side <= 1; side += 2) { body.Pin(side, 0.0185f, -0.0220f, -0.0100f, 0.0030f); body.Pin(side, 0.0185f, -0.0220f, -0.0820f, 0.0030f); }

            // 총열, 총열 위 판(방열 간격이 있는 조준 판), 구슬 가늠쇠
            body.Barrel(GunSkin.Steel, Bore, 0.1050f, 0.5380f, 0.0115f, 0.0092f, 28);
            body.Box(GunSkin.Steel, new Vector3(0f, 0.0378f, 0.3200f), new Vector3(0.0078f, 0.0022f, 0.4240f), 0.0005f);
            for (int i = 0; i < 9; i++) { body.Box(GunSkin.Steel, new Vector3(0f, 0.0342f, 0.1300f + i * 0.0480f), new Vector3(0.0046f, 0.0064f, 0.0130f), 0.0005f); }
            body.Lathe(GunSkin.Brass, new Vector3(0f, 0.0388f, 0.5260f), Vector3.up, 14, (0f, 0.0012f), (0.0012f, 0.0024f), (0.0030f, 0.0024f), (0.0042f, 0.0012f), (0.0045f, 0f));
            Dot(body, new Vector3(0f, 0.0409f, 0.5237f), 0.0010f);

            // 탄이 들어가는 관과 앞 고리
            body.Lathe(GunSkin.Steel, new Vector3(0f, Tube, 0f), Vector3.forward, 24, (0.1050f, 0.0118f), (0.4560f, 0.0118f), (0.4560f, 0.0132f), (0.4760f, 0.0132f), (0.4790f, 0.0110f), (0.4790f, 0f));
            for (int i = 0; i < 10; i++)
            {
                body.Place = Matrix4x4.TRS(new Vector3(0f, Tube, 0.4665f), Quaternion.Euler(0f, 0f, i * 36f), Vector3.one);
                body.Box(GunSkin.Dark, new Vector3(0f, 0.0131f, 0f), new Vector3(0.0022f, 0.0006f, 0.0150f), 0f);
            }

            body.Place = Matrix4x4.identity;
            body.Cross(GunSkin.Steel, Outline.Mirrored((0.0100f, -0.0280f, 0.006f), (0.0145f, -0.0140f, 0.006f), (0.0070f, 0.0030f, 0.006f), (0.0140f, 0.0190f, 0.006f), (0.0090f, 0.0325f, 0.006f)), 0.4360f, 0.4500f, 0.0012f);

            body.Trigger(GunSkin.Steel, -0.0050f, -0.0850f, -0.0320f, 0.0290f, 0.0130f);

            // 개머리판: 호두나무 한 덩어리. 손목이 가늘고 뒤로 갈수록 넓다
            body.Warp = p => new Vector3(p.x * Mathf.Lerp(0.94f, 1.12f, Mathf.InverseLerp(-0.13f, -0.30f, p.z)), p.y, p.z);
            body.Side(GunSkin.Wood, new Outline().P(-0.1050f, 0.0220f).P(-0.1350f, 0.0150f, 0.03f).P(-0.1700f, 0.0000f, 0.04f).P(-0.2050f, 0.0060f, 0.02f).P(-0.3300f, -0.0100f, 0.003f).P(-0.3240f, -0.1260f, 0.006f).P(-0.2150f, -0.0800f, 0.04f).P(-0.1720f, -0.0880f, 0.014f).P(-0.1480f, -0.0800f, 0.012f).P(-0.1260f, -0.0420f, 0.03f).P(-0.1050f, -0.0300f), 0.0390f, 0.0155f, 6);
            body.Side(GunSkin.Dark, new Outline().P(-0.3080f, -0.0060f, 0.003f).P(-0.3440f, -0.0110f, 0.006f).P(-0.3390f, -0.1290f, 0.008f).P(-0.3020f, -0.1190f, 0.003f), 0.0392f, 0.0140f, 6);
            body.Warp = null;
            gun.Body = body;

            // 앞뒤로 미는 손잡이 + 몸통으로 들어가는 두 막대. 다 당겨도 몸통에 안 박히는 자리에 둔다
            var pump = new GunMesh();
            pump.Cross(GunSkin.Wood, Outline.Mirrored((0.0120f, -0.0200f, 0.009f), (0.0225f, -0.0060f, 0.010f), (0.0215f, 0.0130f, 0.006f), (0.0165f, 0.0170f, 0.004f)), -0.0650f, 0.0650f, 0.0040f, 4);
            for (int i = 0; i < 11; i++)
            {
                pump.Cross(GunSkin.Wood, Outline.Mirrored((0.0126f, -0.0213f, 0.009f), (0.0240f, -0.0062f, 0.010f), (0.0228f, 0.0105f, 0.005f), (0.0170f, 0.0120f, 0.003f)), -0.0510f + i * 0.0094f, -0.0450f + i * 0.0094f, 0.0012f, 2);
            }

            for (int side = -1; side <= 1; side += 2) { pump.Box(GunSkin.Worn, new Vector3(side * 0.0140f, 0.0040f, -0.1150f), new Vector3(0.0022f, 0.0080f, 0.1100f), 0.0005f); }
            gun.Moving.Add(new GunModel.Part { Name = "Pump", Position = new Vector3(0f, Tube, 0.2720f), Mesh = pump });

            // 넣는 탄: 빨간 통 + 놋쇠 바닥
            var shell = new GunMesh();
            shell.Lathe(GunSkin.Hull, Vector3.zero, Vector3.up, 20, (-0.0150f, 0.0102f), (0.0250f, 0.0102f), (0.0275f, 0.0088f), (0.0265f, 0.0040f), (0.0260f, 0f));
            shell.Lathe(GunSkin.Brass, Vector3.zero, Vector3.up, 20, (-0.0290f, 0f), (-0.0290f, 0.0114f), (-0.0272f, 0.0114f), (-0.0270f, 0.0105f), (-0.0145f, 0.0105f), (-0.0142f, 0.0100f));
            gun.Moving.Add(new GunModel.Part { Name = "Shell", Position = new Vector3(0f, -0.0350f, 0.0600f), Tilt = 298f, Mesh = shell });
            return gun;
        }

        // ---------------------------------------------------------------- 저격총

        private static GunModel Sniper()
        {
            const float Bore = 0.020f, ScopeHeight = 0.0790f;
            var gun = new GunModel { Name = "Sniper" };
            var body = new GunMesh();

            // 둥근 몸통과 앞으로 가늘어지는 총열, 총구 제동기
            body.Lathe(GunSkin.Steel, new Vector3(0f, Bore, 0f), Vector3.forward, 28, (-0.1180f, 0.0120f), (-0.1180f, 0.0160f), (-0.1160f, 0.0175f), (0.1220f, 0.0175f), (0.1240f, 0.0160f), (0.1240f, 0.0145f), (0.2200f, 0.0135f), (0.6550f, 0.0092f));
            body.Lathe(GunSkin.Steel, new Vector3(0f, Bore, 0f), Vector3.forward, 24, (0.6450f, 0.0092f), (0.6450f, 0.0125f), (0.7070f, 0.0125f), (0.7100f, 0.0110f), (0.7100f, 0.0052f));
            body.Lathe(GunSkin.Dark, new Vector3(0f, Bore, 0f), Vector3.forward, 20, (0.7100f, 0.0052f), (0.6900f, 0.0052f), (0.6900f, 0f));
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++) { body.Plate(GunSkin.Dark, side, 0.0122f, Outline.Rect(0.6560f + i * 0.0160f, 0.0140f, 0.6660f + i * 0.0160f, 0.0260f, 0.002f), 0.0005f, 0f); }
            }

            // 몸통 오른쪽: 탄피 나오는 곳과 노리쇠 손잡이가 지나는 홈
            body.Side(GunSkin.Dark, Outline.Rect(-0.0300f, 0.0190f, 0.0560f, 0.0320f, 0.004f), 0.0060f, 0.0010f, 1, 0.0136f);
            body.Side(GunSkin.Worn, Outline.Rect(-0.0270f, 0.0205f, 0.0530f, 0.0290f, 0.003f), 0.0064f, 0.0008f, 1, 0.0138f);
            body.Side(GunSkin.Dark, Outline.Rect(-0.1170f, 0.0150f, -0.0560f, 0.0240f, 0.002f), 0.0030f, 0.0005f, 1, 0.0165f);

            // 호두나무 총대: 앞손잡이에서 어깨까지 한 덩어리
            body.Warp = p => new Vector3(p.x * (p.z > 0.1f ? Mathf.Lerp(1f, 0.84f, Mathf.InverseLerp(0.1f, 0.34f, p.z)) : Mathf.Lerp(1f, 1.1f, Mathf.InverseLerp(-0.18f, -0.34f, p.z))), p.y, p.z);
            body.Side(GunSkin.Wood, new Outline().P(0.3400f, 0.0120f, 0.004f).P(0.3440f, -0.0060f, 0.012f).P(0.3300f, -0.0200f, 0.014f).P(0.1000f, -0.0340f, 0.05f).P(-0.0400f, -0.0380f, 0.02f).P(-0.0900f, -0.0360f, 0.012f).P(-0.1250f, -0.1020f, 0.014f).P(-0.1640f, -0.1000f, 0.014f).P(-0.1700f, -0.0600f, 0.025f).P(-0.2100f, -0.0600f, 0.03f).P(-0.3720f, -0.1160f, 0.005f).P(-0.3800f, 0.0080f, 0.003f).P(-0.2200f, 0.0180f, 0.012f).P(-0.1850f, -0.0020f, 0.03f).P(-0.1500f, -0.0060f, 0.03f).P(-0.1200f, 0.0130f, 0.012f), 0.0430f, 0.0150f, 6);
            body.Side(GunSkin.Dark, new Outline().P(-0.3580f, 0.0100f, 0.003f).P(-0.3940f, 0.0080f, 0.006f).P(-0.3870f, -0.1210f, 0.008f).P(-0.3510f, -0.1090f, 0.003f), 0.0432f, 0.0140f, 6);
            body.Warp = null;

            // 총열과 총대 사이 틈, 바닥 쇠판, 방아쇠
            body.Box(GunSkin.Dark, new Vector3(0f, 0.0118f, 0.2300f), new Vector3(0.0260f, 0.0008f, 0.2080f), 0f);
            body.Side(GunSkin.Steel, new Outline().P(0.0960f, -0.0310f).P(0.0960f, -0.0390f, 0.004f).P(-0.0950f, -0.0420f, 0.004f).P(-0.0950f, -0.0340f), 0.0290f, 0.0015f);
            body.Trigger(GunSkin.Steel, -0.0130f, -0.0800f, -0.0400f, 0.0280f, 0.0120f);
            foreach (float z in new[] { 0.0830f, -0.0900f }) { body.Lathe(GunSkin.Worn, new Vector3(0f, -0.0395f, z), Vector3.down, 14, (0f, 0.0048f), (0.0018f, 0.0048f), (0.0024f, 0.0040f), (0.0024f, 0f)); }

            // 조준경: 받침 레일, 고리 둘, 관, 돌리는 손잡이, 앞뒤 유리
            body.Rail(GunSkin.Steel, 0.0360f, -0.1040f, 0.1160f);
            foreach (float z in new[] { -0.0480f, 0.0800f })
            {
                body.Box(GunSkin.Steel, new Vector3(0f, 0.0500f, z), new Vector3(0.0250f, 0.0140f, 0.0180f), 0.0014f);
                body.Box(GunSkin.Steel, new Vector3(0f, 0.0600f, z), new Vector3(0.0180f, 0.0120f, 0.0170f), 0.0014f);
                body.Lathe(GunSkin.Steel, new Vector3(0f, ScopeHeight, z), Vector3.forward, 28, (-0.0085f, 0.0150f), (-0.0085f, 0.0178f), (0.0085f, 0.0178f), (0.0085f, 0.0150f));
                for (int side = -1; side <= 1; side += 2)
                {
                    body.Box(GunSkin.Steel, new Vector3(side * 0.0185f, ScopeHeight, z), new Vector3(0.0070f, 0.0090f, 0.0160f), 0.0010f);
                    body.Pin(side, 0.0125f, 0.0500f, z, 0.0042f, true);
                    foreach (float shift in new[] { -0.0042f, 0.0042f }) { body.Lathe(GunSkin.Worn, new Vector3(side * 0.0188f, ScopeHeight + 0.0045f, z + shift), Vector3.up, 10, (0f, 0.0022f), (0.0012f, 0.0022f), (0.0016f, 0.0016f), (0.0016f, 0f)); }
                }
            }

            var scope = new Vector3(0f, ScopeHeight, 0f);
            body.Lathe(GunSkin.Steel, scope, Vector3.forward, 36,
                (-0.1240f, 0.0165f), (-0.1300f, 0.0178f), (-0.1300f, 0.0198f), (-0.1280f, 0.0208f), (-0.1040f, 0.0208f), (-0.1030f, 0.0198f), (-0.0780f, 0.0198f), (-0.0640f, 0.0152f), (0.1040f, 0.0152f), (0.1480f, 0.0252f), (0.1960f, 0.0262f), (0.1980f, 0.0252f), (0.1980f, 0.0235f), (0.1880f, 0.0225f));
            body.Lathe(GunSkin.Glass, scope, Vector3.back, 32, (0.1240f, 0.0166f), (0.1262f, 0.0120f), (0.1274f, 0.0060f), (0.1278f, 0f));
            body.Lathe(GunSkin.Glass, scope, Vector3.forward, 32, (0.1880f, 0.0226f), (0.1910f, 0.0140f), (0.1922f, 0f));
            for (int i = 0; i < 18; i++)
            {
                body.Place = Matrix4x4.TRS(scope, Quaternion.Euler(0f, 0f, i * 20f), Vector3.one);
                body.Box(GunSkin.Steel, new Vector3(0f, 0.0205f, -0.0900f), new Vector3(0.0032f, 0.0024f, 0.0180f), 0.0006f);
            }

            body.Place = Matrix4x4.identity;
            body.Box(GunSkin.Steel, new Vector3(0f, ScopeHeight, 0.0180f), new Vector3(0.0330f, 0.0330f, 0.0300f), 0.0060f);
            foreach (Vector3 axis in new[] { Vector3.up, Vector3.right, Vector3.left })
            {
                body.Lathe(GunSkin.Steel, scope + new Vector3(0f, 0f, 0.0180f), axis, 22, (0.0150f, 0.0098f), (0.0200f, 0.0098f), (0.0202f, 0.0118f), (0.0315f, 0.0118f), (0.0330f, 0.0104f), (0.0330f, 0f));
                for (int i = 0; i < 16; i++)
                {
                    Quaternion turn = Quaternion.FromToRotation(Vector3.up, axis) * Quaternion.Euler(0f, i * 22.5f, 0f);
                    body.Place = Matrix4x4.TRS(scope + new Vector3(0f, 0f, 0.0180f), turn, Vector3.one);
                    body.Box(GunSkin.Dark, new Vector3(0f, 0.0265f, 0.0118f), new Vector3(0.0014f, 0.0080f, 0.0005f), 0f);
                }

                body.Place = Matrix4x4.identity;
            }

            gun.Body = body;

            var magazine = new GunMesh();
            magazine.Side(GunSkin.Magazine, new Outline().P(-0.0350f, -0.0330f, 0.003f).P(0.0360f, -0.0270f, 0.004f).P(0.0360f, 0.0420f, 0.003f).P(-0.0350f, 0.0420f, 0.003f), 0.0250f, 0.0025f, 2);
            for (int side = -1; side <= 1; side += 2) { magazine.Plate(GunSkin.Magazine, side, 0.0125f, new Outline().P(-0.0260f, -0.0240f, 0.002f).P(0.0270f, -0.0190f, 0.002f).P(0.0270f, 0.0200f, 0.002f).P(-0.0260f, 0.0200f, 0.002f), 0.0009f, 0.0007f); }
            magazine.Side(GunSkin.Polymer, new Outline().P(-0.0380f, -0.0390f, 0.003f).P(0.0390f, -0.0330f, 0.003f).P(0.0390f, -0.0250f, 0.002f).P(-0.0380f, -0.0310f, 0.002f), 0.0290f, 0.0020f, 2);
            magazine.Lathe(GunSkin.Brass, new Vector3(0f, 0.0425f, -0.0310f), Vector3.forward, 14, (0f, 0f), (0f, 0.0058f), (0.0400f, 0.0056f), (0.0450f, 0.0038f), (0.0620f, 0.0012f), (0.0625f, 0f));
            gun.Moving.Add(new GunModel.Part { Name = "Magazine", Position = new Vector3(0f, -0.0700f, 0.0500f), Mesh = magazine });

            // 노리쇠: 몸통 안의 둥근 쇠 + 뒤 마개 + 오른쪽 아래로 휜 손잡이와 둥근 끝
            var bolt = new GunMesh();
            bolt.Lathe(GunSkin.Worn, Vector3.zero, Vector3.forward, 20, (-0.0460f, 0.0098f), (0.0800f, 0.0098f), (0.0800f, 0f));
            bolt.Lathe(GunSkin.Steel, Vector3.zero, Vector3.back, 24, (0.0460f, 0.0118f), (0.0480f, 0.0136f), (0.0660f, 0.0136f), (0.0760f, 0.0090f), (0.0770f, 0.0074f), (0.0770f, 0f));
            bolt.Lathe(GunSkin.Dark, Vector3.zero, Vector3.back, 14, (0.0768f, 0.0032f), (0.0772f, 0.0032f), (0.0772f, 0f));
            Vector3 root = new Vector3(0.0100f, 0f, -0.0060f), knee = new Vector3(0.0300f, -0.0030f, -0.0080f), knob = new Vector3(0.0560f, -0.0230f, -0.0140f);
            bolt.Lathe(GunSkin.Worn, root, knee - root, 14, (0f, 0.0060f), (0.0202f, 0.0050f), (0.0212f, 0.0046f), (0.0222f, 0f));
            bolt.Lathe(GunSkin.Worn, knee, knob - knee, 14, (-0.0020f, 0f), (-0.0010f, 0.0044f), (0f, 0.0050f), (0.0300f, 0.0040f));
            var ball = new (float, float)[9];
            for (int i = 0; i < ball.Length; i++) { float t = i / (ball.Length - 1f) * Mathf.PI; ball[i] = (-Mathf.Cos(t) * 0.0100f, Mathf.Sin(t) * 0.0092f); }
            bolt.Lathe(GunSkin.Steel, knob, knob - knee, 20, ball);
            gun.Moving.Add(new GunModel.Part { Name = "Bolt", Position = new Vector3(0f, Bore, -0.0700f), Mesh = bolt });
            return gun;
        }
    }
}
