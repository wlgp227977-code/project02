using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 눈·코·입의 자리에 서로 다른 부위가 들어간 도플갱어의 얼굴 (기획서 2.2 용병 모습).
    /// 눈 자리는 두 곳이므로 눈 자리에 들어간 부위는 두 개가 되고, 코나 입 자리에 들어간 눈은 한 개가 된다.
    /// 맨얼굴 그림에서 부위를 잘라 쓰고, 눈썹은 제자리에 둔다. 같은 값이면 언제나 같은 얼굴이다.
    /// </summary>
    public partial class PortraitView
    {
        // 맞춘 그림(1040x1280)에서 각 부위가 있는 자리. 왼쪽 위에서 잰 픽셀이다.
        private const float ArtWidth = 1040f;
        private const float ArtHeight = 1280f;
        private static readonly Rect BrowsArt = new Rect(310, 356, 420, 65);
        private static readonly Rect EyeArt = new Rect(318, 424, 168, 72); // 화면 왼쪽 눈 하나
        private static readonly Rect NoseArt = new Rect(480, 448, 82, 144);
        private static readonly Rect CrookedNoseArt = new Rect(440, 392, 162, 236);
        private static readonly Rect MouthArt = new Rect(444, 618, 152, 56);
        private static readonly Rect ForeheadArt = new Rect(480, 210, 82, 144); // 원래 코를 덮을 맨살

        [AutoStaticsCleanup] private static Dictionary<(Sprite, Rect), Sprite> _crops;

        private enum FacePart
        {
            Eye,
            Nose,
            Mouth,
        }

        /// <summary>눈 자리 두 곳, 코 자리, 입 자리에 각각 들어갈 부위.</summary>
        private sealed class FaceJumble
        {
            // 초상화 좌표 (아래 가운데가 원점)
            private static readonly Vector2 LeftEyeSlot = new Vector2(-59f, 410f);
            private static readonly Vector2 RightEyeSlot = new Vector2(59f, 410f);
            private static readonly Vector2 NoseSlot = new Vector2(0f, 380f);
            private static readonly Vector2 MouthSlot = new Vector2(0f, 317f);

            private readonly FacePart _atEyes, _atNose, _atMouth;

            public FaceJumble(int seed)
            {
                // 눈 자리에는 언제나 다른 부위가 들어간다.
                (_atEyes, _atNose, _atMouth) = new System.Random(seed).Next(4) switch
                {
                    0 => (FacePart.Mouth, FacePart.Nose, FacePart.Eye),
                    1 => (FacePart.Mouth, FacePart.Eye, FacePart.Nose),
                    2 => (FacePart.Nose, FacePart.Eye, FacePart.Mouth),
                    _ => (FacePart.Nose, FacePart.Mouth, FacePart.Eye),
                };
            }

            /// <summary>이 부위를 그릴 자리들.</summary>
            public IEnumerable<Vector2> SlotsOf(FacePart part)
            {
                if (_atEyes == part)
                {
                    yield return LeftEyeSlot;
                    yield return RightEyeSlot;
                }

                if (_atNose == part) yield return NoseSlot;
                if (_atMouth == part) yield return MouthSlot;
            }
        }

        /// <summary>원래 코를 살로 덮고, 눈썹과 자리를 옮긴 코를 그린다. 휜 코 특징이 있으면 휜 코를 쓴다.</summary>
        private void DrawJumbledNose(FaceJumble jumble, Sprite crookedNose)
        {
            var hasArt = ArtSet != null && artSet.head != null;
            if (hasArt) PartAt("NoseCover", artSet.head, ForeheadArt, ToPortrait(NoseArt.center), Color.white);

            foreach (var slot in jumble.SlotsOf(FacePart.Nose))
            {
                if (!hasArt) Rounded("Nose", slot.x, slot.y, 18, 42, SkinShade);
                else if (crookedNose != null) PartAt("Nose", crookedNose, CrookedNoseArt, slot, Color.white);
                else PartAt("Nose", artSet.head, NoseArt, slot, Color.white);
            }

            if (ArtSet != null && artSet.eyeWhites != null)
                PartAt("Brows", artSet.eyeWhites, BrowsArt, ToPortrait(BrowsArt.center), Color.white);
        }

        private void DrawJumbledEyesAndMouth(FaceJumble jumble, Color eyeColor)
        {
            foreach (var slot in jumble.SlotsOf(FacePart.Eye))
            {
                if (ArtSet != null && artSet.eyeWhites != null && artSet.eye != null)
                {
                    PartAt("Sclera", artSet.eyeWhites, EyeArt, slot, Color.white);
                    PartAt("Iris", artSet.eye, EyeArt, slot, eyeColor);
                }
                else
                {
                    Circle("Sclera", slot.x, slot.y, 48, 30, Color.white);
                    Circle("Iris", slot.x, slot.y, 24, 24, eyeColor);
                }
            }

            foreach (var slot in jumble.SlotsOf(FacePart.Mouth))
            {
                if (ArtSet != null && artSet.mouth != null) PartAt("Mouth", artSet.mouth, MouthArt, slot, Color.white);
                else Rounded("Mouth", slot.x, slot.y, 62, 10, Dark);
            }
        }

        /// <summary>맞춘 그림의 픽셀 자리를 초상화 좌표로 바꾼다.</summary>
        private static Vector2 ToPortrait(Vector2 art) => new Vector2((art.x - ArtWidth * 0.5f) * 0.5f, (ArtHeight - art.y) * 0.5f);

        /// <summary>전체 프레임 그림에서 한 부위만 잘라 원래 크기로 position에 놓는다.</summary>
        private void PartAt(string name, Sprite source, Rect art, Vector2 position, Color color)
            => Sprite(name, Crop(source, art), position.x, position.y, art.width * 0.5f, art.height * 0.5f, color);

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
