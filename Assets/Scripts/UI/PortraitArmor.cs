using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 직업별 무장 모습 (기획서 2.2 용병 모습). 같은 직업이면 같은 그림이고, 투구·모자·가면이 얼굴을 모두 가린다.
    /// PortraitArtSet에 그 직업의 무장 스프라이트가 있으면 그것을, 없으면 임시 도형을 그린다.
    /// </summary>
    public partial class PortraitView
    {
        private static readonly Color Steel = new Color(0.62f, 0.64f, 0.68f);
        private static readonly Color SteelLight = new Color(0.74f, 0.76f, 0.8f);
        private static readonly Color SteelDark = new Color(0.4f, 0.42f, 0.46f);
        private static readonly Color Leather = new Color(0.42f, 0.28f, 0.17f);
        private static readonly Color Shadow = new Color(0.06f, 0.05f, 0.05f);

        /// <summary>직업별 무장 모습을 그린다. 얼굴은 보이지 않는다.</summary>
        public void ShowArmored(string job)
        {
            Clear();

            var art = artSet != null ? artSet.Armor(job) : null;
            if (art != null)
            {
                Layer("Armor", art, Color.white);
                return;
            }

            switch (job)
            {
                case "Shieldbearer": DrawShieldbearer(); break;
                case "Spearman": DrawSpearman(); break;
                case "Swordsman": DrawSwordsman(); break;
                case "Axeman": DrawAxeman(); break;
                case "Archer": DrawArcher(); break;
                case "Crossbowman": DrawCrossbowman(); break;
                case "Scout": DrawScout(); break;
                case "Herbalist": DrawHerbalist(); break;
                case "Monk": DrawMonk(); break;
                default: DrawUnknownJob(); break;
            }
        }

        // 방패병: 판금 갑옷과 눈구멍이 가로로 트인 통투구
        private void DrawShieldbearer()
        {
            Circle("PauldronL", -190, 280, 140, 110, SteelDark);
            Circle("PauldronR", 190, 280, 140, 110, SteelDark);
            Rounded("Body", 0, 150, 400, 300, Steel);
            Rounded("Breastplate", 0, 165, 180, 210, SteelLight);
            Rounded("Gorget", 0, 300, 180, 60, SteelDark);
            Rounded("Helm", 0, 450, 236, 272, Steel);
            Rounded("Ridge", 0, 420, 16, 100, SteelDark);
            Rounded("Visor", 0, 462, 184, 20, Shadow);
            foreach (var x in new[] { -46f, -26f, 26f, 46f })
                Circle("Breath", x, 400, 10, 10, Shadow);
        }

        // 창병: 푸른 겉옷, 사슬 두건, 챙 넓은 철모
        private void DrawSpearman()
        {
            var tabard = new Color(0.22f, 0.3f, 0.48f);
            Rounded("Body", 0, 150, 370, 300, tabard);
            Rounded("Belt", 0, 70, 370, 26, Leather);
            Rounded("Coif", 0, 430, 240, 270, new Color(0.5f, 0.52f, 0.55f));
            Rounded("CoifShadow", 0, 455, 190, 70, Shadow);
            Rounded("Faceguard", 0, 400, 170, 70, SteelDark);
            Circle("HatDome", 0, 540, 210, 130, Steel);
            Rounded("HatBrim", 0, 500, 340, 36, SteelDark);
        }

        // 검사: 붉은 띠, 장식 깃털이 달린 면갑 투구
        private void DrawSwordsman()
        {
            var red = new Color(0.62f, 0.14f, 0.12f);
            Rounded("Body", 0, 150, 350, 300, Steel);
            Rotated(Rounded("Sash", 0, 160, 60, 360, red), 30f);
            Rounded("Plume", 0, 600, 34, 100, red);
            Circle("Helm", 0, 445, 230, 266, Steel);
            Rounded("Visor", 0, 435, 196, 120, SteelDark);
            Rounded("SlitTop", 0, 468, 156, 10, Shadow);
            Rounded("SlitBottom", 0, 446, 156, 10, Shadow);
        }

        // 도끼병: 털 망토, 얼굴판 달린 철투구
        private void DrawAxeman()
        {
            Rounded("Body", 0, 150, 420, 300, Leather);
            Circle("Fur", 0, 300, 470, 150, new Color(0.55f, 0.45f, 0.33f));
            Circle("Helm", 0, 480, 230, 200, SteelDark);
            Rounded("Band", 0, 500, 236, 24, new Color(0.7f, 0.5f, 0.22f));
            Rounded("FacePlate", 0, 420, 204, 160, Steel);
            Circle("EyeL", -46, 455, 52, 26, Shadow);
            Circle("EyeR", 46, 455, 52, 26, Shadow);
        }

        // 궁수: 초록 두건, 그늘진 얼굴, 천 가리개
        private void DrawArcher()
        {
            var green = new Color(0.27f, 0.36f, 0.22f);
            Rounded("Body", 0, 150, 340, 300, green);
            Rotated(Rounded("Strap", 0, 170, 30, 360, Leather), -35f);
            Rotated(Rounded("HoodTip", 0, 560, 90, 110, green), 0f);
            Circle("Hood", 0, 450, 272, 302, green);
            Circle("HoodShadow", 0, 432, 176, 214, Shadow);
            Rounded("Mask", 0, 390, 172, 96, new Color(0.2f, 0.27f, 0.17f));
        }

        // 석궁병: 누빔 갑옷, 붉은 목도리, 챙 넓은 모자
        private void DrawCrossbowman()
        {
            var gambeson = new Color(0.62f, 0.55f, 0.42f);
            var hat = new Color(0.16f, 0.13f, 0.12f);
            Rounded("Body", 0, 150, 360, 300, gambeson);
            foreach (var x in new[] { -120f, -60f, 0f, 60f, 120f })
                Rounded("Quilt", x, 150, 6, 260, Shade(gambeson, 0.8f));
            Circle("Head", 0, 440, 214, 246, Shadow);
            Rounded("Scarf", 0, 392, 236, 116, new Color(0.48f, 0.2f, 0.16f));
            Rounded("HatCrown", 0, 560, 190, 110, hat);
            Rounded("HatBrim", 0, 505, 400, 36, hat);
        }

        // 정찰병: 검은 두건과 눈구멍 뚫린 가죽 가면
        private void DrawScout()
        {
            var charcoal = new Color(0.2f, 0.2f, 0.22f);
            Rounded("Body", 0, 150, 320, 300, charcoal);
            Circle("Cloak", 0, 285, 410, 140, Shade(charcoal, 1.2f));
            Circle("Hood", 0, 450, 264, 298, charcoal);
            Rounded("Mask", 0, 435, 184, 196, Leather);
            Rounded("EyeL", -42, 462, 50, 16, Shadow);
            Rounded("EyeR", 42, 462, 50, 16, Shadow);
        }

        // 약초사: 리넨 옷과 앞치마, 얼굴을 덮는 베일, 밀짚모자
        private void DrawHerbalist()
        {
            var linen = new Color(0.78f, 0.74f, 0.64f);
            var straw = new Color(0.8f, 0.68f, 0.4f);
            var green = new Color(0.35f, 0.45f, 0.3f);
            Rounded("Body", 0, 150, 340, 300, linen);
            Rounded("Apron", 0, 120, 200, 240, green);
            Rounded("Veil", 0, 420, 244, 252, linen);
            Rounded("Mesh", 0, 462, 176, 24, new Color(0.3f, 0.28f, 0.25f));
            Circle("HatCrown", 0, 562, 200, 100, straw);
            Rounded("HatBrim", 0, 530, 390, 30, straw);
            Rounded("HatBand", 0, 546, 200, 16, green);
            Circle("Sprig", 70, 566, 34, 34, new Color(0.4f, 0.62f, 0.3f));
        }

        // 수도사: 깊은 두건과 나무 가면, 밧줄 띠
        private void DrawMonk()
        {
            var robe = new Color(0.38f, 0.26f, 0.18f);
            var wood = new Color(0.62f, 0.45f, 0.28f);
            Rounded("Body", 0, 150, 380, 300, robe);
            Rounded("Rope", 0, 90, 380, 16, new Color(0.75f, 0.65f, 0.45f));
            Circle("Cowl", 0, 450, 282, 312, robe);
            Circle("CowlShadow", 0, 436, 192, 232, Shadow);
            Circle("Mask", 0, 430, 150, 182, wood);
            Rounded("EyeL", -35, 456, 42, 8, Shadow);
            Rounded("EyeR", 35, 456, 42, 8, Shadow);
            Rounded("MouthSlit", 0, 392, 30, 6, Shadow);
        }

        /// <summary>색의 밝기만 바꾼다 (알파는 그대로).</summary>
        private static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        // 알 수 없는 직업: 그늘진 두건
        private void DrawUnknownJob()
        {
            var cloth = new Color(0.33f, 0.3f, 0.28f);
            Rounded("Body", 0, 150, 340, 300, cloth);
            Circle("Hood", 0, 450, 270, 300, cloth);
            Circle("HoodShadow", 0, 436, 190, 230, Shadow);
        }
    }
}
