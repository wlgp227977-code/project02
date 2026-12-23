using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 전투와 방 화면에서 UI 뒤에 놓이는 월드: 배경, 바닥, 그 위에 서는 유닛.
    /// 카메라가 비추는 범위를 캔버스에 맞추므로 월드의 1 단위는 언제나 캔버스의 100이고, 화면 가운데가 원점이다.
    /// 그래서 화면 비율이 달라져도 월드의 유닛과 UI가 어긋나지 않는다.
    /// </summary>
    public class BattleStage : MonoBehaviour
    {
        /// <summary>월드 1 단위에 해당하는 캔버스의 길이.</summary>
        public const float PixelsPerUnit = 100f;

        private const float GroundTop = 0.42f; // 화면 아래에서 바닥 끝까지, 화면 높이에 대한 비율
        private const int BackdropOrder = -100;

        [SerializeField] private Camera view;
        [SerializeField] private RectTransform canvas;
        [SerializeField] private SpriteRenderer backdrop;
        [SerializeField] private SpriteRenderer ground;
        [Tooltip("유닛이 서는 곳")]
        [SerializeField] private Transform units;

        private Vector2 _fittedSize;

        public Transform Units => units;

        private void Awake()
        {
            // 임시 도형은 씬에 저장되지 않아 실행할 때 넣는다.
            backdrop.sprite = PlaceholderSprites.Square;
            ground.sprite = PlaceholderSprites.Square;
            backdrop.sortingOrder = BackdropOrder;
            ground.sortingOrder = BackdropOrder + 1;
        }

        private void OnEnable() => Fit();

        private void LateUpdate()
        {
            if (canvas.rect.size != _fittedSize) Fit(); // 창 크기가 바뀌었다.
        }

        /// <summary>카메라와 배경을 캔버스 크기에 맞춘다.</summary>
        private void Fit()
        {
            _fittedSize = canvas.rect.size;
            var size = _fittedSize / PixelsPerUnit;
            if (size.y <= 0f) return;

            view.orthographicSize = size.y * 0.5f;
            Cover(backdrop.transform, size, 0f, 1f);
            Cover(ground.transform, size, 0f, GroundTop);
        }

        /// <summary>화면 폭 전체와, 화면 높이의 bottom~top(0~1)을 덮는다.</summary>
        private static void Cover(Transform target, Vector2 screen, float bottom, float top)
        {
            target.localPosition = new Vector3(0f, ((bottom + top) * 0.5f - 0.5f) * screen.y, 0f);
            target.localScale = new Vector3(screen.x, (top - bottom) * screen.y, 1f);
        }
    }
}
