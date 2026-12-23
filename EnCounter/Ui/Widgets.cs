using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Utility;
using Dalamud.Plugin.Services;

namespace EnCounter.Ui;

public static class Widgets
{
    private static ITextureProvider? textures;

    public static void Init(ITextureProvider textureProvider) => textures = textureProvider;

    public static void SectionHeader(string label, string? help = null)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var text = label.ToUpperInvariant();
        var size = ImGui.CalcTextSize(text);
        var y = pos.Y + size.Y / 2;
        var line = Theme.U32(Theme.CardBorder);

        var iconText = FontAwesomeIcon.QuestionCircle.ToIconString();
        var iconSize = Vector2.Zero;
        if (help is not null)
        {
            ImGui.PushFont(UiBuilder.IconFont);
            iconSize = ImGui.CalcTextSize(iconText);
            ImGui.PopFont();
        }

        var lineEnd = pos.X + width - (help is null ? 0 : iconSize.X + 8);
        draw.AddLine(new Vector2(pos.X, y), new Vector2(pos.X + 14, y), Theme.U32(Theme.Cyan), 1f);
        draw.AddText(new Vector2(pos.X + 22, pos.Y), Theme.U32(Theme.Text), text);
        draw.AddLine(new Vector2(pos.X + 30 + size.X, y), new Vector2(lineEnd, y), line, 1f);

        if (help is not null)
        {
            var iconPos = new Vector2(pos.X + width - iconSize.X, pos.Y + (size.Y - iconSize.Y) / 2);
            var hovered = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(iconPos, iconPos + iconSize);
            ImGui.PushFont(UiBuilder.IconFont);
            draw.AddText(iconPos, Theme.U32(hovered ? Theme.Accent : Theme.Muted), iconText);
            ImGui.PopFont();
            if (hovered)
                ImGui.SetTooltip(help);
        }

