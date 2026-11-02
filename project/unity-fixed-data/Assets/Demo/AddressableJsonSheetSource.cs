using System.Collections.Generic;
using FixedData.Json;

namespace FixedData.Demo
{
    internal sealed class AddressableJsonSheetSource : IJsonSheetSource
    {
        private readonly Dictionary<string, string> _sheets;

        public AddressableJsonSheetSource(Dictionary<string, string> sheets)
        {
            _sheets = sheets;
        }

        public bool TryGetJson(string sheetFileName, out string jsonText)
        {
            return _sheets.TryGetValue(sheetFileName, out jsonText);
        }
    }
}
