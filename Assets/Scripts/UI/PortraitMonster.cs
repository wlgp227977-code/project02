using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 도플갱어가 정체를 드러낸 괴물 얼굴 (기획서 2.2 용병 모습). 흉내 내던 생김새와 관계없이 같은 모습이다.
    /// PortraitArtSet.monster가 있으면 그것을, 없으면 임시 도형을 그린다.
    /// </summary>
    public partial class PortraitView
    {
        private static readonly Color MonsterSkin = new Color(0.42f, 0.47f, 0.4f);
        private static readonly Color MonsterShade = new Color(0.27f, 0.31f, 0.27f);
        private static readonly Color MonsterEye = new Color(0.95f, 0.82f, 0.2f);
        private static readonly Color Gore = new Color(0.45f, 0.05f, 0.06f);
        private static readonly Color Fang = new Color(0.92f, 0.9f, 0.82f);

        /// <summary>정체를 드러낸 도플갱어의 괴물 얼굴을 그린다.</summary>
        public void ShowMonster()
        {
            Clear();

            if (artSet != null && artSet.monster != null)
            {
                Layer("Monster", artSet.monster, Color.white);
                return;
            }

            // 몸: 찢어진 옷 사이로 드러난 가죽과 등뼈 같은 돌기
            Rounded("Body", 0, 150, 420, 300, MonsterShade);
            foreach (var x in new[] { -150f, 0f, 150f })
                Rotated(Rounded("Spike", x, 300, 40, 90, MonsterSkin), x * -0.12f);
            Rounded("Neck", 0, 300, 110, 90, MonsterSkin);

            // 길쭉하게 늘어난 머리
            Circle("Head", 0, 450, 250, 300, MonsterSkin);
            Circle("Brow", 0, 505, 230, 80, MonsterShade);

            // 눈 네 개: 노란 눈에 세로로 찢어진 동공
            foreach (var eye in new[] { new Vector2(-62, 470), new Vector2(62, 470), new Vector2(-38, 515), new Vector2(38, 515) })
            {
                var big = eye.y < 500f;
                Circle("Eye", eye.x, eye.y, big ? 56 : 34, big ? 40 : 24, MonsterEye);
                Rounded("Pupil", eye.x, eye.y, 8, big ? 34 : 20, Dark);
            }

            // 턱까지 찢어진 입과 송곳니
            Circle("Mouth", 0, 375, 200, 130, Dark);
            Circle("Gullet", 0, 365, 150, 80, Gore);
            foreach (var x in new[] { -70f, -35f, 0f, 35f, 70f })
            {
                Rotated(Rounded("FangTop", x, 418, 16, 44, Fang), 180f);
                Rounded("FangBottom", x * 0.8f, 330, 14, 34, Fang);
            }

            // 얼굴 가죽이 갈라진 자국
            Rotated(Rounded("Crack", -90, 420, 8, 90, Gore), 25f);
            Rotated(Rounded("Crack", 95, 430, 8, 70, Gore), -20f);
        }
    }
}
