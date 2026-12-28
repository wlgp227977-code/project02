using NotMyCompanion.Combat;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>적의 임시 그림. 그림이 완성되면 스프라이트로 바꾼다.</summary>
    public partial class PortraitView
    {
        private static readonly Color Bone = new Color(0.80f, 0.77f, 0.68f);
        private static readonly Color BoneDark = new Color(0.56f, 0.52f, 0.47f);
        private static readonly Color Rust = new Color(0.45f, 0.33f, 0.28f);
        private static readonly Color CoffinWood = new Color(0.30f, 0.21f, 0.17f);
        private static readonly Color CoffinWoodDark = new Color(0.18f, 0.12f, 0.11f);
        private static readonly Color GraveStone = new Color(0.40f, 0.40f, 0.44f);
        private static readonly Color GraveStoneDark = new Color(0.22f, 0.22f, 0.26f);
        private static readonly Color DeadSkin = new Color(0.42f, 0.47f, 0.42f);
        private static readonly Color Shadow = new Color(0.06f, 0.05f, 0.05f);
        private static readonly Color EnemyCloth = new Color(0.24f, 0.17f, 0.30f);
        private static readonly Color EnemyClothDark = new Color(0.15f, 0.11f, 0.20f);
        private static readonly Color Ghost = new Color(0.62f, 0.70f, 0.74f);
        private static readonly Color GhostDark = new Color(0.34f, 0.38f, 0.46f);
        private static readonly Color EnemyEye = new Color(0.55f, 0.95f, 0.45f);

        public void ShowEnemy(EnemyKind kind)
        {
            Clear();
            switch (kind)
            {
                case EnemyKind.CoffinBearer: DrawCoffinBearer(); break;
                case EnemyKind.Grave: DrawGrave(); break;
                case EnemyKind.SkeletonArcher: DrawSkeletonArcher(); break;
                case EnemyKind.Wraith: DrawWraith(); break;
                default: DrawSkeletonSoldier(); break;
            }
        }

        // 해골 병사: 녹슨 검을 든 해골
        private void DrawSkeletonSoldier()
        {
            Skeleton();
            Rounded("Pauldron", 105, 325, 120, 80, Rust);
            Rotated(Rounded("Blade", -190, 330, 40, 320, Rust), 12f);
            Rotated(Rounded("Guard", -158, 180, 120, 26, BoneDark), 12f);
        }

        // 관짝 망자: 관 뚜껑으로 몸을 가린 시체
        private void DrawCoffinBearer()
        {
            Rounded("Body", 0, 170, 440, 340, EnemyClothDark);
            Circle("Head", 40, 480, 200, 230, DeadSkin);
            Eyes(40, 500, 200);
            Rounded("Mouth", 40, 425, 80, 16, Shadow);
            Rounded("Lid", -80, 200, 270, 390, CoffinWoodDark);
            Rounded("LidFace", -80, 200, 220, 340, CoffinWood);
            Rounded("CrossUpright", -80, 220, 28, 200, BoneDark);
            Rounded("CrossBar", -80, 260, 120, 28, BoneDark);
        }

        // 해골 궁수: 두건을 쓰고 활을 든 해골
        private void DrawSkeletonArcher()
        {
            Circle("Hood", 0, 445, 260, 290, EnemyClothDark);
            Skeleton();
            Rounded("Scarf", 0, 325, 190, 50, EnemyCloth);
            Rotated(Rounded("BowTop", -180, 330, 24, 220, BoneDark), -20f);
            Rotated(Rounded("BowBottom", -180, 140, 24, 220, BoneDark), 20f);
            Rounded("Arrow", -110, 235, 260, 12, Rust);
        }

        // 망령: 찢어진 수의를 두르고 울부짖는 유령. 다리 없이 떠 있다.
        private void DrawWraith()
        {
            foreach (var x in new[] { -110f, 0f, 110f })
                Rotated(Rounded("Tatter", x, 90, 80, 160, GhostDark), x * 0.12f);
            Rounded("Shroud", 0, 230, 300, 240, GhostDark);
            Rounded("ShroudFront", 0, 235, 180, 220, EnemyCloth);
            foreach (var side in new[] { -1f, 1f })
            {
                Rotated(Rounded("Arm", side * 165, 290, 60, 190, GhostDark), side * 35f);
                Circle("Hand", side * 215, 205, 64, 74, Ghost);
            }

            Circle("Hood", 0, 445, 280, 310, GhostDark);
            Circle("Face", 0, 435, 200, 240, Ghost);
            Eyes(0, 470, 200);
            Circle("Wail", 0, 370, 70, 100, Shadow);
        }

        // 무덤: 흙더미에 꽂힌 금 간 묘비
        private void DrawGrave()
        {
            Circle("StoneTop", 0, 380, 300, 300, GraveStoneDark);
            Rounded("Stone", 0, 220, 300, 340, GraveStoneDark);
            Circle("FaceTop", 0, 375, 240, 240, GraveStone);
            Rounded("Face", 0, 230, 240, 300, GraveStone);
            foreach (var y in new[] { 380f, 330f, 280f }) Rounded("Carving", 0, y, 140, 16, GraveStoneDark);
            Rotated(Rounded("Crack", 70, 430, 12, 110, GraveStoneDark), 25f);
            Circle("Dirt", 0, 60, 460, 150, CoffinWoodDark);
            Circle("DirtTop", 0, 75, 380, 100, CoffinWood);
        }

        private void Skeleton()
        {
            Rounded("Ribcage", 0, 210, 230, 230, Shadow);
            Rounded("Spine", 0, 180, 34, 320, BoneDark);
            foreach (var y in new[] { 285f, 235f, 185f }) Rounded("Rib", 0, y, 210, 26, Bone);
            Rounded("Pelvis", 0, 60, 180, 70, Bone);
            Rounded("Jaw", 0, 370, 120, 80, BoneDark);
            Circle("Skull", 0, 450, 200, 200, Bone);
            Eyes(0, 445, 200);
            Rounded("Teeth", 0, 368, 90, 10, Shadow);
        }

        private void Eyes(float x, float y, float headSize)
        {
            foreach (var side in new[] { -1f, 1f })
            {
                Circle("Socket", x + side * headSize * 0.22f, y, 60, 60, Shadow);
                Circle("Eye", x + side * headSize * 0.22f, y, 24, 24, EnemyEye);
            }
        }
    }
}
