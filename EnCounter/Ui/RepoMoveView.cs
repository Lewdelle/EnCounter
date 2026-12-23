using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using EnCounter.Core;

namespace EnCounter.Ui;

public static class RepoMoveView
{
    public static void Draw(RepoMoveStatus status, bool busy, LocText? error, Action move, Action remove)
    {
        ImGui.SetWindowFontScale(1.5f);
        ImGui.TextColored(Theme.Accent, Loc.T("Important: my plugins are moving!", "Wichtig: Meine Plugins ziehen um!"));
        ImGui.SetWindowFontScale(1f);

        Wrapped(Theme.Text, Loc.T(
            "There is a new repository. Without this move you won't get any more updates.",
            "Es gibt eine neue Repo. Ohne den Umzug bekommst du keine Updates mehr."));
        Wrapped(Theme.Warning, Loc.T(
            "Don't delete the old repository by hand, use step 2. Otherwise your plugins stop loading.",
            "Lösch die alte Repo nicht von Hand, nimm Schritt 2. Sonst starten deine Plugins nicht mehr."));
        ImGui.Spacing();

        Widgets.Card("move", _ =>
        {
            ImGui.TextColored(status.CanRemoveOld ? Theme.Success : Theme.Text, status.CanRemoveOld
                ? Loc.T("1. Done, the new repository is active", "1. Erledigt, die neue Repo ist aktiv")
                : Loc.T("1. Add the new repository and move your plugins", "1. Neue Repo eintragen und Plugins umziehen"));

            if (status.Waiting.Count > 0)
                Wrapped(Theme.Muted, Loc.T("Moves: ", "Zieht um: ") + string.Join(", ", status.Waiting));

            if (status.NotOffered.Count > 0)
                Wrapped(Theme.Warning, Loc.T("Not in the new repository yet: ", "Noch nicht in der neuen Repo: ") + string.Join(", ", status.NotOffered));

            if (Widgets.PrimaryButton(Loc.T("Add new repository", "Neue Repo eintragen"), FontAwesomeIcon.Plus, !busy && !status.CanRemoveOld))
                move();
        }, selected: !status.CanRemoveOld);

        Widgets.Card("remove", _ =>
        {
            ImGui.TextUnformatted(Loc.T("2. Remove the old repository", "2. Alte Repo entfernen"));

            if (!status.CanRemoveOld)
                Wrapped(Theme.Muted, Loc.T("Unlocks after step 1.", "Wird nach Schritt 1 frei."));

            if (Widgets.PrimaryButton(Loc.T("Remove old repository", "Alte Repo entfernen"), FontAwesomeIcon.Trash, !busy && status.CanRemoveOld))
                remove();
        }, selected: status.CanRemoveOld);

        if (busy)
            ImGui.TextColored(Theme.Muted, Loc.T("Working...", "Moment..."));
        else if (error is not null)
            Wrapped(Theme.Danger, $"{error}");
    }

    private static void Wrapped(Vector4 color, string text)
    {
        ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X);
        ImGui.TextUnformatted(text);
        ImGui.PopTextWrapPos();
        ImGui.PopStyleColor();
    }
}
