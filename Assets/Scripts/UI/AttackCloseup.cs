using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NotMyCompanion.Combat;
using UnityEngine;

namespace NotMyCompanion.UI
{
    /// <summary>
    /// 공격하는 쪽과 맞는 쪽을 화면 가운데로 모아 확대하고, 나머지는 흐리게 가리는 연출.
    /// 공격·피격 그림이 있으면 그 그림을, 없으면 평소 그림을 보여 준다 (PortraitArtSet).
    /// </summary>
    public sealed class AttackCloseup
    {
        private const float OpenTime = 0.2f;
        private const float WindUpTime = 0.1f;
        private const float StrikeTime = 0.07f;
        private const float HoldTime = 0.4f; // 맞은 뒤 피해량을 읽을 시간
        private const float CloseTime = 0.2f;

        // 거리는 월드 단위 (1 단위 = 캔버스의 100).
        private const float GroundY = -2.3f; // 확대한 유닛의 발이 놓이는 높이 (BattleStage.Units 기준). 아래쪽 조작판 바로 위다.
        private const float FrontX = 2.2f; // 가운데에서 맨 앞 유닛까지
        private const float Spacing = 2.2f;
        private const float EdgeMargin = 1.9f;
        // 평소 크기에 대한 배율. 평소 크기(DisplayScale)를 바꿔도 확대한 크기는 그대로다.
        private const float SingleScale = 1.9f / BattleUnitView.DisplayScale;
        private const float GroupScale = 1.5f / BattleUnitView.DisplayScale; // 맞는 쪽이 여럿일 때
        private const float MaxScaledSize = 2.1f / BattleUnitView.DisplayScale; // 보스처럼 큰 적은 용병의 키에 대해 이만큼까지만 커진다.
        private const float WindUpDistance = 0.35f;
        private const float StrikeDistance = 0.9f;
        private const float RecoilDistance = 0.35f;

        private const int FrontOrder = 300; // 흐린 배경(BattleStage.BlurOrder)보다 앞

        private readonly BattleStage _stage;
        private readonly Func<BattleUnitView, Vector3> _homeOf;
        private readonly BattleUnitView _attacker;
        private readonly List<BattleUnitView> _struck;
        private readonly List<BattleUnitView> _all;
        private readonly CombatSkill _skill;
        private readonly float _direction; // 공격하는 방향. 오른쪽이면 1, 왼쪽이면 -1

        /// <param name="struck">공격이 닿는 유닛. 빗나가도 넣는다.</param>
        /// <param name="helped">공격하면서 함께 효과를 받는 같은 편. 공격하는 쪽 뒤에 선다.</param>
        /// <param name="homeOf">연출이 끝나고 돌아갈 자리.</param>
        public AttackCloseup(BattleStage stage, BattleUnitView attacker, IEnumerable<BattleUnitView> struck, IEnumerable<BattleUnitView> helped,
            CombatSkill skill, Func<BattleUnitView, Vector3> homeOf)
        {
            _stage = stage;
            _attacker = attacker;
            _skill = skill;
            _homeOf = homeOf;
            // 도플갱어가 정체를 드러내면 같은 편끼리도 공격하므로, 편이 아니라 서 있는 자리로 방향을 정한다.
            _struck = struck.OrderBy(view => Mathf.Abs(X(view) - X(attacker))).ToList();
            _direction = X(_struck[0]) > X(attacker) ? 1f : -1f;
            _all = new List<BattleUnitView> { attacker };
            _all.AddRange(helped);
            _all.AddRange(_struck);
        }

        /// <summary>배경을 흐리고 유닛을 가운데로 모아 확대한다.</summary>
        public IEnumerator Open()
        {
            _stage.ShowBlur(_all);
            for (var i = 0; i < _all.Count; i++)
                _all[i].EnterCloseup(FrontOrder + _all.Count - i, _struck.Contains(_all[i]) ? _direction < 0f : _direction > 0f, _stage.Light.UnitBrightness); // 공격하는 쪽이 맨 앞에 보인다.
            _attacker.ShowAttackPose(_skill);

            var scales = _all.Select(ScaleOf).ToArray();
            var places = _all.Select((view, i) => PlaceOf(view, scales[i])).ToArray();
            return Zoom(places, scales, OpenTime, 1f);
        }

        /// <summary>공격하는 쪽이 움츠렸다가 내지르고, 맞은 쪽은 밀려난다.</summary>
        /// <param name="hit">실제로 맞은 유닛. 빗나간 유닛은 빠진다.</param>
        public IEnumerator Strike(ICollection<BattleUnitView> hit)
        {
            var forward = new Vector3(_direction, 0f, 0f);
            var start = _attacker.transform.localPosition;
            yield return WorldTween.Move(_attacker.transform, start - forward * WindUpDistance, WindUpTime);
            yield return WorldTween.Move(_attacker.transform, start + forward * StrikeDistance, StrikeTime);
            foreach (var view in _struck.Where(hit.Contains))
            {
                view.ShowHitPose();
                view.transform.localPosition += forward * RecoilDistance;
            }
        }

        /// <summary>잠시 보여 준 뒤 모두 제자리로 돌려보내고 배경을 되돌린다.</summary>
        public IEnumerator Close()
        {
            yield return new WaitForSeconds(HoldTime);
            foreach (var view in _all) view.ClearPose();
            yield return Zoom(_all.Select(_homeOf).ToArray(), _all.Select(view => 1f).ToArray(), CloseTime, 0f);
            foreach (var view in _all) view.LeaveCloseup();
            _stage.HideBlur();
        }

        private IEnumerator Zoom(Vector3[] places, float[] scales, float duration, float blur)
        {
            var fromPlaces = _all.Select(view => view.transform.localPosition).ToArray();
            var fromScales = _all.Select(view => view.transform.localScale.x).ToArray();
            for (var t = 0f; t < duration; t += Time.deltaTime)
            {
                Apply(UiTween.EaseOut(t / duration), t / duration);
                yield return null;
            }

            Apply(1f, 1f);

            void Apply(float p, float linear)
            {
                for (var i = 0; i < _all.Count; i++)
                {
                    _all[i].transform.localPosition = Vector3.Lerp(fromPlaces[i], places[i], p);
                    var scale = Mathf.Lerp(fromScales[i], scales[i], p);
                    _all[i].transform.localScale = new Vector3(scale, scale, 1f);
                }

                _stage.SetBlur(Mathf.Lerp(1f - blur, blur, linear));
            }
        }

        private float ScaleOf(BattleUnitView view)
            => Mathf.Min(_struck.Count > 1 ? GroupScale : SingleScale, MaxScaledSize / view.BodyScale);

        private Vector3 PlaceOf(BattleUnitView view, float scale)
        {
            var isStruck = _struck.Contains(view);
            var line = isStruck ? _struck : _all.Take(_all.Count - _struck.Count).ToList();
            // 화면이 좁거나 인원이 많으면 화면 밖으로 나가지 않게 서로 가까이 선다.
            var room = _stage.HalfWidth - EdgeMargin - FrontX;
            var spacing = line.Count > 1 ? Mathf.Min(Spacing, room / (line.Count - 1)) : 0f;
            var x = FrontX + spacing * line.IndexOf(view);
            return new Vector3((isStruck ? _direction : -_direction) * x, GroundY - BattleUnitView.FeetY * scale, 0f);
        }

        private static float X(BattleUnitView view) => view.transform.localPosition.x;
    }
}
