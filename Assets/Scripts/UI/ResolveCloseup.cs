using System.Collections;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 붕괴하거나 각성한 용병 한 명을 화면 가운데로 크게 당기고, 나머지는 흐리게 가리는 연출.
    /// 공격 연출(AttackCloseup)보다 가까이 당겨서 다리는 아래쪽 조작판 뒤로 가려진다.
    /// </summary>
    public sealed class ResolveCloseup
    {
        private const float OpenTime = 0.25f;
        private const float ReactTime = 0.45f;
        private const float HoldTime = 0.9f; // 글자를 읽을 시간
        private const float CloseTime = 0.25f;

        // 거리는 월드 단위 (1 단위 = 캔버스의 100).
        private const float HeadY = 2.1f; // 확대한 용병의 머리 끝이 놓이는 높이 (BattleStage.Units 기준). 그 위에 글자가 들어간다.
        private const float Scale = 3f / BattleUnitView.DisplayScale; // 평소 크기에 대한 배율
        private const float CollapseShake = 0.16f;
        private const float AwakenSwell = 0.08f; // 각성할 때 잠깐 더 커지는 정도

        private const int FrontOrder = 300; // 흐린 배경(BattleStage.BlurOrder)보다 앞

        private readonly BattleStage _stage;
        private readonly BattleUnitView _view;
        private readonly Vector3 _home;
        private readonly bool _isAwakened;

        /// <param name="home">연출이 끝나고 돌아갈 자리.</param>
        public ResolveCloseup(BattleStage stage, BattleUnitView view, Vector3 home, bool isAwakened)
        {
            _stage = stage;
            _view = view;
            _home = home;
            _isAwakened = isAwakened;
        }

        public IEnumerator Play()
        {
            _stage.ShowBlur(new[] { _view });
            _view.EnterCloseup(FrontOrder, _view.IsAlly, _stage.Light.UnitBrightness);
            _view.ShowResolve(_isAwakened);
            yield return Zoom(new Vector3(0f, HeadY - _view.HeadHeight * Scale, 0f), Scale, OpenTime, 1f);

            if (_isAwakened)
            {
                yield return Swell();
            }
            else
            {
                _view.ShowHitPose();
                yield return WorldTween.Shake(_view.transform, CollapseShake, ReactTime);
            }

            yield return new WaitForSeconds(HoldTime);
            _view.ClearPose();
            yield return Zoom(_home, 1f, CloseTime, 0f);
            _view.LeaveCloseup();
            _stage.HideBlur();
        }

        /// <summary>머리 끝의 높이를 지키며 잠깐 커졌다가 돌아온다.</summary>
        private IEnumerator Swell()
        {
            for (var t = 0f; t < ReactTime; t += Time.deltaTime)
            {
                Apply(Scale * (1f + AwakenSwell * Mathf.Sin(t / ReactTime * Mathf.PI)));
                yield return null;
            }

            Apply(Scale);

            void Apply(float scale) => Place(new Vector3(0f, HeadY - _view.HeadHeight * scale, 0f), scale);
        }

        /// <param name="amount">끝났을 때 배경을 가리고 빛과 글자를 보이는 정도 (0 또는 1).</param>
        private IEnumerator Zoom(Vector3 place, float scale, float duration, float amount)
        {
            var fromPlace = _view.transform.localPosition;
            var fromScale = _view.transform.localScale.x;
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                Apply(UiTween.EaseOut(t / duration), t / duration);
                yield return null;
            }

            Apply(1f, 1f);

            void Apply(float p, float linear)
            {
                Place(Vector3.Lerp(fromPlace, place, p), Mathf.Lerp(fromScale, scale, p));
                var shown = Mathf.Lerp(1f - amount, amount, linear);
                _stage.SetBlur(shown);
                _view.SetResolveAlpha(shown);
            }
        }

        private void Place(Vector3 place, float scale)
        {
            _view.transform.localPosition = place;
            _view.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
