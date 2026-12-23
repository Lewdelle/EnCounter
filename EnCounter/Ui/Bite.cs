using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EnCounter.Ui;

public static unsafe class Bite
{
    private const float GlowSize = 6f;

    public static float Radius(float height) => MathF.Min(Widgets.S(14f), height * 0.5f);

    public static void Fill(ImDrawListPtr draw, Vector2 min, Vector2 max, float round, uint color, bool flip = false)
    {
        Outline(draw, min, max, round, flip);
        draw.PathFillConvex(color);
    }

    public static void Stroke(ImDrawListPtr draw, Vector2 min, Vector2 max, float round, uint color, float thickness = 1f, bool flip = false)
    {
        Outline(draw, min + new Vector2(0.5f), max - new Vector2(0.5f), round, flip);
        draw.PathStroke(color, ImDrawFlags.Closed, thickness);
    }

    public static void Neon(ImDrawListPtr draw, Vector2 min, Vector2 max, float round, float alpha = 1f, float thickness = 1f, bool flip = false)
    {
        var first = draw.VtxBuffer.Size;
        Stroke(draw, min, max, round, Theme.Pack(1f, 1f, 1f, alpha), thickness, flip);
        Tint(draw, first, min, max, false);
    }

    public static void Glow(ImDrawListPtr draw, Vector2 min, Vector2 max, float round, float alpha = 1f, bool flip = false)
    {
        var first = draw.VtxBuffer.Size;
        for (var i = 1; i <= GlowSize; i++)
        {
            var fade = 1f - i / (GlowSize + 1f);
            var grow = new Vector2(i);
            Stroke(draw, min - grow, max + grow, round + i, Theme.Pack(1f, 1f, 1f, 0.42f * fade * fade * alpha), 1.6f, flip);
        }

        Tint(draw, first, min, max, true);
    }

    public static void Frame(ImDrawListPtr draw, Vector2 min, Vector2 max, bool active, bool hovered, float alpha = 1f, bool flip = false)
    {
        var round = Radius(max.Y - min.Y);
        var turned = flip && hovered;

        Fill(draw, min, max, round, Theme.U32(Fade(active ? Theme.Selected : Theme.Raised, alpha)), turned);

        if (!active && !hovered)
        {
            Stroke(draw, min, max, round, Theme.U32(Fade(Theme.Border, alpha)));
            return;
        }

        Glow(draw, min, max, round, alpha, turned);
        Neon(draw, min, max, round, alpha, 1f, turned);
    }

    public static void NeonLine(ImDrawListPtr draw, Vector2 start, float width, float height = 1f)
    {
        var middle = start + new Vector2(width / 2, 0);
        var end = new Vector2(0, height);
        var (cyan, violet, magenta) = (Theme.U32(Theme.Cyan), Theme.U32(Theme.Violet), Theme.U32(Theme.Accent));

        draw.AddRectFilledMultiColor(start, middle + end, cyan, violet, violet, cyan);
        draw.AddRectFilledMultiColor(middle, start + new Vector2(width, height), violet, magenta, magenta, violet);
    }

    public static void Heart(ImDrawListPtr draw, Vector2 center, float r, uint color)
    {
        const float Root = 0.7071f;

        var circles = center.Y - Root * r;

        draw.AddCircleFilled(new Vector2(center.X - r, circles), r, color);
        draw.AddCircleFilled(new Vector2(center.X + r, circles), r, color);
        draw.AddRectFilled(new Vector2(center.X - r * Root, circles), new Vector2(center.X + r * Root, circles + r), color);
        draw.AddTriangleFilled(
            new Vector2(center.X - r * (1f + Root), circles + Root * r),
            new Vector2(center.X + r * (1f + Root), circles + Root * r),
            new Vector2(center.X, circles + r * (1f + 2f * Root)),
            color);
    }

