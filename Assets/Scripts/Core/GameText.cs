using System.Collections.Generic;
using Unity.Localization;
using UnityEngine;

namespace NotMyCompanion.Core
{
    /// <summary>
    /// 화면에 보이는 글자를 스트링 테이블(Assets/Localization/UI)에서 가져온다.
    /// 값이 들어가는 글자는 테이블에 {name}처럼 적고, 같은 이름으로 값을 넘긴다.
    /// </summary>
    public static class GameText
    {
        private const string Table = "UI";

        public static string Get(string key, params (string name, object value)[] values)
        {
            object[] arguments = null;
            if (values.Length > 0)
            {
                var named = new Dictionary<string, object>(values.Length);
                foreach (var (name, value) in values) named[name] = value;
                arguments = new object[] { named };
            }

            var text = LocalizationSettings.ResourceDatabase.GetLocalizedString(Table, key, null, arguments);
            if (text != null) return text;

            // 빠진 글자를 화면에서도 알아볼 수 있게 키를 그대로 보여 준다.
            Debug.LogError($"스트링 테이블 '{Table}'에 '{key}'가 없습니다.");
            return key;
        }
    }
}
