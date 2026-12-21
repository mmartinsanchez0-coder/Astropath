using UnityEngine;

/// <summary>Stores the selected game language and selects localized text.</summary>
public static class Localization
{
    public enum Language { Spanish, English, Catalan }

    const string PreferenceKey = "Astropath.Language";
    static Language? _language;

    public static Language Current
    {
        get
        {
            if (!_language.HasValue)
            {
                Language initial = Application.systemLanguage == SystemLanguage.Catalan ? Language.Catalan :
                    Application.systemLanguage == SystemLanguage.English ? Language.English : Language.Spanish;
                _language = (Language)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, (int)initial), 0, 2);
            }
            return _language.Value;
        }
    }

    /// <summary>
    /// Persists the player's language choice for subsequent sessions.
    /// </summary>
    public static void SetLanguage(Language language)
    {
        _language = language;
        PlayerPrefs.SetInt(PreferenceKey, (int)language);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Returns the supplied translation for the active language.
    /// </summary>
    public static string Text(string spanish, string english, string catalan)
    {
        switch (Current)
        {
            case Language.English: return english;
            case Language.Catalan: return catalan;
            default: return spanish;
        }
    }

    public static string ScaleNotice => Text(
        "Los tamaños, distancias y escalas orbitales están simplificados para facilitar el juego.",
        "Sizes, distances and orbital scales are simplified for gameplay.",
        "Les mides, les distàncies i les escales orbitals estan simplificades per facilitar el joc.");
}
