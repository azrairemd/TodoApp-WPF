using System;
using System.Globalization;
using System.IO;
using System.Windows;

namespace TodoAppWPF.Services
{
    public static class LanguageService
    {
        public const string English = "en";
        public const string Turkish = "tr";

        public static string CurrentLanguage { get; private set; } = English;

        public static CultureInfo CurrentCulture =>
            CurrentLanguage == Turkish ? new CultureInfo("tr-TR") : new CultureInfo("en-US");

        public static event Action? LanguageChanged;

        private static readonly string SettingsFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TodoAppWPF", "language.txt");

        public static void LoadSavedLanguage()
        {
            string languageToLoad = English;

            try
            {
                if (File.Exists(SettingsFilePath))
                {
                    var saved = File.ReadAllText(SettingsFilePath).Trim();
                    if (saved == English || saved == Turkish)
                        languageToLoad = saved;
                }
            }
            catch
            {
            }

            ApplyLanguage(languageToLoad, persist: false);
        }

        public static void SetLanguage(string languageCode)
        {
            ApplyLanguage(languageCode, persist: true);
        }

        private static void ApplyLanguage(string languageCode, bool persist)
        {
            if (languageCode != English && languageCode != Turkish)
                languageCode = English;

            string dictPath = languageCode == Turkish
                ? "Resources/Strings.tr.xaml"
                : "Resources/Strings.en.xaml";

            var newDict = new ResourceDictionary
            {
                Source = new Uri(dictPath, UriKind.Relative)
            };

            var appDictionaries = Application.Current.Resources.MergedDictionaries;

            for (int i = appDictionaries.Count - 1; i >= 0; i--)
            {
                var source = appDictionaries[i].Source;
                if (source != null && source.OriginalString.Contains("Strings.", StringComparison.OrdinalIgnoreCase))
                    appDictionaries.RemoveAt(i);
            }

            appDictionaries.Add(newDict);
            CurrentLanguage = languageCode;

            if (persist)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(SettingsFilePath)!);
                    File.WriteAllText(SettingsFilePath, languageCode);
                }
                catch
                {
                }
            }

            LanguageChanged?.Invoke();
        }
    }
}