using System;
using FixedData;

namespace FixedData.Demo
{
    public enum DialogueTypes
    {
        None,
        Conversation,
        Unlock,
        Warning,
        Lock,
        Event,
    }

    /// <summary>
    /// 조회 키는 <see cref="NPC"/> 다. NPC 가 없으면 Addressables 샘플의 <see cref="Key"/> 를 쓴다.
    /// </summary>
    [Serializable]
    public class DialogueStringData : IData<string>
    {
        public string Key;
        public string Korean;
        public string English;
        public string SimplifiedChinese;
        public string TraditionalChinese;
        public string French;
        public string German;
        public string Italian;
        public string Spanish;
        public string Japanese;

        public DialogueTypes Type;
        public bool IsMain;

        public string ConditionQuest;
        public string IgnoreQuest;
        public string CompleteQuest;

        public string ConditionItem;
        public string IgnoreItem;
        public string AcquireItem;
        public string DiscardItem;

        public string NPC;
        public string Speaker;
        public string Portrait;
        public int Order;
        public int Index;

        public string GetKey()
        {
            if (!string.IsNullOrEmpty(NPC))
            {
                return NPC;
            }

            return Key;
        }

        public void ParseData()
        {
        }

        public void OnLoadData()
        {
        }

        public string GetString(LanguageNames languageName)
        {
            switch (languageName)
            {
                case LanguageNames.Korean: return Korean;
                case LanguageNames.English: return English;
                case LanguageNames.SimplifiedChinese: return SimplifiedChinese;
                case LanguageNames.TraditionalChinese: return TraditionalChinese;
                case LanguageNames.French: return French;
                case LanguageNames.German: return German;
                case LanguageNames.Italian: return Italian;
                case LanguageNames.Spanish: return Spanish;
                case LanguageNames.Japanese: return Japanese;
                default: return English;
            }
        }
    }
}
