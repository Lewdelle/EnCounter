using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace EnCounter.Ui;

public sealed class RepoMoveWindow : Window
{
    private readonly RepoMover mover;
    private Theme.Scope? themeScope;
    private Theme.Scope? windowScope;
    private bool drawn = true;
    private double lastRefresh;

    public RepoMoveWindow(RepoMover mover)
        : base("EnCounter - New repository###EnCounterRepoMove")
    {
        this.mover = mover;

        Size = new Vector2(540, 450);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints { MinimumSize = new Vector2(420, 340), MaximumSize = new Vector2(float.MaxValue, float.MaxValue) };

        RespectCloseHotkey = false;
        DisableWindowSounds = true;
        DisableFadeInFadeOut = true;
    }

    public void OpenIfNeeded()
    {
        mover.Refresh();
        if (!mover.Status.Needed)
            return;

        IsOpen = true;
        BringToFront();
    }

    public override void PreDraw()
    {
        WindowName = $"EnCounter - {Loc.T("New repository", "Neue Repo")}###EnCounterRepoMove";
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

        if (ImGui.GetTime() - lastRefresh > 1)
        {
            lastRefresh = ImGui.GetTime();
            mover.Refresh();
        }

        RepoMoveView.Draw(mover.Status, mover.Busy, mover.Error, mover.MoveToNew, mover.RemoveOld);

        if (!mover.Busy && !mover.Status.Needed)
            IsOpen = false;
    }
}
