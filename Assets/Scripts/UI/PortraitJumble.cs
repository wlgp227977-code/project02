using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 눈·코·입의 자리가 뒤섞인 도플갱어의 얼굴 (기획서 2.2 용병 모습).
    /// 맨얼굴 그림에서 두 눈, 코, 입을 잘라 서로의 자리에 비스듬히 놓는다. 같은 값이면 언제나 같은 얼굴이다.
    /// </summary>
    public partial class PortraitView
    {
        // 맞춘 그림(1040x1280)에서 각 부위가 있는 자리. 왼쪽 위에서 잰 픽셀이다.
        private const float ArtWidth = 1040f;
        private const float ArtHeight = 1280f;
        private static readonly Rect LeftEyeArt = new Rect(310, 356, 180, 144);
        private static readonly Rect RightEyeArt = new Rect(550, 356, 180, 144);
        private static readonly Rect NoseArt = new Rect(480, 448, 82, 144);
        private static readonly Rect CrookedNoseArt = new Rect(440, 392, 162, 236);
        private static readonly Rect MouthArt = new Rect(444, 618, 152, 56);
        private static readonly Rect ForeheadArt = new Rect(480, 210, 82, 144); // 원래 코를 덮을 맨살

        [AutoStaticsCleanup] private static Dictionary<(Sprite, Rect), Sprite> _crops;

        /// <summary>각 부위가 놓일 자리와 기울기.</summary>
        private sealed class FaceJumble
        {
            // 초상화 좌표 (아래 가운데가 원점)
            private static readonly Vector2 LeftEyeSlot = new Vector2(-60f, 428f);
            private static readonly Vector2 RightEyeSlot = new Vector2(60f, 428f);
            private static readonly Vector2 NoseSlot = new Vector2(0f, 382f);
            private static readonly Vector2 MouthSlot = new Vector2(0f, 314f);

            private const float MaxTilt = 35f;

            public readonly (Vector2 position, float angle) leftEye, rightEye, nose, mouth;

            public FaceJumble(int seed)
            {
                var rng = new System.Random(seed);
                float Tilt() => (float)(rng.NextDouble() * 2.0 - 1.0) * MaxTilt;

                // 코가 한쪽 눈의 자리를 차지하고, 나머지도 모두 제자리를 벗어난다. 한눈에 이상해 보이는 배치만 남는다.
                Vector2 left, right, noseAt, mouthAt;
                switch (rng.Next(6))
                {
                    case 0: (noseAt, left, right, mouthAt) = (LeftEyeSlot, NoseSlot, MouthSlot, RightEyeSlot); break;
                    case 1: (noseAt, left, right, mouthAt) = (LeftEyeSlot, MouthSlot, NoseSlot, RightEyeSlot); break;
                    case 2: (noseAt, left, right, mouthAt) = (LeftEyeSlot, RightEyeSlot, MouthSlot, NoseSlot); break;
                    case 3: (noseAt, left, right, mouthAt) = (RightEyeSlot, NoseSlot, MouthSlot, LeftEyeSlot); break;
                    case 4: (noseAt, left, right, mouthAt) = (RightEyeSlot, MouthSlot, NoseSlot, LeftEyeSlot); break;
                    default: (noseAt, left, right, mouthAt) = (RightEyeSlot, MouthSlot, LeftEyeSlot, NoseSlot); break;
                }

                leftEye = (left, Tilt());
                rightEye = (right, Tilt());
                nose = (noseAt, Tilt());
                mouth = (mouthAt, Tilt());
            }
        }

        /// <summary>원래 코를 살로 덮고 다른 자리에 그린다. 휜 코 특징이 있으면 휜 코를 옮긴다.</summary>
        private void DrawJumbledNose(FaceJumble jumble, Sprite crookedNose)
        {
            var (position, angle) = jumble.nose;
            if (ArtSet == null || artSet.head == null)
            {
                Rotated(Rounded("Nose", position.x, position.y, 18, 42, SkinShade), angle);
                return;
            }

            var covered = NoseArt.center;
            Sprite("NoseCover", Crop(artSet.head, ForeheadArt), covered.x * 0.5f - Width * 0.5f, Height - covered.y * 0.5f,
                NoseArt.width * 0.5f, NoseArt.height * 0.5f, Color.white);
            if (crookedNose != null) Part("Nose", crookedNose, CrookedNoseArt, position, angle, Color.white);
            else Part("Nose", artSet.head, NoseArt, position, angle, Color.white);
        }

        private void DrawJumbledEyesAndMouth(FaceJumble jumble, Color eyeColor)
        {
            DrawJumbledEye(LeftEyeArt, jumble.leftEye, eyeColor);
            DrawJumbledEye(RightEyeArt, jumble.rightEye, eyeColor);

            var (position, angle) = jumble.mouth;
            if (ArtSet != null && artSet.mouth != null) Part("Mouth", artSet.mouth, MouthArt, position, angle, Color.white);
            else Rotated(Rounded("Mouth", position.x, position.y, 62, 10, Dark), angle);
        }

        private void DrawJumbledEye(Rect art, (Vector2 position, float angle) place, Color eyeColor)
        {
            var (position, angle) = place;
            if (ArtSet != null && artSet.eyeWhites != null && artSet.eye != null)
            {
                Part("Sclera", artSet.eyeWhites, art, position, angle, Color.white);
                Part("Iris", artSet.eye, art, position, angle, eyeColor);
                return;
            }

            Rotated(Circle("Sclera", position.x, position.y, 48, 30, Color.white), angle);
            Circle("Iris", position.x, position.y, 24, 24, eyeColor);
        }

        /// <summary>전체 프레임 그림에서 한 부위만 잘라 원래 크기로 position에 놓는다.</summary>
        private void Part(string name, Sprite source, Rect art, Vector2 position, float angle, Color color)
            => Rotated(Sprite(name, Crop(source, art), position.x, position.y, art.width * 0.5f, art.height * 0.5f, color), angle);

        private static Sprite Crop(Sprite source, Rect art)
        {
            _crops ??= new Dictionary<(Sprite, Rect), Sprite>();
            if (_crops.TryGetValue((source, art), out var crop) && crop != null) return crop;

            // 임포트하면서 그림 크기가 줄었을 수 있으므로 비율로 자른다.
            var texture = source.texture;
            float x = texture.width / ArtWidth, y = texture.height / ArtHeight;
            crop = UnityEngine.Sprite.Create(texture,
                new Rect(art.x * x, (ArtHeight - art.yMax) * y, art.width * x, art.height * y),
                new Vector2(0.5f, 0.5f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            _crops[(source, art)] = crop;
            return crop;
        }
    }
}
