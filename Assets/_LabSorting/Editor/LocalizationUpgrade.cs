using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;
using LabSorting.Services;
namespace LabSorting.Editor
{
    public static class LocalizationUpgrade
    {
        [Serializable] public class Row {public string key; public string[] texts;}
        [Serializable] public class Catalog {public string[] codes; public Row[] entries;}
        [MenuItem("Tools/Lab Sorting/Import 15 Languages")]
        public static void Apply()
        {
            var data=JsonUtility.FromJson<Catalog>(File.ReadAllText("Assets/_LabSorting/Localization/Translations.json"));
            if(data.codes.Length!=15||data.entries.Any(e=>e.texts.Length!=15||e.texts.Any(string.IsNullOrWhiteSpace)))throw new Exception("Invalid translation catalog");
            var collection=LocalizationEditorSettings.GetStringTableCollection("LabUI");
            if(!AssetDatabase.IsValidFolder("Assets/_LabSorting/Localization/Locales"))AssetDatabase.CreateFolder("Assets/_LabSorting/Localization","Locales");
            for(int i=0;i<data.codes.Length;i++)
            {
                var code=data.codes[i];var locale=LocalizationEditorSettings.GetLocales().FirstOrDefault(l=>l.Identifier.Code==code);
                if(!locale)
                {
                    locale=Locale.CreateLocale(code);locale.LocaleName=LabLocalization.NativeNames[i];
                    AssetDatabase.CreateAsset(locale,"Assets/_LabSorting/Localization/Locales/"+code+".asset");LocalizationEditorSettings.AddLocale(locale);
                }
                var table=collection.StringTables.FirstOrDefault(t=>t.LocaleIdentifier.Code==code)??(StringTable)collection.AddNewTable(new LocaleIdentifier(code));
                foreach(var entry in data.entries)table.AddEntry(entry.key,entry.texts[i]);
                foreach(var pair in new[]{("ui.language.title","LANGUAGE"),("ui.language.hint","Choose your language"),("ui.language.apply","APPLY")})
                    table.AddEntry(pair.Item1,data.entries.First(e=>e.key==pair.Item2).texts[i]);
                LocalizationEditorSettings.SetPreloadTableFlag(table,true);EditorUtility.SetDirty(table);
            }
            EditorUtility.SetDirty(collection.SharedData);EditorUtility.SetDirty(collection);
            LocalizationEditorSettings.EditorEvents.RaiseCollectionModified(null,collection);
            // Dynamic font rendering must use the bundled face, not an OS-only font.
            foreach(var file in Directory.GetFiles("Assets/Resources/Localization/Fonts").Where(p=>p.EndsWith(".ttf")||p.EndsWith(".otf")))
            {
                var importer=AssetImporter.GetAtPath(file.Replace('\\','/')) as TrueTypeFontImporter;
                if(importer)
                {
                    var latin=AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Localization/Fonts/Latin.ttf");
                    var fallback=file.EndsWith("Arabic.ttf")?new[]{latin}:Array.Empty<Font>();
                    bool change=importer.fontTextureCase!=FontTextureCase.Dynamic||!importer.includeFontData||!importer.fontReferences.SequenceEqual(fallback);
                    if(change){importer.fontTextureCase=FontTextureCase.Dynamic;importer.includeFontData=true;importer.fontReferences=fallback;importer.SaveAndReimport();}
                }
            }
            AssetDatabase.SaveAssets();
            File.WriteAllText("Logs/Localization-import.txt","Imported "+data.entries.Length+" entries for "+data.codes.Length+" languages");
        }
    }
}
