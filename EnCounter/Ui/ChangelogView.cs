using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace EnCounter.Ui;

public static class ChangelogView
{
    public static void Draw(ChangelogEntry entry, float width)
    {
        var separatorHeight = Widgets.S(1f);
        Bite.NeonLine(ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos(), width, separatorHeight);
        ImGui.Dummy(new Vector2(width, separatorHeight));

        Group(Loc.T("Info", "Infos"), FontAwesomeIcon.InfoCircle, Theme.Cyan, entry.Infos, width);
        Group("Features", FontAwesomeIcon.Star, Theme.Accent, entry.Features, width);
        Group(Loc.T("Changes", "Änderungen"), FontAwesomeIcon.SyncAlt, Theme.Violet, entry.Changes, width);
        Group("Fixes", FontAwesomeIcon.Wrench, Theme.Success, entry.Fixes, width);
    }

    private static void Group(string title, FontAwesomeIcon icon, Vector4 color, IReadOnlyList<LocText> points, float width)
    {
        if (points.Count == 0)
            return;

        ImGui.Dummy(new Vector2(0, Widgets.S(2f)));
        Widgets.Icon(icon, color);
        ImGui.SameLine();
        ImGui.TextColored(color, title);

        foreach (var point in points)
        {
            ImGui.TextColored(Theme.Muted, "•");
            ImGui.SameLine();
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width - 16);
            ImGui.TextUnformatted(point.ToString());
            ImGui.PopTextWrapPos();
        }
    }
}