    // ImGui kennt je Fenster nur eine Rundung und zeichnet den Titel vor dem Inhalt, deshalb rückt die Fläche nachträglich nach hinten.
    public static void Window(float opacity, bool title, float round)
    {
        var draw = ImGui.GetWindowDrawList();
        var min = ImGui.GetWindowPos();
        var size = ImGui.GetWindowSize();
        var max = min + size;

        ImGui.PushClipRect(min, max, false);
        draw.AddDrawCmd();
        var first = draw.CmdBuffer.Size - 1;

        Fill(draw, min, max, round, Theme.U32(Theme.Background with { W = opacity }));

        var corner = size * new Vector2(0.45f, 0.5f);
        var clear = Theme.U32(Theme.Cyan with { W = 0f });
        var inset = new Vector2(1f);
        draw.AddRectFilledMultiColor(min + inset, min + corner, Theme.U32(Theme.Cyan with { W = 0.10f * opacity }), clear, clear, clear);
        clear = Theme.U32(Theme.Accent with { W = 0f });
        draw.AddRectFilledMultiColor(max - corner, max - inset, clear, clear, Theme.U32(Theme.Accent with { W = 0.15f * opacity }), clear);

        if (title)
        {
            ImGui.PushClipRect(min, new Vector2(max.X, min.Y + ImGui.GetFrameHeight()), false);
            Fill(draw, min, max, round, Theme.U32(Theme.Header with { W = opacity }));
            ImGui.PopClipRect();
        }

        Neon(draw, min, max, round);
        draw.AddDrawCmd();
        MoveToBack(draw, first, draw.CmdBuffer.Size - 1);

        // Einen leeren letzten Befehl verwirft ChannelsMerge und rechnet dann mit falschen Indizes weiter.
        draw.AddRectFilled(min, min, Theme.U32(Theme.Background));
        ImGui.PopClipRect();
    }

    private static void MoveToBack(ImDrawListPtr draw, int first, int end)
    {
        var commands = new Span<ImDrawCmd>(draw.CmdBuffer.Data, end);
        var moved = commands[first..].ToArray();
        commands[..first].CopyTo(commands[moved.Length..]);
        moved.CopyTo(commands);
    }

    private static void Outline(ImDrawListPtr draw, Vector2 min, Vector2 max, float round, bool flip)
    {
        var big = MathF.Max(0f, MathF.Min(round, MathF.Min(max.X - min.X, max.Y - min.Y) - 2f));
        var small = MathF.Min(big, 2f);
        var (a, b) = flip ? (big, small) : (small, big);

        draw.PathClear();
        draw.PathArcTo(new Vector2(min.X + a, min.Y + a), a, MathF.PI, MathF.PI * 1.5f);
        draw.PathArcTo(new Vector2(max.X - b, min.Y + b), b, MathF.PI * 1.5f, MathF.PI * 2f);
        draw.PathArcTo(new Vector2(max.X - a, max.Y - a), a, 0f, MathF.PI * 0.5f);
        draw.PathArcTo(new Vector2(min.X + b, max.Y - b), b, MathF.PI * 0.5f, MathF.PI);
    }

    private static void Tint(ImDrawListPtr draw, int first, Vector2 min, Vector2 max, bool cornersOnly)
    {
        var size = max - min;
        var vertices = new Span<ImDrawVert>(draw.VtxBuffer.Data, draw.VtxBuffer.Size)[first..];

        foreach (ref var vertex in vertices)
        {
            var at = (vertex.Pos - min) / size;
            var t = Math.Clamp((at.X + at.Y) / 2f, 0f, 1f);
            var color = t < 0.5f
                ? Vector4.Lerp(Theme.Cyan, Theme.Violet, t * 2f)
                : Vector4.Lerp(Theme.Violet, Theme.Accent, t * 2f - 1f);
            var alpha = (vertex.Col >> 24) / 255f;

            vertex.Col = Theme.Pack(color.X, color.Y, color.Z, cornersOnly ? alpha * MathF.Abs(2f * t - 1f) : alpha);
        }
    }

    private static Vector4 Fade(Vector4 color, float alpha) => color with { W = color.W * alpha };
}
