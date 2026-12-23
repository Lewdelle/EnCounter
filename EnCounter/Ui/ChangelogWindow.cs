using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace EnCounter.Ui;

public sealed class ChangelogWindow : Window
{
    private readonly string pluginName;
    private readonly IReadOnlyList<ChangelogEntry> entries;
    private readonly Func<string, bool> isNew;
    private readonly Action<string> saveLanguage;
    private Theme.Scope? themeScope;
    private Theme.Scope? windowScope;
    private bool drawn = true;

    public ChangelogWindow(string pluginName, IReadOnlyList<ChangelogEntry> entries, Func<string, bool> isNew, Action<string> saveLanguage)
        : base($"{pluginName} - Changelog###{pluginName}Changelog")
    {
        this.pluginName = pluginName;
        this.entries = entries;
        this.isNew = isNew;
        this.saveLanguage = saveLanguage;

        Size = new Vector2(520, 560);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(380, 300), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };

        RespectCloseHotkey = false;
        DisableWindowSounds = true;
        DisableFadeInFadeOut = true;
    }

    public override void PreDraw()
    {
        // Die Kennung hinter ### hält die gespeicherte Lage, wenn der Titel die Sprache wechselt.
        WindowName = $"{pluginName} - Changelog###{pluginName}Changelog";
        themeScope = Theme.Push();
        windowScope = Theme.PushWindow(collapsed: !drawn);
        drawn = false;
    }

    public override void PostDraw()
    {
        windowScope?.Dispose();
        windowScope = null;
        themeScope?.Dispose();
        themeScope = null;
    }

    public override void Draw()
    {
        drawn = true;
        using var contentScope = Theme.PushContent();
        Decor.Background();

        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Accent, pluginName);
        ImGui.SameLine();
        ImGui.AlignTextToFramePadding();
        ImGui.TextColored(Theme.Muted, "Changelog");
        ImGui.SameLine(ImGui.GetContentRegionMax().X - Widgets.LanguagePillWidth());
        Widgets.LanguagePill(saveLanguage);
        ImGui.Dummy(new Vector2(0, 4));

        foreach (var entry in entries)
        {
            var fresh = isNew(entry.Version);
            Widgets.Card($"entry{entry.Version}", width =>
            {
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(Theme.Accent, $"v{entry.Version.TrimStart('v', 'V')}");
                ImGui.SameLine();
                ImGui.TextColored(Theme.Muted, entry.Date);
                if (fresh)
                {
                    ImGui.SameLine();
                    Widgets.Pill(Loc.T("New", "Neu"), Theme.Accent, Theme.Accent);
                }

                ChangelogView.Draw(entry, width);
            }, fresh);
            ImGui.Spacing();
        }
    }
}
