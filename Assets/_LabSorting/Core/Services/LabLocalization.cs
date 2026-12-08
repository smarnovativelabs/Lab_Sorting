using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
namespace LabSorting.Services
{
    public sealed class LabLocalization : MonoBehaviour
    {
        public const string PreferenceKey = "Lab.Language";
        public const string ConfirmationKey = "Lab.LanguageSelectionVersion";
        const int ConfirmationVersion = 1;
        public static readonly string[] Codes = { "en", "fr", "tr", "pt", "es", "ar", "de", "id", "nl", "it", "pl", "ru", "ja", "ko", "uk" };
        public static readonly string[] NativeNames = { "English", "Français", "Türkçe", "Português", "Español", "العربية", "Deutsch", "Bahasa Indonesia", "Nederlands", "Italiano", "Polski", "Русский", "日本語", "한국어", "Українська" };
        public static bool EnglishOnly => false;
        public static bool Ready => table != null;
        public static bool HasSavedChoice => Array.IndexOf(Codes,PlayerPrefs.GetString(PreferenceKey,""))>=0;
        // A legacy saved locale is useful for preselection, but does not prove that
        // the player saw and applied the language picker introduced by this migration.
        // Keep this version independent of app releases so later updates do not nag.
        public static bool NeedsLanguageConfirmation => !HasSavedChoice || PlayerPrefs.GetInt(ConfirmationKey,0)<ConfirmationVersion;
        public static bool ConfirmLanguageSelection(string code)
        {
            if(!Ready||IsLoading||Code!=code||PlayerPrefs.GetString(PreferenceKey,"")!=code)return false;
            PlayerPrefs.SetInt(ConfirmationKey,ConfirmationVersion);PlayerPrefs.Save();return true;
        }
        public static bool IsLoading => owner && (owner.loading || owner.selection != null);
        public static int Revision { get; private set; }
        public static string Code { get; private set; } = "en";
        public static bool IsArabic => Code == "ar";
        public static event Action Changed;
        static StringTable table;
        static LabLocalization owner;
        static Regex phrases;
        static readonly Dictionary<string,string> replacements = new Dictionary<string,string>();
        static readonly Dictionary<string,string> cache = new Dictionary<string,string>();
        static readonly Dictionary<string,Font> fonts = new Dictionary<string,Font>();
        static ResourceRequest startupFont;
        static string startupFontName;
        int request; bool loading; Locale pendingLocale; Coroutine selection;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { owner=null;table=null;phrases=null;cache.Clear();replacements.Clear();fonts.Clear();startupFont=null;startupFontName=null;Changed=null;Revision=0;Code="en"; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot() { if(!owner)new GameObject("Lab Localization").AddComponent<LabLocalization>(); }
        void Awake() { if(owner&&owner!=this){Destroy(this);return;}owner=this;DontDestroyOnLoad(gameObject);UnityEngine.SceneManagement.SceneManager.sceneLoaded+=SceneLoaded; }
        void SceneLoaded(UnityEngine.SceneManagement.Scene scene,UnityEngine.SceneManagement.LoadSceneMode mode){StartCoroutine(AttachLabels());}
        System.Collections.IEnumerator AttachLabels()
        {
            yield return null;
            foreach(var label in FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(label.GetComponent<LabSorting.UI.LanguageOptionLabel>()||label.transform.GetComponentInParent<LabSorting.UI.LanguageOptionLabel>())continue;
                if(!label.GetComponent<LabSorting.UI.LabLocalizedLabel>())label.gameObject.AddComponent<LabSorting.UI.LabLocalizedLabel>();
            }
        }
        async void Start()
        {
            if(owner!=this)return;
            try {
                await LocalizationSettings.InitializationOperation.Task;if(!this)return;
                LocalizationSettings.SelectedLocaleChanged+=Load;
                string code=ResolveStartupCode(PlayerPrefs.GetString(PreferenceKey,""),Application.systemLanguage);
                var locale=LocalizationSettings.AvailableLocales.GetLocale(code)??LocalizationSettings.AvailableLocales.GetLocale("en");
                LocalizationSettings.SelectedLocale=locale;Load(locale);
            } catch(Exception e){Debug.LogException(e);}
        }
        public static string ResolveStartupCode(string saved,SystemLanguage device)
        {
            if(Array.IndexOf(Codes,saved)>=0)return saved;
            switch(device) {
                case SystemLanguage.French:return "fr";case SystemLanguage.Turkish:return "tr";
                case SystemLanguage.Portuguese:return "pt";case SystemLanguage.Spanish:return "es";
                case SystemLanguage.Arabic:return "ar";case SystemLanguage.German:return "de";
                case SystemLanguage.Indonesian:return "id";case SystemLanguage.Dutch:return "nl";
                case SystemLanguage.Italian:return "it";case SystemLanguage.Polish:return "pl";
                case SystemLanguage.Russian:return "ru";case SystemLanguage.Japanese:return "ja";
                case SystemLanguage.Korean:return "ko";case SystemLanguage.Ukrainian:return "uk";
                default:return "en";
            }
        }
        async void Load(Locale locale)
        {
            if(!locale||locale!=LocalizationSettings.SelectedLocale)return;int version=++request;loading=true;
            try {
                var result=await LocalizationSettings.StringDatabase.GetTableAsync("LabUI",locale).Task;
                if(!this||version!=request||locale!=LocalizationSettings.SelectedLocale)return;
                if(!result){loading=false;Debug.LogError("Missing LabUI table: "+locale.Identifier.Code);return;}
                // Commit table and font selection atomically; an old async load cannot overwrite a newer choice.
                table=result;Code=locale.Identifier.Code;CompilePhrases();cache.Clear();Revision++;loading=false;Changed?.Invoke();
            } catch(Exception e){if(this&&version==request){loading=false;Debug.LogException(e);}}
        }
        public static bool Select(string code)
        {
            // A locale change restarts Unity's preload operation. Keep accepting newer choices
            // while it runs; the request version below discards superseded table loads.
            if(Array.IndexOf(Codes,code)<0||(!Ready&&!LocalizationSettings.InitializationOperation.IsDone))return false;
            var locale=LocalizationSettings.AvailableLocales.GetLocale(code);if(!locale)return false;
            if(!owner)return false;
            PlayerPrefs.SetString(PreferenceKey,code);PlayerPrefs.Save();
            owner.pendingLocale=locale;
            if(owner.selection==null)owner.selection=owner.StartCoroutine(owner.ApplySelection());
            return true;
        }
        System.Collections.IEnumerator ApplySelection()
        {
            // Coalesce choices made in one frame and let Unity finish each preload before
            // changing its locale again. Interrupting a preload invalidates its table handles.
            yield return null;
            while(pendingLocale)
            {
                yield return LocalizationSettings.InitializationOperation;
                var locale=pendingLocale;pendingLocale=null;
                LocalizationSettings.SelectedLocale=locale;Load(locale);
                yield return LocalizationSettings.InitializationOperation;
                while(loading)yield return null;
            }
            selection=null;
        }
        static void CompilePhrases()
        {
            replacements.Clear();phrases=null;
            foreach(var entry in table.Values){var key=entry.Key;var value=entry.LocalizedValue;if(!string.IsNullOrEmpty(key)&&!string.IsNullOrEmpty(value)&&key!=value&&!key.StartsWith("ui."))replacements[key]=value;}
            if(replacements.Count>0)phrases=new Regex("(?<![\\p{L}])(?:"+string.Join("|",replacements.Keys.OrderByDescending(k=>k.Length).Select(Regex.Escape))+")(?![\\p{L}])",RegexOptions.CultureInvariant);
        }
        public static string Text(string source)
        {
            if(string.IsNullOrEmpty(source)||!table)return source;if(cache.TryGetValue(source,out var value))return value;
            value=table.GetEntry(source)?.LocalizedValue;if(string.IsNullOrEmpty(value)||value==source)value=phrases==null?source:phrases.Replace(source,m=>replacements[m.Value]);
            if(cache.Count>=1024)cache.Clear();cache[source]=value;return value;
        }
        public static string Key(string key,string fallback)=>table?.GetEntry(key)?.LocalizedValue??Text(fallback);
        static string FontName(string code) => code=="ar"?"Arabic":code=="ja"?"Japanese":code=="ko"?"Korean":"Latin";

        internal static void PreloadStartupFont()
        {
            var code=ResolveStartupCode(PlayerPrefs.GetString(PreferenceKey,""),Application.systemLanguage);
            if(code=="en" || startupFont!=null)return;
            var name=FontName(code);
            if(fonts.ContainsKey(name))return;
            startupFontName=name;
            startupFont=Resources.LoadAsync<Font>("Localization/Fonts/"+name);
        }

        public static Font FontFor(string code,Font original)
        {
            if(code=="en")return original;
            string name=FontName(code);
            if(!fonts.TryGetValue(name,out var font))
            {
                if(startupFont!=null && name==startupFontName)
                {
                    font=startupFont.asset as Font;
                    startupFont=null;
                }
                else font=Resources.Load<Font>("Localization/Fonts/"+name);
                fonts[name]=font;
            }
            return font?font:original;
        }
        public static void NextLanguage(){if(Ready)Select(Codes[(Array.IndexOf(Codes,Code)+1)%Codes.Length]);}
        void OnDestroy(){if(owner!=this)return;LocalizationSettings.SelectedLocaleChanged-=Load;UnityEngine.SceneManagement.SceneManager.sceneLoaded-=SceneLoaded;owner=null;table=null;cache.Clear();}
    }
}
