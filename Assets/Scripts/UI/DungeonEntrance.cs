using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 캠프에서 던전으로 들어가는 연출. 던전 그림의 입구를 화면 가운데로 끌어오며 마을을 통째로 확대해
    /// 입구 안으로 걸어 들어가는 것처럼 보이게 하고, 끝에서 화면을 검게 덮는다.
    /// </summary>
    public class DungeonEntrance : MonoBehaviour
    {
        private const float ZoomDuration = 1.6f;
        private const float EndScale = 18f; // 입구의 아치가 화면 전체를 덮는 배율
        private const float FadeOutUi = 0.25f; // 아래 값은 모두 ZoomDuration에 대한 비율
        private const float FadeOutTown = 0.35f;
        private const float BlackoutStart = 0.6f;

        [Tooltip("던전 건물 그림")]
        [SerializeField] private RectTransform dungeonArt;
        [Tooltip("던전 그림에서 입구 안쪽의 위치 (왼쪽 아래 0,0 ~ 오른쪽 위 1,1)")]
        [SerializeField] private Vector2 entrancePoint = new Vector2(0.505f, 0.27f);
        [Tooltip("함께 확대할 배경과 건물 묶음. 모두 같은 부모의 자식이어야 한다")]
        [SerializeField] private RectTransform[] zoomTargets = new RectTransform[0];
        [Tooltip("던전 그림을 가리지 않게 사라지는 다른 건물")]
        [SerializeField] private CanvasGroup[] fadingBuildings = new CanvasGroup[0];
        [Tooltip("조작 UI")]
        [SerializeField] private CanvasGroup ui;
        [Tooltip("화면을 검게 덮는 그림. 연출 중에는 클릭도 막는다")]
        [SerializeField] private Image blackout;

        public bool IsEntering { get; private set; }

        private void Awake() => blackout.gameObject.SetActive(false);

        /// <summary>연출을 시작하고, 화면이 완전히 검어지면 onCovered를 부른다.</summary>
        public void Enter(Action onCovered)
        {
            if (IsEntering) return;
            IsEntering = true;
            EventSystem.current.SetSelectedGameObject(null); // 연출 중에 키보드로 뒤의 버튼을 누르지 못하게 한다.
            StartCoroutine(Zoom(onCovered));
        }

        private IEnumerator Zoom(Action onCovered)
        {
            SetBlackout(0f);
            blackout.gameObject.SetActive(true);

            var space = zoomTargets[0].parent;
            var rect = dungeonArt.rect;
            var entrance = space.InverseTransformPoint(dungeonArt.TransformPoint(rect.min + Vector2.Scale(rect.size, entrancePoint)));
            entrance.z = 0f;
            var center = (Vector3)((RectTransform)space).rect.center;

            var positions = Array.ConvertAll(zoomTargets, target => target.localPosition);
            for (var t = 0f; t < ZoomDuration; t += Time.deltaTime)
            {
                Apply(t / ZoomDuration);
                yield return null;
            }

            Apply(1f);
            yield return null; // 완전히 검은 화면을 한 번 그린 뒤 씬을 바꾼다.
            onCovered();

            void Apply(float p)
            {
                // 배율을 지수로 키워야 일정한 속도로 다가가는 것처럼 보인다. 처음에는 천천히 출발한다.
                var scale = Mathf.Pow(EndScale, p * p);
                var focus = Vector3.Lerp(entrance, center, Mathf.SmoothStep(0f, 1f, p * 1.5f));
                for (var i = 0; i < zoomTargets.Length; i++)
                {
                    zoomTargets[i].localScale = new Vector3(scale, scale, 1f);
                    zoomTargets[i].localPosition = focus + (positions[i] - entrance) * scale;
                }

                ui.alpha = 1f - Mathf.Clamp01(p / FadeOutUi);
                foreach (var building in fadingBuildings)
                    building.alpha = 1f - Mathf.Clamp01(p / FadeOutTown);
                SetBlackout(Mathf.InverseLerp(BlackoutStart, 1f, p));
            }
        }

        private void SetBlackout(float alpha) => blackout.color = new Color(0f, 0f, 0f, alpha);
    }
}
