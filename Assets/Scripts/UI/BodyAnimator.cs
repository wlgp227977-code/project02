using System;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>던전에 선 용병과 적의 전신 그림을 움직인다. 평소에는 모두 같은 박자로 idle, 자리를 옮기는 동안에는 walk를 되풀이한다. 외곽선도 같은 장면으로 바꾼다.</summary>
    public class BodyAnimator : MonoBehaviour
    {
        private const float IdleCycleTime = 8f / 7f; // 숨을 한 번 쉬는 시간. 장면 수가 달라도 모두 같은 박자로 움직인다.

        /// <summary>한 바퀴(두 걸음) 걷는 동안 나아가는 거리. 클수록 발을 천천히 놀린다. 그림의 보폭(약 1.5)에 맞추면 발이 너무 빨라 보여 더 크게 잡았다.</summary>
        private const float WalkCycleDistance = 2.7f;
        private const float WalkCyclesPerSecond = BattleView.WalkSpeed / WalkCycleDistance;

        private SpriteRenderer _body;
        private SpriteRenderer _outline;
        private Sprite[] _idle = Array.Empty<Sprite>();
        private Sprite[] _idleOutlines = Array.Empty<Sprite>();
        private Sprite[] _walk = Array.Empty<Sprite>();
        private Sprite[] _walkOutlines = Array.Empty<Sprite>();
        private bool _isWalking;
        private float _walkSpeed;
        private float _walkCycle; // 한 바퀴에서 지금 어디인지 (0~1). 장면 수가 달라도 모두 같은 때에 발을 딛는다.

        public void Show(PortraitArtSet.MotionEntry motion, SpriteRenderer body, SpriteRenderer outline)
        {
            _body = body;
            _outline = outline;
            _idle = Cut(motion.idle.sheet, motion.idle.columns, motion.idle.rows, motion.idle.pivot, motion.idle.pixelsPerUnit);
            _idleOutlines = Cut(motion.idle.outline, motion.idle.columns, motion.idle.rows, motion.idle.outlinePivot, motion.idle.outlinePixelsPerUnit);
            _walk = Cut(motion.walk.sheet, motion.walk.columns, motion.walk.rows, motion.walk.pivot, motion.walk.pixelsPerUnit);
            _walkOutlines = Cut(motion.walk.outline, motion.walk.columns, motion.walk.rows, motion.walk.outlinePivot, motion.walk.outlinePixelsPerUnit);
            Draw();
        }

        /// <param name="forward">바라보는 쪽으로 걷는지. 아니면 뒷걸음질로 보이게 거꾸로 되풀이한다.</param>
        public void Walk(bool forward)
        {
            if (_walk.Length == 0) return; // 걷는 그림이 없으면 idle로 옮겨 간다.
            if (!_isWalking) _walkCycle = 0f;
            _isWalking = true;
            _walkSpeed = forward ? WalkCyclesPerSecond : -WalkCyclesPerSecond;
            Draw();
        }

        public void Stand()
        {
            _isWalking = false;
            Draw();
        }

        private void Update()
        {
            if (_isWalking) _walkCycle = Mathf.Repeat(_walkCycle + _walkSpeed * Time.deltaTime, 1f);
            Draw();
        }

        private void Draw()
        {
            // idle은 저마다 세지 않고 게임 시간으로 정해, 늦게 나오거나 걷다 멈춰도 박자가 맞는다.
            var frame = _isWalking ? _walkCycle * _walk.Length : Mathf.Repeat(Time.time / IdleCycleTime, 1f) * _idle.Length;
            var index = Mathf.Min((int)frame, (_isWalking ? _walk.Length : _idle.Length) - 1);
            _body.sprite = (_isWalking ? _walk : _idle)[index];
            _outline.sprite = (_isWalking ? _walkOutlines : _idleOutlines)[index];
        }

        private void OnDestroy()
        {
            foreach (var sprites in new[] { _idle, _idleOutlines, _walk, _walkOutlines })
            foreach (var sprite in sprites)
                Destroy(sprite);
        }

        /// <summary>시트를 왼쪽 위부터 오른쪽으로, 줄마다 잘라 장면 순서대로 돌려준다.</summary>
        private static Sprite[] Cut(Sprite sheet, int columns, int rows, Vector2 pivot, float pixelsPerUnit)
        {
            if (sheet == null) return Array.Empty<Sprite>();
            var texture = sheet.texture;
            var width = texture.width / columns;
            var height = texture.height / rows;
            var frames = new Sprite[columns * rows];
            for (var i = 0; i < frames.Length; i++)
            {
                var column = i % columns;
                var row = rows - 1 - i / columns; // 텍스처는 아래 줄부터 센다.
                frames[i] = Sprite.Create(texture, new Rect(column * width, row * height, width, height), pivot, pixelsPerUnit,
                    0, SpriteMeshType.FullRect);
            }

            return frames;
        }
    }
}