        ImGui.Dummy(new Vector2(width, size.Y + 4));
    }

    public static void Pill(string text, Vector4 border, Vector4 color, Vector4? dot = null)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var textSize = ImGui.CalcTextSize(text);
        var dotSpace = dot is null ? 0f : S(11f);
        var size = new Vector2(textSize.X + S(18) + dotSpace, textSize.Y + S(6));

        Bite.Stroke(draw, pos, pos + size, Bite.Radius(size.Y), Theme.U32(border));
        if (dot is { } d)
            draw.AddCircleFilled(new Vector2(pos.X + S(12), pos.Y + size.Y / 2), S(3f), Theme.U32(d));
        draw.AddText(new Vector2(pos.X + S(9) + dotSpace, pos.Y + S(3)), Theme.U32(color), text);

        ImGui.Dummy(size);
    }

    public static void StatusPill(string text, Vector4 dot) => Pill(text, Theme.Border, Theme.Text, dot);

    public static bool ClickPill(string id, string text, Vector4 dot, string tooltip)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(PillWidth(text, true), ImGui.CalcTextSize(text).Y + S(6));

        var clicked = ImGui.InvisibleButton($"##{id}", size);
        var hovered = ImGui.IsItemHovered();

        Bite.Frame(draw, pos, pos + size, false, hovered);
        draw.AddCircleFilled(new Vector2(pos.X + S(12), pos.Y + size.Y / 2), S(3f), Theme.U32(dot));
        draw.AddText(new Vector2(pos.X + S(20), pos.Y + S(3)), Theme.U32(Theme.Text), text);

        if (hovered)
            ImGui.SetTooltip(tooltip);

        return clicked;
    }

    public static float PillWidth(string text, bool withDot) => ImGui.CalcTextSize(text).X + S(18) + (withDot ? S(11f) : 0f);

    public static void LanguagePill(Action<string> save)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var german = Loc.Current == Language.German;
        var code = german ? "DE" : "EN";
        var iconText = FontAwesomeIcon.Language.ToIconString();

        ImGui.PushFont(UiBuilder.IconFont);
        var iconSize = ImGui.CalcTextSize(iconText);
        ImGui.PopFont();

        var textSize = ImGui.CalcTextSize(code);
        var size = new Vector2(LanguagePillWidth(), textSize.Y + S(6));

        var clicked = ImGui.InvisibleButton("##language", size);
        var hovered = ImGui.IsItemHovered();

        Bite.Frame(draw, pos, pos + size, false, hovered);

        ImGui.PushFont(UiBuilder.IconFont);
        draw.AddText(new Vector2(pos.X + S(10), pos.Y + (size.Y - iconSize.Y) / 2), Theme.U32(Theme.Accent), iconText);
        ImGui.PopFont();
        draw.AddText(new Vector2(pos.X + S(16) + iconSize.X, pos.Y + S(3)), Theme.U32(hovered ? Theme.Text : Theme.Muted), code);

        if (hovered)
            ImGui.SetTooltip(german
                ? "Sprache: Deutsch. Klick wechselt zu Englisch."
                : "Language: English. Click to switch to German.");

        if (clicked)
            Loc.Toggle(save);
    }

    public static float LanguagePillWidth()
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var iconWidth = ImGui.CalcTextSize(FontAwesomeIcon.Language.ToIconString()).X;
        ImGui.PopFont();
        return iconWidth + ImGui.CalcTextSize("DE").X + S(26);
    }

    public static bool Toggle(string id, ref bool value)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(S(30), S(16));
        var row = MathF.Max(size.Y, ImGui.GetFrameHeight());

        ImGui.SetCursorScreenPos(pos - new Vector2(0, (row - size.Y) / 2));
        var clicked = ImGui.InvisibleButton(id, new Vector2(size.X, row));
        if (clicked)
            value = !value;

        var hovered = ImGui.IsItemHovered();
        // Der Platzhalter hält die Zeilenfolge an den Maßen des Schalters statt an der Klickfläche.
        ImGui.SetCursorScreenPos(pos);
        ImGui.Dummy(size);

        var round = Bite.Radius(size.Y);
        Bite.Fill(draw, pos, pos + size, round, Theme.U32(value ? Theme.Selected : Theme.Input));
        if (hovered)
            Bite.Glow(draw, pos, pos + size, round);
        if (value || hovered)
            Bite.Neon(draw, pos, pos + size, round);
        else
            Bite.Stroke(draw, pos, pos + size, round, Theme.U32(Theme.Outline));

        var knob = pos + new Vector2(value ? size.X - S(13) : S(3), S(3));
        Bite.Fill(draw, knob, knob + new Vector2(S(10)), S(5f), Theme.U32(value ? Theme.Accent : Theme.Muted));
        return clicked;
    }

    public static bool ToggleRow(string label, ref bool value, float width, string? tooltip = null)
    {
        var start = ImGui.GetCursorScreenPos();
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(label);
        if (tooltip is not null && ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);

        // Bildschirmkoordinaten, weil SameLine sich in Tabellen auf die Spalte bezieht.
        ImGui.SetCursorScreenPos(new Vector2(start.X + width - S(30), start.Y + (ImGui.GetFrameHeight() - S(16)) / 2));
        return Toggle($"##{label}", ref value);
    }

    public static bool Segmented<T>(string id, IReadOnlyList<T> values, Func<T, string> label, ref T selected, float width)
        where T : struct, Enum
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var height = ImGui.GetFrameHeight();
        var cell = width / values.Count;
        var changed = false;

        var round = Bite.Radius(height);
        Bite.Fill(draw, pos, pos + new Vector2(width, height), round, Theme.U32(Theme.Input));
        Bite.Stroke(draw, pos, pos + new Vector2(width, height), round, Theme.U32(Theme.CardBorder));

        for (var i = 0; i < values.Count; i++)
        {
            var min = pos + new Vector2(cell * i, 0);
            var max = min + new Vector2(cell, height);
            var isSelected = EqualityComparer<T>.Default.Equals(values[i], selected);

            ImGui.SetCursorScreenPos(min);
            if (ImGui.InvisibleButton($"{id}{i}", new Vector2(cell, height)) && !isSelected)
            {
                selected = values[i];
                changed = true;
                isSelected = true;
            }

            var hovered = ImGui.IsItemHovered();
            if (isSelected)
                Bite.Fill(draw, min, max, round, Theme.U32(Theme.Selected));
            if (isSelected || hovered)
                Bite.Neon(draw, min, max, round);

            var text = label(values[i]);
            var textSize = ImGui.CalcTextSize(text);
            draw.AddText(min + new Vector2((cell - textSize.X) / 2, (height - textSize.Y) / 2),
                Theme.U32(isSelected || hovered ? Theme.Text : Theme.Muted), text);
        }

        ImGui.SetCursorScreenPos(pos);
        ImGui.Dummy(new Vector2(width, height));
        return changed;
    }

    public static bool Tabs(string id, IReadOnlyList<(FontAwesomeIcon Icon, string Label)> tabs, ref int selected, int mainTabs)
    {
        var named = TabsWidth(tabs, mainTabs) <= ImGui.GetContentRegionAvail().X ? mainTabs : 0;

        return DrawTabs(id, tabs, ref selected, named);
    }

    public static bool IconTabs(string id, IReadOnlyList<(FontAwesomeIcon Icon, string Label)> tabs, ref int selected) =>
        DrawTabs(id, tabs, ref selected, 0);

    private static bool DrawTabs(string id, IReadOnlyList<(FontAwesomeIcon Icon, string Label)> tabs, ref int selected, int named)
    {
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var height = ImGui.GetFrameHeight();
        var x = start.X;
        var changed = false;

        for (var i = 0; i < tabs.Count; i++)
        {
            var (icon, label) = tabs[i];
            var active = selected == i;
            var iconSize = IconSize(icon);
            var min = new Vector2(x, start.Y);
            var max = min + new Vector2(TabWidth(tabs[i], i < named, active), height);

            ImGui.SetCursorScreenPos(min);
            if (ImGui.InvisibleButton($"{id}{i}", max - min) && !active)
            {
                selected = i;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            if (hovered && i >= named)
                ImGui.SetTooltip(label);

            Bite.Frame(draw, min, max, active, hovered);

            ImGui.PushFont(UiBuilder.IconFont);
            draw.AddText(new Vector2(min.X + S(11), min.Y + (height - iconSize.Y) / 2), Theme.U32(Theme.Accent), icon.ToIconString());
            ImGui.PopFont();

            if (i < named)
                draw.AddText(new Vector2(min.X + S(17) + iconSize.X, min.Y + (height - ImGui.GetTextLineHeight()) / 2),
                    Theme.U32(active || hovered ? Theme.Text : Theme.Muted), label);

            if (active)
                Bite.Heart(draw, new Vector2(max.X - S(16), min.Y + height / 2 - 1), S(2.9f), Theme.U32(Theme.Accent));

            x = max.X + S(8);
        }

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(x - S(8) - start.X, height));
        return changed;
    }

    private static float TabWidth((FontAwesomeIcon Icon, string Label) tab, bool named, bool active) =>
        IconSize(tab.Icon).X + S(22) + (named ? ImGui.CalcTextSize(tab.Label).X + S(6) : 0) + (active ? S(17) : 0);

    private static float TabsWidth(IReadOnlyList<(FontAwesomeIcon Icon, string Label)> tabs, int named)
    {
        var width = S(17f) - S(8f);
        for (var i = 0; i < tabs.Count; i++)
            width += TabWidth(tabs[i], i < named, false) + S(8);

        return width;
    }

    private static Vector2 IconSize(FontAwesomeIcon icon)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var size = ImGui.CalcTextSize(icon.ToIconString());
        ImGui.PopFont();
        return size;
    }

    public static bool SearchField(string id, string hint, ref string text)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.CalcItemWidth(), ImGui.GetFrameHeight());
        var round = Bite.Radius(size.Y);

        Bite.Fill(draw, pos, pos + size, round, Theme.U32(Theme.Input));

        var clear = new Vector4(0, 0, 0, 0);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, clear);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, clear);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, clear);
        var icons = size.X >= S(120f);
        var clearWidth = icons && text.Length > 0 ? S(24f) : 0f;
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(icons ? S(30f) : S(12f), ImGui.GetStyle().FramePadding.Y));
        ImGui.SetNextItemWidth(size.X - clearWidth);
        var changed = ImGui.InputTextWithHint(id, hint, ref text, 64);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor(3);

        var active = ImGui.IsItemActive() || ImGui.IsItemHovered();

        if (icons)
            DrawFieldIcon(draw, pos, S(30f), size.Y, FontAwesomeIcon.Search, Theme.Accent);

        if (clearWidth > 0)
        {
            ImGui.SameLine(0, 0);
            if (ImGui.InvisibleButton($"{id}clear", new Vector2(clearWidth, size.Y)))
            {
                text = string.Empty;
                changed = true;
            }

            var hovered = ImGui.IsItemHovered();
            active |= hovered;
            DrawFieldIcon(draw, new Vector2(pos.X + size.X - clearWidth, pos.Y), clearWidth, size.Y, FontAwesomeIcon.Times, hovered ? Theme.Text : Theme.Muted);
            if (hovered)
                ImGui.SetTooltip(Loc.T("Clear search", "Suche leeren"));
        }

        if (active)
            Bite.Neon(draw, pos, pos + size, round);
        else
            Bite.Stroke(draw, pos, pos + size, round, Theme.U32(Theme.Outline));

        return changed;
    }

    public static bool TextField(string id, string hint, ref string text, int maxLength, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.CalcItemWidth(), ImGui.GetFrameHeight());
        var round = Bite.Radius(size.Y);
        var clear = new Vector4(0, 0, 0, 0);

        Bite.Fill(draw, pos, pos + size, round, Theme.U32(Theme.Input));

        ImGui.PushStyleColor(ImGuiCol.FrameBg, clear);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, clear);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, clear);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(S(12f), ImGui.GetStyle().FramePadding.Y));
        ImGui.SetNextItemWidth(size.X);
        var changed = ImGui.InputTextWithHint(id, hint, ref text, maxLength, flags);
        ImGui.PopStyleVar();
        ImGui.PopStyleColor(3);

        if (ImGui.IsItemActive() || ImGui.IsItemHovered())
            Bite.Neon(draw, pos, pos + size, round);
        else
            Bite.Stroke(draw, pos, pos + size, round, Theme.U32(Theme.Outline));

        return changed;
    }

    private static void DrawFieldIcon(ImDrawListPtr draw, Vector2 pos, float width, float height, FontAwesomeIcon icon, Vector4 color) =>
        IconAt(draw, pos, new Vector2(width, height), icon, color);

    public static void IconAt(ImDrawListPtr draw, Vector2 pos, Vector2 area, FontAwesomeIcon icon, Vector4 color)
    {
        var size = IconSize(icon);
        ImGui.PushFont(UiBuilder.IconFont);
        draw.AddText(pos + (area - size) / 2, Theme.U32(color), icon.ToIconString());
        ImGui.PopFont();
    }

    public static bool Button(string label, Vector2 size = default)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var text = label.Split("##")[0];
        var textSize = ImGui.CalcTextSize(text);
        size = new Vector2(size.X > 0 ? size.X : textSize.X + ImGui.GetStyle().FramePadding.X * 2 + S(6), size.Y > 0 ? size.Y : ImGui.GetFrameHeight());

        var clicked = ImGui.InvisibleButton(label, size);
        Bite.Frame(draw, pos, pos + size, ImGui.IsItemActive(), ImGui.IsItemHovered(), ImGui.GetStyle().Alpha, flip: true);
        draw.AddText(pos + (size - textSize) / 2, Theme.U32(Theme.Text with { W = ImGui.GetStyle().Alpha }), text);
        return clicked;
    }

    public static float ButtonWidth(string label) => ImGui.CalcTextSize(label).X + ImGui.GetStyle().FramePadding.X * 2 + S(6);

    private static uint typing;

    // Unsichtbarer ImGui-Regler unter eigener Zeichnung, damit Strg+Klick zum Eintippen weiter geht.
    public static bool Slider(string id, ref float value, float min, float max, string format, float width)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var height = ImGui.GetFrameHeight();
        var trackWidth = width - S(58f);
        var hash = ImGui.GetID(id);
        var visible = typing == hash;
        var clear = new Vector4(0, 0, 0, 0);

        ImGui.PushStyleColor(ImGuiCol.FrameBg, visible ? Theme.Input : clear);
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, visible ? Theme.Input : clear);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, visible ? Theme.Input : clear);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, clear);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, clear);
        ImGui.PushStyleColor(ImGuiCol.Text, visible ? Theme.Text : clear);
        ImGui.SetNextItemWidth(trackWidth);
        var changed = ImGui.SliderFloat(id, ref value, min, max, format);
        ImGui.PopStyleColor(6);

        var active = ImGui.IsItemActive();
        var hovered = ImGui.IsItemHovered();
        if (active && ImGui.GetIO().WantTextInput)
            typing = hash;
        else if (visible)
            typing = 0;

        if (!visible)
        {
            var edge = 2f + ImGui.GetStyle().GrabMinSize / 2;
            var share = max > min ? Math.Clamp((value - min) / (max - min), 0f, 1f) : 0f;
            var heart = pos.X + edge + (trackWidth - edge * 2) * share;
            var top = pos.Y + height / 2 - S(2.5f);

            draw.AddRectFilled(new Vector2(pos.X, top), new Vector2(pos.X + trackWidth, top + S(5)), Theme.U32(Theme.Outline with { W = 0.5f }));
            Bite.NeonLine(draw, new Vector2(pos.X, top), heart - pos.X, S(5f));
            Bite.Heart(draw, new Vector2(heart, pos.Y + height / 2 - S(1.5f)), S(5f), Theme.U32(Theme.Background));
            Bite.Heart(draw, new Vector2(heart, pos.Y + height / 2 - S(1.5f)), S(4f), Theme.U32(active || hovered ? Theme.Accent : Theme.Text));
        }

        var text = Value(format, value);
        draw.AddText(new Vector2(pos.X + width - ImGui.CalcTextSize(text).X, pos.Y + (height - ImGui.GetTextLineHeight()) / 2), Theme.U32(Theme.Muted), text);
        return changed;
    }

    private static string Value(string format, float value)
    {
        var match = System.Text.RegularExpressions.Regex.Match(format, @"%\.(\d)f");
        return match.Success
            ? format.Replace(match.Value, value.ToString("F" + match.Groups[1].Value)).Replace("%%", "%")
            : format.Contains('%') ? value.ToString("0.##") : format;
    }

    public static bool BeginPopup(string id) => Popup(() => ImGui.BeginPopup(id));

    public static bool BeginContextMenu(string id) => Popup(() => ImGui.BeginPopupContextItem(id));

    private static bool Popup(Func<bool> begin)
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(S(12f)));
        bool open;
        using (Theme.PushWindow())
            open = begin();
        ImGui.PopStyleVar();

        if (open)
            Bite.Window(1f, false, S(18f));

        return open;
    }

    public static bool MenuEntry(string label, bool selected = false, bool enabled = true, Vector2 size = default)
    {
        var draw = ImGui.GetWindowDrawList();
        var clear = new Vector4(0, 0, 0, 0);

        draw.ChannelsSplit(2);
        draw.ChannelsSetCurrent(1);
        ImGui.PushStyleColor(ImGuiCol.Header, clear);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, clear);
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, clear);
        var clicked = ImGui.Selectable(label, selected, enabled ? ImGuiSelectableFlags.None : ImGuiSelectableFlags.Disabled, size);
        ImGui.PopStyleColor(3);

        var clipMin = draw.GetClipRectMin();
        var clipMax = draw.GetClipRectMax();
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        min.X = MathF.Max(min.X, clipMin.X);
        max.X = MathF.Min(max.X, clipMax.X);
        var hovered = enabled && ImGui.IsItemHovered();

        draw.ChannelsSetCurrent(0);
        if (hovered || selected)
        {
            var round = Bite.Radius(max.Y - min.Y);
            Bite.Fill(draw, min, max, round, Theme.U32(Theme.Selected));
            Bite.Neon(draw, min, max, round);
        }

        draw.ChannelsMerge();

        if (selected)
            Bite.Heart(draw, new Vector2(max.X - 14, (min.Y + max.Y) / 2 - 1), 2.7f, Theme.U32(Theme.Accent));

        return clicked;
    }

    public static bool PrimaryButton(string label, FontAwesomeIcon icon, bool enabled = true)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var iconText = icon.ToIconString();

        ImGui.PushFont(UiBuilder.IconFont);
        var iconSize = ImGui.CalcTextSize(iconText);
        ImGui.PopFont();

        var textSize = ImGui.CalcTextSize(label);
        var size = new Vector2(iconSize.X + textSize.X + S(30), ImGui.GetFrameHeight());

        var clicked = ImGui.InvisibleButton($"##{label}", size) && enabled;
        var hovered = ImGui.IsItemHovered() && enabled;

        var fg = enabled ? Theme.OnAccent : Theme.Muted;
        var round = Bite.Radius(size.Y);
        if (hovered)
            Bite.Glow(draw, pos, pos + size, round, 1f, true);
        Bite.Fill(draw, pos, pos + size, round, Theme.U32(enabled ? Theme.Accent : Theme.Raised), hovered);
        if (hovered)
            Bite.Stroke(draw, pos, pos + size, round, Theme.U32(Theme.Text), 1f, true);

        var y = pos.Y + (size.Y - textSize.Y) / 2;
        ImGui.PushFont(UiBuilder.IconFont);
        draw.AddText(new Vector2(pos.X + S(12), pos.Y + (size.Y - iconSize.Y) / 2), Theme.U32(fg), iconText);
        ImGui.PopFont();
        draw.AddText(new Vector2(pos.X + S(18) + iconSize.X, y), Theme.U32(fg), label);

        return clicked;
    }

    public static float PrimaryButtonWidth(string label, FontAwesomeIcon icon)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var iconWidth = ImGui.CalcTextSize(icon.ToIconString()).X;
        ImGui.PopFont();
        return iconWidth + ImGui.CalcTextSize(label).X + S(30);
    }

    public static bool IconButton(string id, FontAwesomeIcon icon, string? tooltip = null)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0, 0, 0, 0));
        var clicked = ImGui.Button($"{icon.ToIconString()}##{id}");
        ImGui.PopStyleColor();
        ImGui.PopFont();

        if (tooltip is not null && ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);

        return clicked;
    }

    public static void Icon(FontAwesomeIcon icon, Vector4 color)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        ImGui.TextColored(color, icon.ToIconString());
        ImGui.PopFont();
    }

    public static void GameIcon(uint iconId, float size)
    {
        GameIconAt(ImGui.GetCursorScreenPos(), iconId, size);
        ImGui.Dummy(new Vector2(size, size));
    }

    public const ImDrawFlags IconCorners = ImDrawFlags.RoundCornersTopRight | ImDrawFlags.RoundCornersBottomLeft;

    public static void GameIconAt(Vector2 pos, uint iconId, float size)
    {
        var draw = ImGui.GetWindowDrawList();
        var max = pos + new Vector2(size, size);
        var round = Bite.Radius(size * 0.6f);

        Bite.Fill(draw, pos, max, round, Theme.U32(Theme.Raised));

        if (iconId != 0 && textures is not null)
        {
            var wrap = textures.GetFromGameIcon(new GameIconLookup(iconId)).GetWrapOrEmpty();
            draw.AddImageRounded(wrap.Handle, pos + Vector2.One, max - Vector2.One, Vector2.Zero, Vector2.One, 0xFFFFFFFF, round - 1, IconCorners);
        }

        Bite.Stroke(draw, pos, max, round, Theme.U32(Theme.Border));
    }

    // Der Hintergrund kommt nach dem Inhalt in eine tiefere Ebene, weil die Höhe erst dann bekannt ist.
    public static bool Card(string id, Action<float> content, bool selected = false, float padding = 12f)
    {
        var draw = ImGui.GetWindowDrawList();
        var width = ImGui.GetContentRegionAvail().X;
        var start = ImGui.GetCursorScreenPos();
        padding = S(padding);

        draw.ChannelsSplit(2);
        draw.ChannelsSetCurrent(1);

        ImGui.SetCursorScreenPos(start + new Vector2(padding, padding));
        ImGui.BeginGroup();
        ImGui.PushID(id);
        ImGui.PushItemWidth(width - padding * 2);
        content(width - padding * 2);
        ImGui.PopItemWidth();
        ImGui.PopID();
        ImGui.EndGroup();

        var end = new Vector2(start.X + width, ImGui.GetItemRectMax().Y + padding);

        draw.ChannelsSetCurrent(0);
        var hovered = ImGui.IsMouseHoveringRect(start, end);
        var round = S(20f);
        Bite.Fill(draw, start, end, round, Theme.U32(Theme.Card));
        if (selected)
            Bite.Neon(draw, start, end, round);
        else
            Bite.Stroke(draw, start, end, round, Theme.U32(Theme.CardBorder));
        draw.ChannelsMerge();

        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(end - start);

        return hovered && ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !ImGui.IsAnyItemHovered();
    }

    public static float S(float px) => px * ImGuiHelpers.GlobalScale;

    public static void Flow(ref bool first, float width, float rightInset = 0)
    {
        if (first)
        {
            first = false;
            return;
        }

        var right = ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMax().X - rightInset;
        if (ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X + width <= right)
            ImGui.SameLine();
    }

    public static float ChipWidth(string label) => ImGui.CalcTextSize(label).X + S(22);

    public static bool Chip(string id, string label, bool on, string? tooltip = null)
    {
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(ChipWidth(label), ImGui.GetFrameHeight());
        var clicked = ImGui.InvisibleButton($"##chip{id}", size);
        var hovered = ImGui.IsItemHovered();

        ChipAt(ImGui.GetWindowDrawList(), pos, size, label, on, hovered);

        if (tooltip is not null && hovered)
            ImGui.SetTooltip(tooltip);

        return clicked;
    }

    public static void ChipAt(ImDrawListPtr draw, Vector2 pos, Vector2 size, string label, bool on, bool hovered, float alpha = 1f)
    {
        Bite.Frame(draw, pos, pos + size, on, hovered, alpha);
        var color = on || hovered ? Theme.Text : Theme.Muted;
        draw.AddText(new Vector2(pos.X + S(11), pos.Y + (size.Y - ImGui.GetTextLineHeight()) / 2), Theme.U32(color with { W = alpha }), label);
    }

    public static float TagChipWidth(string label, bool withIcon)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var cross = ImGui.CalcTextSize(FontAwesomeIcon.Times.ToIconString()).X;
        ImGui.PopFont();
        var icon = withIcon ? ImGui.GetFrameHeight() - S(4) + S(6) : 0;
        return S(10) + icon + ImGui.CalcTextSize(label).X + S(8) + cross + S(10);
    }

    public static bool TagChip(string id, string label, Vector4? textColor = null, uint gameIcon = 0, string? tooltip = null)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var height = ImGui.GetFrameHeight();
        var size = new Vector2(TagChipWidth(label, gameIcon != 0), height);
        var round = Bite.Radius(height);

        Bite.Fill(draw, pos, pos + size, round, Theme.U32(Theme.Selected));
        Bite.Neon(draw, pos, pos + size, round);

        var x = pos.X + S(10);
        if (gameIcon != 0)
        {
            var iconSize = height - S(4);
            GameIconAt(new Vector2(x - S(6), pos.Y + S(2)), gameIcon, iconSize);
            x += iconSize;
        }

        var textY = pos.Y + (height - ImGui.GetTextLineHeight()) / 2;
        draw.AddText(new Vector2(x, textY), Theme.U32(textColor ?? Theme.Text), label);

        ImGui.PushFont(UiBuilder.IconFont);
        var crossText = FontAwesomeIcon.Times.ToIconString();
        var crossSize = ImGui.CalcTextSize(crossText);
        ImGui.PopFont();

        var crossPos = new Vector2(pos.X + size.X - S(10) - crossSize.X, pos.Y + (height - crossSize.Y) / 2);
        ImGui.SetCursorScreenPos(new Vector2(pos.X, pos.Y));
        ImGui.InvisibleButton($"##tagbody{id}", new Vector2(size.X - crossSize.X - S(14), height));
        if (tooltip is not null && ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);

        ImGui.SameLine(0, 0);
        var removed = ImGui.InvisibleButton($"##tagx{id}", new Vector2(crossSize.X + S(14), height));
        var crossHovered = ImGui.IsItemHovered();

        ImGui.PushFont(UiBuilder.IconFont);
        draw.AddText(crossPos, Theme.U32(crossHovered ? Theme.Danger : Theme.Muted), crossText);
        ImGui.PopFont();

        if (crossHovered)
            ImGui.SetTooltip(Loc.T("Remove", "Entfernen"));

        return removed;
    }

    public static void HelpIcon(string tooltip)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        ImGui.TextColored(Theme.Muted, FontAwesomeIcon.QuestionCircle.ToIconString());
        ImGui.PopFont();
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(tooltip);
    }

    public static bool ShiftButton(string id, FontAwesomeIcon icon, LocText what)
    {
        var shift = ImGui.GetIO().KeyShift;

        ImGui.PushFont(UiBuilder.IconFont);
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0, 0, 0, 0));
        ImGui.PushStyleColor(ImGuiCol.Text, shift ? Theme.Danger : Theme.Muted);
        var clicked = ImGui.Button($"{icon.ToIconString()}##{id}");
        ImGui.PopStyleColor(2);
        ImGui.PopFont();

        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(shift
                ? Loc.T($"Click to {what.En}.", $"Klicken, um {what.De}.")
                : Loc.T($"Hold Shift to {what.En}.", $"Shift halten, um {what.De}."));

        return clicked && shift;
    }

    public static float IconButtonWidth(FontAwesomeIcon icon)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var width = ImGui.CalcTextSize(icon.ToIconString()).X;
        ImGui.PopFont();
        return width + ImGui.GetStyle().FramePadding.X * 2;
    }
}
