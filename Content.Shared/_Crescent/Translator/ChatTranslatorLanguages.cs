namespace Content.Shared._Crescent.Translator;

public static class ChatTranslatorLanguages
{
    // short codes the translator works with
    public static readonly string[] Supported = { "en", "ru", "tr" };

    // cyrillic is russian, latin is english or turkish
    // the writer's own ui language decides between those two, turkish letters too when there's no writer
    public static string? Guess(string text, string? authorLanguage = null)
    {
        var cyrillic = 0;
        var latin = 0;
        var turkish = 0;
        foreach (var c in text)
        {
            if (c is >= 'Ѐ' and <= 'ӿ')
                cyrillic++;
            else if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z')
                latin++;
            else if (c is 'ğ' or 'Ğ' or 'ş' or 'Ş' or 'ı' or 'İ' or 'ç' or 'Ç' or 'ö' or 'Ö' or 'ü' or 'Ü')
            {
                latin++;
                turkish++;
            }
        }

        if (cyrillic + latin < 3)
            return null;

        if (cyrillic >= latin)
            return "ru";

        if (authorLanguage is "en" or "tr")
            return turkish > 0 ? "tr" : authorLanguage;

        return turkish > 0 ? "tr" : "en";
    }

    // ru-RU -> ru
    public static string Short(string culture)
    {
        var dash = culture.IndexOf('-');
        return (dash > 0 ? culture[..dash] : culture).ToLowerInvariant();
    }
}
