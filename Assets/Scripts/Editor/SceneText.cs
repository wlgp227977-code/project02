using System;
using TMPro;
using Unity.Localization;
using Unity.Localization.Components;
using Unity.Localization.Editor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;

namespace NotMyCompanion.EditorTools
{
    /// <summary>씬에 고정으로 놓이는 글자를 스트링 테이블에 연결한다. 실행 중에 코드가 바꾸는 글자에는 쓰지 않는다 (GameText가 맡는다).</summary>
    public static class SceneText
    {
        private const string Table = "UI";

        /// <summary>label이 "camp.title"처럼 테이블 키이면 그 항목에 연결하고, 아니면("X", "?" 등) 글자 그대로 넣는다.</summary>
        public static void Set(TMP_Text text, string label)
        {
            var collection = LocalizationEditorSettings.GetCollection(Table);
            var entry = string.IsNullOrEmpty(label) ? null : collection.SharedData.GetEntry(label);
            if (entry == null)
            {
                if (label != null && label.Contains("."))
                    Debug.LogError($"스트링 테이블 '{Table}'에 '{label}'이 없습니다.", text);
                text.text = label;
                return;
            }

            if (!text.TryGetComponent<LocalizeStringEvent>(out var localize))
                localize = text.gameObject.AddComponent<LocalizeStringEvent>();
            localize.StringReference = new LocalizedString { TableReference = Table, TableEntryReference = label };

            var update = localize.OnUpdateString;
            for (var i = update.GetPersistentEventCount() - 1; i >= 0; i--) UnityEventTools.RemovePersistentListener(update, i);
            var setText = (UnityAction<string>)Delegate.CreateDelegate(typeof(UnityAction<string>), text, "set_text");
            UnityEventTools.AddPersistentListener(update, setText);
            update.SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);

            // 에디터에서도 실제 글자가 보이게 프로젝트 기본 언어의 글자를 넣어 둔다.
            var locale = LocalizationEditorSettings.ActiveSettings.ProjectLocale;
            text.text = collection.GetTable(locale.Identifier).GetEntry<StringEntry>(label).Value;
        }
    }
}
