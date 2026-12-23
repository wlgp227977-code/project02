using NotMyCompanion.Combat;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>시험용 적의 임시 그림. 이름과 콘셉트가 정해지면 스프라이트로 바꾼다.</summary>
    public partial class PortraitView
    {
        private static readonly Color Steel = new Color(0.62f, 0.64f, 0.68f);
        private static readonly Color SteelLight = new Color(0.74f, 0.76f, 0.8f);
        private static readonly Color SteelDark = new Color(0.4f, 0.42f, 0.46f);
        private static readonly Color Leather = new Color(0.42f, 0.28f, 0.17f);
        private static readonly Color Shadow = new Color(0.06f, 0.05f, 0.05f);
        private static readonly Color EnemyCloth = new Color(0.24f, 0.17f, 0.30f);
        private static readonly Color EnemyClothDark = new Color(0.15f, 0.11f, 0.20f);
        private static readonly Color EnemyEye = new Color(0.55f, 0.95f, 0.45f);

        public void ShowEnemy(EnemyKind kind)
        {
            Clear();
            switch (kind)
            {
                case EnemyKind.Defender: DrawDefender(); break;
                case EnemyKind.Ranged: DrawShooter(); break;
                default: DrawFighter(); break;
            }
        }

        // 근접형: 두건을 쓰고 큰 칼을 든 모습
        private void DrawFighter()
        {
            Rounded("Body", 0, 160, 330, 320, EnemyCloth);
            Rounded("Belt", 0, 150, 330, 36, Leather);
            EnemyHood(0, 430, 230);
            Rotated(Rounded("Blade", -190, 300, 40, 340, Steel), 12f);
            Rotated(Rounded("Guard", -156, 142, 120, 26, SteelDark), 12f);
        }

        // 방어형: 넓은 몸을 큰 방패로 가린 모습
        private void DrawDefender()
        {
            Rounded("Body", 0, 170, 460, 340, EnemyClothDark);
            EnemyHood(30, 440, 230);
            Rounded("Shield", -70, 190, 300, 370, SteelDark);
            Rounded("ShieldFace", -70, 190, 250, 320, Steel);
            Circle("Boss", -70, 200, 90, 90, SteelDark);
        }

        // 원거리형: 마른 몸으로 활을 든 모습
        private void DrawShooter()
        {
            Rounded("Body", 0, 150, 240, 300, EnemyCloth);
            EnemyHood(0, 410, 200);
            Rotated(Rounded("BowTop", -180, 330, 24, 220, Leather), -20f);
            Rotated(Rounded("BowBottom", -180, 140, 24, 220, Leather), 20f);
            Rounded("Arrow", -110, 235, 260, 12, SteelLight);
        }

        private void EnemyHood(float x, float y, float size)
        {
            Circle("Hood", x, y, size, size * 1.15f, EnemyClothDark);
            Circle("Face", x, y - 15f, size * 0.7f, size * 0.75f, Shadow);
            Circle("Eye", x - size * 0.17f, y, 30, 20, EnemyEye);
            Circle("Eye", x + size * 0.17f, y, 30, 20, EnemyEye);
        }
    }
}
