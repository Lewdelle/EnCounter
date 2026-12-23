using System.Text.RegularExpressions;

namespace EnCounter.Core;

// Honorific zeigt Titel über 32 Zeichen gar nicht an, statt sie zu kürzen.
public static partial class TitleTemplate
{
    public const int MaxTitleLength = 32;

    private const int MaxFirstName = 15;

    public const int MaxDigits = 4;

    public const int MaxPersonalFreeText = MaxTitleLength - MaxFirstName - MaxDigits;

    // Alte Schreibweise, kommt in selbst getippten Vorlagen noch vor.
    [GeneratedRegex(@"\[Name\]|\[Count\]|\[Anzahl\]")]
    private static partial Regex Placeholders();

    public static string Modernise(string template) =>
        (template ?? string.Empty).Replace("[Anzahl]", "[Count]");

    public const int MinFirstName = 2;

    public static int FreeTextLength(string template) =>
        Placeholders().Replace(template ?? string.Empty, string.Empty).Length;

    public static int MaxNameLengthFor(string template)
    {
        var rest = MaxTitleLength - FreeTextLength(template) - MaxDigits;
        return rest < MinFirstName ? 0 : Math.Min(rest, MaxFirstName);
    }

    public static string FirstName(string? voll)
    {
        if (string.IsNullOrEmpty(voll))
            return string.Empty;

        var leer = voll.IndexOf(' ');
        return leer > 0 ? voll[..leer] : voll;
    }

    // Honorific verwirft jeden Titel mit Steuerzeichen.
    public static string Clean(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        if (!text.Any(char.IsControl))
            return text;

        return new string([.. text.Where(c => !char.IsControl(c))]);
    }

    public static bool HasControlCharacters(string? text) =>
        text is not null && text.Any(char.IsControl);

    public static string Render(string template, string? name, int count) =>
        (template ?? string.Empty)
            .Replace("[Name]", name ?? string.Empty)
            .Replace("[Count]", count.ToString())
            .Replace("[Anzahl]", count.ToString());

    public static string Build(Rule rule, string name, int personal, int total,
                               bool outgoing = false)
    {
        var (mitNamen, ohneNamen) = VorlagenFuer(rule, outgoing);

        if (!rule.ShowName)
            return Clean(Render(ohneNamen, null, total));

        var persoenlich = Clean(Render(mitNamen, FirstName(name), personal));

        if (persoenlich.Length <= MaxTitleLength)
            return persoenlich;

        return Clean(Render(ohneNamen, null, total));
    }

    public const string ExampleName = "Stella Nordlys";
    public const int ExamplePersonalCount = 7;
    public const int ExampleTotalCount = 42;

    public static string Preview(Rule rule, bool outgoing = false) =>
        Build(rule, ExampleName, ExamplePersonalCount, ExampleTotalCount, outgoing);

    // Die Gegenvorlage gilt nur bei Both, sonst wirkt ein Text, den die Oberfläche nicht zeigt.
    public static (string WithName, string WithoutName) VorlagenFuer(Rule rule, bool outgoing)
    {
        if (!outgoing || rule.Direction != CountDirection.Both)
            return (rule.PersonalTemplate, rule.GeneralTemplate);

        var mitNamen = string.IsNullOrWhiteSpace(rule.GivenPersonalTemplate)
            ? rule.PersonalTemplate
            : rule.GivenPersonalTemplate;

        var ohneNamen = string.IsNullOrWhiteSpace(rule.GivenGeneralTemplate)
            ? rule.GeneralTemplate
            : rule.GivenGeneralTemplate;

        return (mitNamen, ohneNamen);
    }
}
