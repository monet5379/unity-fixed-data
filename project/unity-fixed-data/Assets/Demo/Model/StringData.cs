using System;
using FixedData;

namespace FixedData.Demo
{
    [Serializable]
    public class StringData : IData<string>
    {
        public string ID;
        public string Key;
        public int Arguments;
        public string Korean;
        public string English;
        public string SimplifiedChinese;
        public string TraditionalChinese;
        public string French;
        public string German;
        public string Italian;
        public string Spanish;
        public string Japanese;

        public string GetKey()
        {
            if (!string.IsNullOrEmpty(ID))
            {
                return ID;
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
