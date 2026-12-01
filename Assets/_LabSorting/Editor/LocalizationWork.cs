using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.UI;

namespace LabSorting.Editor
{
    [InitializeOnLoad]
    public static class LocalizationWork
    {
        [Serializable] public class Entry { public string key, en, es; }
        [Serializable] public class Export { public Entry[] entries; public string[] sceneTexts; }
        static LocalizationWork() { EditorApplication.update += Poll; }
        static void Poll()
        {
            const string request = "Logs/Localization.request";
            if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            var action = File.ReadAllText(request).Trim();
            File.Delete(request);
            try
            {
                if (action == "export")
                {
                    var collection = LocalizationEditorSettings.GetStringTableCollection("LabUI");
                    var en = collection.StringTables.First(t => t.LocaleIdentifier.Code == "en");
                    var es = collection.StringTables.First(t => t.LocaleIdentifier.Code == "es");
                    var data = new Export {
                        entries = collection.SharedData.Entries.Select(e => new Entry { key=e.Key, en=en.GetEntry(e.Id)?.LocalizedValue, es=es.GetEntry(e.Id)?.LocalizedValue }).ToArray(),
                        sceneTexts = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(t=>t.text).Distinct().ToArray()
                    };
                    File.WriteAllText("Logs/Localization-export.json", JsonUtility.ToJson(data,true));
                }
                File.WriteAllText("Logs/Localization-result.txt", "DONE " + action);
            }
            catch(Exception e) { File.WriteAllText("Logs/Localization-result.txt",e.ToString()); Debug.LogException(e); }
        }
    }
}
