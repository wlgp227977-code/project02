using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프에서 UI 뒤에 놓이는 월드: 배경과 건물. 카메라가 비추는 범위를 캔버스에 맞추므로
    /// 월드의 1 단위는 캔버스의 BattleStage.PixelsPerUnit이고 화면 가운데가 원점이다.
    /// </summary>
    public class CampStage : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private RectTransform canvas;
        [Tooltip("배경과 건물 전체. 화면 아래 가운데가 원점이라 화면 비율이 달라져도 아래쪽 바와 어긋나지 않는다")]
        [SerializeField] private Transform town;

        private Vector2 _fittedSize;
        private Vector2 _center;
        private float _zoom = 1f;

        private void OnEnable() => Fit();

        private void LateUpdate()
        {
            if (canvas.rect.size != _fittedSize) Fit(); // 창 크기가 바뀌었다.
        }

        /// <summary>center를 화면 가운데에 두고 zoom배로 확대해 비춘다. 처음에는 원점을 1배로 비춘다.</summary>
        public void Look(Vector2 center, float zoom)
        {
            _center = center;
            _zoom = zoom;
            Fit();
        }

        private void Fit()
        {
            _fittedSize = canvas.rect.size;
            var height = _fittedSize.y / BattleStage.PixelsPerUnit;
            if (height <= 0f) return;

            view.orthographicSize = height * 0.5f / _zoom;
            view.transform.localPosition = new Vector3(_center.x, _center.y, view.transform.localPosition.z);
            town.localPosition = new Vector3(0f, -height * 0.5f, 0f);
        }
    }
}
