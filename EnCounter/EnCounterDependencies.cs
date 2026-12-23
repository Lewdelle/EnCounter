namespace EnCounter;

public static class EnCounterDependencies
{
    public static readonly IReadOnlyList<DependencyGroup> Groups =
    [
        new(new("Required", "Erforderlich"), DependencyKind.Required,
        [
            new("Honorific", "Honorific", new("Shows the title above your name.", "Zeigt den Titel über deinem Namen an."), "https://github.com/Caraxi/Honorific",
                [Dependencies.MainRepository]),
        ]),
    ];
}
