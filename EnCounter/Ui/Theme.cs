using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EnCounter.Ui;

public static class Theme
{
    public static readonly Vector4 Background = Hex(0x120F1A);
    public static readonly Vector4 Header = Hex(0x0E0B14);
    public static readonly Vector4 Card = Hex(0x181422);
    public static readonly Vector4 CardBorder = Hex(0x383047);
    public static readonly Vector4 Border = Hex(0x5A5070);
    public static readonly Vector4 Raised = Hex(0x262033);
    public static readonly Vector4 Selected = Hex(0x3B3150);
    public static readonly Vector4 Input = Hex(0x08060D);
    public static readonly Vector4 Accent = Hex(0xFF5FAE);
    public static readonly Vector4 Cyan = Hex(0x5FE6F2);
    public static readonly Vector4 Violet = Hex(0xB9A0FF);
    public static readonly Vector4 OnAccent = Hex(0x170712);
    public static readonly Vector4 Text = Hex(0xF8F4FB);
    public static readonly Vector4 Muted = Hex(0xCBC2DA);
    public static readonly Vector4 Success = Hex(0x7FE0A8);
    public static readonly Vector4 Warning = Hex(0xF0BC5E);
    public static readonly Vector4 Danger = Hex(0xFF9098);
    public static readonly Vector4 Outline = Hex(0x8E82A8);

    private static readonly Vector4 Clear = new(0, 0, 0, 0);

    private static readonly (ImGuiCol Slot, Vector4 Color)[] Colors =
    [
        (ImGuiCol.WindowBg, Background),
        (ImGuiCol.ChildBg, Clear),
        (ImGuiCol.PopupBg, Card),
        (ImGuiCol.Border, CardBorder),
        (ImGuiCol.TitleBg, Header),
        (ImGuiCol.TitleBgActive, Header),
        (ImGuiCol.TitleBgCollapsed, Header),
        (ImGuiCol.Text, Text),
        (ImGuiCol.TextDisabled, Muted),
        (ImGuiCol.FrameBg, Raised),
        (ImGuiCol.FrameBgHovered, Hex(0x3B3150)),
        (ImGuiCol.FrameBgActive, Hex(0x3B3150)),
        (ImGuiCol.Button, Raised),
        (ImGuiCol.ButtonHovered, Hex(0x3B3150)),
        (ImGuiCol.ButtonActive, Hex(0x3B3150)),
        (ImGuiCol.Header, Raised),
        (ImGuiCol.HeaderHovered, Hex(0x3B3150)),
        (ImGuiCol.HeaderActive, Hex(0x3B3150)),
        (ImGuiCol.CheckMark, Accent),
        (ImGuiCol.SliderGrab, Accent),
        (ImGuiCol.SliderGrabActive, Accent),
        (ImGuiCol.Separator, CardBorder),
        (ImGuiCol.ScrollbarBg, Clear),
        (ImGuiCol.ScrollbarGrab, Border),
        (ImGuiCol.ScrollbarGrabHovered, Outline),
        (ImGuiCol.ScrollbarGrabActive, Accent),
        (ImGuiCol.TableHeaderBg, Header),
        (ImGuiCol.TableBorderStrong, CardBorder),
        (ImGuiCol.TableBorderLight, CardBorder),
        (ImGuiCol.TableRowBg, Clear),
        (ImGuiCol.Tab, Raised),
        (ImGuiCol.TabHovered, Hex(0x3B3150)),
        (ImGuiCol.TabActive, Hex(0x3B3150)),
        (ImGuiCol.TabUnfocused, Raised),
        (ImGuiCol.TabUnfocusedActive, Hex(0x3B3150)),
        (ImGuiCol.ResizeGrip, Border),
        (ImGuiCol.ResizeGripHovered, Outline),
        (ImGuiCol.ResizeGripActive, Accent),
        (ImGuiCol.TableRowBgAlt, Hex(0x181422)),
        (ImGuiCol.TextSelectedBg, Hex(0x5A5070)),
    ];

    // Eingeklappt zeichnet nur ImGui die Leiste, deshalb bleibt sie dann deckend.
    public static Scope PushWindow(bool collapsed = false)
    {
        if (collapsed)
            return new Scope(0, 0);

        ImGui.PushStyleColor(ImGuiCol.WindowBg, Clear);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Clear);
        ImGui.PushStyleColor(ImGuiCol.TitleBg, Clear);
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, Clear);
        ImGui.PushStyleColor(ImGuiCol.Border, Clear);
        return new Scope(5, 0);
    }

    // Legt Farben obenauf statt die Fensterfarben zurückzunehmen, weil Dalamud dazwischen eigene ablegt.
    public static Scope PushContent()
    {
        ImGui.PushStyleColor(ImGuiCol.PopupBg, Card);
        ImGui.PushStyleColor(ImGuiCol.Border, Border);
        return new Scope(2, 0);
    }

    public static Scope Push()
    {
        foreach (var (slot, color) in Colors)
            ImGui.PushStyleColor(slot, color);

        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, 2f);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, 2f);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(Widgets.S(9), Widgets.S(5)));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(Widgets.S(8), Widgets.S(6)));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Widgets.S(16), Widgets.S(14)));
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, 1f);

        return new Scope(Colors.Length, 12);
    }

    // Ohne Aufruf in die native Bibliothek, weil das hunderte Male je Frame läuft.
    public static uint U32(Vector4 color) => Pack(color.X, color.Y, color.Z, color.W);

    public static uint Pack(float r, float g, float b, float a) =>
        (Channel(a) << 24) | (Channel(b) << 16) | (Channel(g) << 8) | Channel(r);

    private static uint Channel(float value) => (uint)(Math.Clamp(value, 0f, 1f) * 255f + 0.5f);

    public static Vector4 Hex(uint rgb, float alpha = 1f) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

    public readonly struct Scope(int colors, int vars) : IDisposable
    {
        public void Dispose()
        {
            ImGui.PopStyleVar(vars);
            ImGui.PopStyleColor(colors);
        }
    }
}
