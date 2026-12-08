namespace NarakaOptimizer.Services;

internal enum AppLanguage
{
    Spanish,
    English
}

internal static class I18n
{
    public static AppLanguage Current { get; set; } = AppLanguage.Spanish;
    public static bool IsEn => Current == AppLanguage.English;
    public static string T(string es, string en) => IsEn ? en : es;
}
