using System.Collections;
using System.Collections.Generic;
using FixedData.Json;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace FixedData.Demo
{
    public sealed class JsonSheetDemo : MonoBehaviour
    {
        [SerializeField] private string _label = "JSON";
        [SerializeField] private LanguageNames _language = LanguageNames.Korean;

        private void Start()
        {
            StartCoroutine(LoadAndLog());
        }

        private IEnumerator LoadAndLog()
        {
            AsyncOperationHandle<IList<TextAsset>> handle = Addressables.LoadAssetsAsync<TextAsset>(_label, null);
            yield return handle;

            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[JsonSheetDemo] 라벨({_label}) JSON 을 읽지 못했습니다.\n{handle.OperationException}");
                yield break;
            }

            Dictionary<string, string> sheets = new Dictionary<string, string>();
            IList<TextAsset> assets = handle.Result;
            for (int i = 0; i < assets.Count; i++)
            {
                TextAsset asset = assets[i];
                if (asset == null || string.IsNullOrEmpty(asset.text))
                {
                    continue;
                }

                sheets[asset.name + ".json"] = asset.text;
            }

            Addressables.Release(handle);

            JsonDataManager data = new JsonDataManager();
            data.Register<string, StringData>("StringUI");
            data.Register<string, DialogueStringData>("StringDialogue");
            data.Load(new AddressableJsonSheetSource(sheets));

            StringData[] strings = data.GetValues<string, StringData>();
            Debug.Log($"[JsonSheetDemo] StringUI {strings.Length}행");
            for (int i = 0; i < strings.Length; i++)
            {
                Debug.Log($"[StringUI] {strings[i].GetKey()} = {strings[i].GetString(_language)}");
            }

            DialogueStringData[] dialogues = data.GetValues<string, DialogueStringData>();
            Debug.Log($"[JsonSheetDemo] StringDialogue {dialogues.Length}행");
            for (int i = 0; i < dialogues.Length; i++)
            {
                Debug.Log($"[StringDialogue] {dialogues[i].GetKey()} = {dialogues[i].GetString(_language)}");
            }
        }
    }
}
