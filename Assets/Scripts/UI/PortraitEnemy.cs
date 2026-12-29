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
        private static readonly Color BanditSkin = new Color(0.72f, 0.54f, 0.42f);
        private static readonly Color BanditLeather = new Color(0.36f, 0.24f, 0.15f);
        private static readonly Color BanditLeatherDark = new Color(0.21f, 0.14f, 0.10f);
        private static readonly Color BanditGreen = new Color(0.22f, 0.32f, 0.18f);
        private static readonly Color BanditGreenDark = new Color(0.13f, 0.20f, 0.12f);
        private static readonly Color BanditIron = new Color(0.55f, 0.56f, 0.60f);
        private static readonly Color WolfFur = new Color(0.44f, 0.43f, 0.44f);
        private static readonly Color ShamanPaint = new Color(0.78f, 0.24f, 0.18f);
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
                case EnemyKind.DartShooter: DrawDartShooter(); break;
                case EnemyKind.MaceBrute: DrawMaceBrute(); break;
                case EnemyKind.StealthBandit: DrawStealthBandit(); break;
                case EnemyKind.FakeShaman: DrawFakeShaman(); break;
                case EnemyKind.BanditChief: DrawBanditChief(); break;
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

        // 독침 사수: 초록 두건을 쓰고 긴 대롱을 문 도적
        private void DrawDartShooter()
        {
            Rounded("Body", 0, 170, 260, 330, BanditGreenDark);
            Rounded("Strap", 0, 190, 40, 280, BanditLeather);
            Circle("Hood", 0, 450, 250, 270, BanditGreen);
            Circle("Face", -10, 440, 170, 190, BanditSkin);
            BanditEyes(-10, 465, 170);
            Rotated(Rounded("Blowpipe", -150, 385, 280, 24, BanditLeather), -8f);
            Circle("Hand", -95, 370, 62, 62, BanditSkin);
        }

        // 철퇴 돼지: 배가 나온 거구와 가시 철퇴
        private void DrawMaceBrute()
        {
            Circle("Belly", 0, 190, 440, 400, BanditLeather);
            Circle("BellySkin", -10, 160, 280, 240, BanditSkin);
            Rounded("Belt", 0, 70, 380, 44, BanditLeatherDark);
            Circle("Head", 0, 450, 210, 200, BanditSkin);
            Circle("Chin", 0, 395, 190, 100, BanditSkin);
            Rounded("Band", 0, 510, 200, 40, ShamanPaint);
            BanditEyes(0, 465, 170);
            Rounded("Mouth", 0, 400, 80, 14, Shadow);
            Rotated(Rounded("Handle", -180, 260, 30, 260, BanditLeatherDark), 10f);
            foreach (var angle in new[] { 0f, 45f, 90f, 135f }) Rotated(Rounded("Spike", -200, 420, 24, 170, BanditIron), angle);
            Circle("MaceHead", -200, 420, 120, 120, BanditIron);
        }

        // 은신 도적: 복면을 쓰고 단검 두 자루를 든 도적
        private void DrawStealthBandit()
        {
            Rounded("Body", 0, 170, 230, 330, Shadow);
            Rounded("Sash", 0, 130, 230, 36, ShamanPaint);
            Circle("Hood", 0, 450, 230, 260, Shadow);
            Rounded("EyeSlit", 0, 465, 150, 46, BanditSkin);
            BanditEyes(0, 465, 170);
            Rounded("Scarf", 0, 335, 200, 60, EnemyClothDark);
            foreach (var side in new[] { -1f, 1f })
            {
                Rotated(Rounded("Blade", side * 165, 270, 24, 170, BanditIron), side * -20f);
                Rotated(Rounded("Grip", side * 140, 175, 30, 60, BanditLeather), side * -20f);
            }
        }

        // 사이비 샤먼: 깃털을 꽂고 얼굴에 붉은 칠을 한 도적. 해골 지팡이를 들었다.
        private void DrawFakeShaman()
        {
            foreach (var x in new[] { -80f, 0f, 80f }) Rotated(Rounded("Feather", x, 590, 36, 150, x == 0f ? ShamanPaint : BanditGreen), x * -0.3f);
            Rounded("Robe", 0, 170, 300, 330, BanditLeatherDark);
            foreach (var x in new[] { -70f, -25f, 25f, 70f }) Circle("Bead", x, 290, 40, 40, Bone);
            Circle("Head", 0, 450, 200, 230, BanditSkin);
            Rounded("Band", 0, 525, 200, 36, BanditGreen);
            BanditEyes(0, 465, 180);
            foreach (var side in new[] { -1f, 1f }) Rounded("Paint", side * 60, 410, 18, 70, ShamanPaint);
            Rounded("Mouth", 0, 385, 70, 24, Shadow);
            Rounded("Staff", -190, 270, 26, 440, BanditLeather);
            Circle("StaffSkull", -190, 505, 100, 100, Bone);
        }

        // 도적 두목: 늑대 가죽을 뒤집어쓰고 큰 칼을 든 우두머리
        private void DrawBanditChief()
        {
            Circle("FurShoulders", 0, 300, 420, 210, WolfFur);
            Rounded("Body", 0, 160, 310, 320, BanditLeather);
            Rounded("Belt", 0, 90, 310, 40, BanditLeatherDark);
            foreach (var side in new[] { -1f, 1f }) Rotated(Rounded("WolfEar", side * 90, 585, 56, 100, WolfFur), side * -18f);
            Circle("WolfHood", 0, 475, 270, 270, WolfFur);
            Circle("Face", 0, 440, 190, 210, BanditSkin);
            BanditEyes(0, 465, 180);
            Rotated(Rounded("Scar", 45, 440, 10, 110, ShamanPaint), 20f);
            Rounded("Beard", 0, 365, 150, 80, BanditLeatherDark);
            Rotated(Rounded("Cleaver", -195, 370, 90, 330, BanditIron), 10f);
            Rotated(Rounded("Grip", -165, 170, 34, 110, BanditLeatherDark), 10f);
        }

        private void BanditEyes(float x, float y, float headSize)
        {
            foreach (var side in new[] { -1f, 1f }) Circle("Eye", x + side * headSize * 0.22f, y, 24, 24, Shadow);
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
