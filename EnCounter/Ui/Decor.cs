using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EnCounter.Ui;

public static class Decor
{
    public static void Background(float opacity = 1f, bool title = true) => Bite.Window(opacity, title, Widgets.S(24f));

    public static void HeaderBand(float height, float opacity = 1f)
    {
        var draw = ImGui.GetWindowDrawList();
        var left = ImGui.GetWindowPos().X + 1;
        var width = ImGui.GetWindowSize().X - 2;
        var padding = ImGui.GetStyle().WindowPadding.Y;
        var top = ImGui.GetCursorScreenPos().Y - padding;
        var bottom = MathF.Floor(ImGui.GetCursorScreenPos().Y + height + padding * 0.7f);

        var visible = MathF.Max(top, ImGui.GetWindowPos().Y + ImGui.GetFrameHeight());
        ImGui.PushClipRect(new Vector2(left, visible), new Vector2(left + width, bottom + 1), false);
        draw.AddRectFilled(new Vector2(left, top), new Vector2(left + width, bottom), Theme.U32(Theme.Raised with { W = 0.4f * opacity }));
        Bite.NeonLine(draw, new Vector2(left, bottom), width);
        ImGui.PopClipRect();
    }
}
