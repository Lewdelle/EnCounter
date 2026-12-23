using Dalamud.Plugin;

namespace EnCounter;

public enum Language { English, German }

public readonly record struct LocText(string En, string De)
{
    public override string ToString() => Loc.T(En, De);
}

public static class Loc
{
    private static IDalamudPluginInterface? pluginInterface;
    private static bool followsDalamud = true;

    public static Language Current { get; private set; }

    public static event Action? Changed;

    public static string T(string en, string de) => Current == Language.German ? de : en;

    public static string T(LocText text) => T(text.En, text.De);

    public static void Init(IDalamudPluginInterface pi, string? saved)
    {
        Dispose();
        pluginInterface = pi;
        followsDalamud = saved is null;
        Current = FromCode(saved ?? pi.UiLanguage);
        pi.LanguageChanged += OnDalamudLanguageChanged;
    }

    public static void Dispose()
    {
        if (pluginInterface is not null)
            pluginInterface.LanguageChanged -= OnDalamudLanguageChanged;

        pluginInterface = null;
        Changed = null;
    }

    public static void Toggle(Action<string> save)
    {
        followsDalamud = false;
        var next = Current == Language.German ? Language.English : Language.German;
        Set(next);
        save(Code(next));
    }

    private static void OnDalamudLanguageChanged(string code)
    {
        if (followsDalamud)
            Set(FromCode(code));
    }

    private static void Set(Language language)
    {
        if (language == Current)
            return;

        Current = language;
        Changed?.Invoke();
    }

    private static Language FromCode(string? code) =>
        string.Equals(code, "de", StringComparison.OrdinalIgnoreCase) ? Language.German : Language.English;

    private static string Code(Language language) => language == Language.German ? "de" : "en";
}
