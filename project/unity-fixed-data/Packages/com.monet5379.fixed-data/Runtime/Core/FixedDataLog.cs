using System;
using System.Collections.Generic;
using UnityEngine;

namespace FixedData
{
    internal static class FixedDataLog
    {
        private const string JsonPrefix = "[JsonDataManager] ";
        private const string ScriptablePrefix = "[ScriptableDataManager] ";

        internal static void ErrorJson(string message)
        {
            Debug.LogError(JsonPrefix + message);
        }

        internal static void ErrorScriptable(string message)
        {
            Debug.LogError(ScriptablePrefix + message);
        }

        internal static void RowProcessingError(Type rowType, string detail)
        {
            Debug.LogError(rowType + ", " + detail);
        }

        internal static void LogJsonStoreConflict(
            Type rowType,
            Type existingKeyType,
            Type requestedKeyType,
            bool existingIsMulti,
            bool expectMulti,
            string sheetName)
        {
            if (existingKeyType != requestedKeyType)
            {
                Debug.LogError($"{JsonPrefix}{rowType.Name} 은 키 타입 {existingKeyType.Name} 으로 등록되어 있습니다. 시트: {sheetName}");
                return;
            }

            if (existingIsMulti != expectMulti)
            {
                string kind = existingIsMulti ? "다중 행" : "단일 행";
                Debug.LogError($"{JsonPrefix}{rowType.Name} 은 {kind}으로 등록되어 있습니다. 시트: {sheetName}");
            }
        }

        internal static void LogScriptableStoreConflict(
            Type assetType,
            Type existingKeyType,
            Type requestedKeyType,
            bool existingIsMulti,
            bool expectMulti,
            string groupName)
        {
            if (existingKeyType != requestedKeyType)
            {
                Debug.LogError($"{ScriptablePrefix}{assetType.Name} 은 키 타입 {existingKeyType.Name} 으로 등록되어 있습니다. 그룹: {groupName}");
                return;
            }

            if (existingIsMulti != expectMulti)
            {
                string kind = existingIsMulti ? "다중 키" : "단일 키";
                Debug.LogError($"{ScriptablePrefix}{assetType.Name} 은 {kind}으로 등록되어 있습니다. 그룹: {groupName}");
            }
        }

        internal static void LogJsonLookupMismatch(HashSet<Type> logged, Type rowType, bool storeIsMulti, bool requestMulti, Type storeKeyType)
        {
            if (!logged.Add(rowType))
            {
                return;
            }

            if (storeIsMulti != requestMulti)
            {
                string message = storeIsMulti
                    ? $"{JsonPrefix}{rowType.Name} 은 다중 행 시트입니다. TryGetAll 을 사용합니다."
                    : $"{JsonPrefix}{rowType.Name} 은 단일 행 시트입니다. TryGet 을 사용합니다.";
                Debug.LogError(message);
                return;
            }

            Debug.LogError($"{JsonPrefix}{rowType.Name} 의 키 타입은 {storeKeyType.Name} 입니다.");
        }

        internal static void LogScriptableLookupMismatch(HashSet<Type> logged, Type assetType, bool storeIsMulti, bool requestMulti, Type storeKeyType)
        {
            if (!logged.Add(assetType))
            {
                return;
            }

            if (storeIsMulti != requestMulti)
            {
                string message = storeIsMulti
                    ? $"{ScriptablePrefix}{assetType.Name} 은 다중 키 그룹입니다. TryGetAll 을 사용합니다."
                    : $"{ScriptablePrefix}{assetType.Name} 은 단일 키 그룹입니다. TryGet 을 사용합니다.";
                Debug.LogError(message);
                return;
            }

            Debug.LogError($"{ScriptablePrefix}{assetType.Name} 의 키 타입은 {storeKeyType.Name} 입니다.");
        }

        internal static void LogScriptableSingleLookupMismatch(HashSet<Type> logged, Type assetType, bool storeIsMulti)
        {
            if (!logged.Add(assetType))
            {
                return;
            }

            string message = storeIsMulti
                ? $"{ScriptablePrefix}{assetType.Name} 은 다중 키 그룹입니다. TryGetAll 을 사용합니다."
                : $"{ScriptablePrefix}{assetType.Name} 은 단일 키 그룹입니다. TryGet 을 사용합니다.";
            Debug.LogError(message);
        }
    }
}
