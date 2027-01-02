using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using EnCounter.Core;

namespace EnCounter.Ui;

public sealed record AboutCommand(string Input, LocText Effect);

public sealed record AboutLink(LocText Label, FontAwesomeIcon Icon, string Url);

public sealed record AboutContact(LocText Title, LocText Purpose, string Repository, string Template, string Mail);

public sealed record AboutInfo(
    string Name,
    string Version,
    LocText Description,
    IReadOnlyList<AboutCommand> Commands,
    string License,
    string Copyright,
    IReadOnlyList<AboutLink> Links,
    IReadOnlyList<AboutContact> Contacts,
    AboutLink SupportLink,
    LocText SupportNote);

public static class AboutView
{
    public static void Draw(AboutInfo info, Action openWelcome, Action openChangelog)
    {
        Widgets.SectionHeader(Loc.T("About", "Info"));
        Widgets.Card("about", width =>
        {
            ImGui.TextColored(Theme.Accent, info.Name);
            ImGui.SameLine();
            ImGui.TextColored(Theme.Muted, info.Version);

            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
            ImGui.TextUnformatted(info.Description.ToString());
            ImGui.PopTextWrapPos();

            ImGui.Spacing();
            if (ActionButton("welcome", Loc.T("Welcome", "Willkommen"), FontAwesomeIcon.HandSparkles, null))
                openWelcome();
            ImGui.SameLine();
            if (ActionButton("changelog", "Changelog", FontAwesomeIcon.ListUl, null))
                openChangelog();
        });

        ImGui.Dummy(new Vector2(0, 4));
        Widgets.SectionHeader(Loc.T("Commands", "Befehle"));
        Widgets.Card("commands", _ =>
        {
            var column = info.Commands.Count == 0 ? 0f : info.Commands.Max(c => ImGui.CalcTextSize(c.Input).X) + 20;
            foreach (var command in info.Commands)
                CommandRow(command, column);
        });

        ImGui.Dummy(new Vector2(0, 4));
        Widgets.SectionHeader(Loc.T("Contact", "Kontakt"), Loc.T(
            "GitHub reports are public and need an account. Write an email for anything private.",
            "Meldungen auf GitHub sind öffentlich und brauchen ein Konto. Für Privates schreib eine Mail."));
        foreach (var contact in info.Contacts)
            Widgets.Card(contact.Template, _ => ContactRow(info, contact));

        ImGui.Dummy(new Vector2(0, 4));
        Widgets.SectionHeader(Loc.T("Support Lewdelle", "Lewdelle unterstützen"));
        Widgets.Card("support", width =>
        {
            var label = info.SupportLink.Label.ToString();
            var icon = info.SupportLink.Icon;
            var note = info.SupportNote.ToString();
            var buttonWidth = Widgets.PrimaryButtonWidth(label, icon);
            var left = ImGui.GetCursorPosX();
            var noteWidth = width - buttonWidth - ImGui.GetStyle().ItemSpacing.X;
            var sideBySide = noteWidth > 0
                && ImGui.CalcTextSize(note, false, noteWidth).Y <= ImGui.GetTextLineHeight() * 2;

            if (sideBySide)
                ImGui.AlignTextToFramePadding();
            ImGui.PushTextWrapPos(left + (sideBySide ? noteWidth : width));
            ImGui.TextColored(Theme.Muted, note);
            ImGui.PopTextWrapPos();

            if (sideBySide)
                ImGui.SameLine();
            ImGui.SetCursorPosX(left + Math.Max(0, width - buttonWidth));
            if (Widgets.PrimaryButton(label, icon))
                Dalamud.Utility.Util.OpenLink(info.SupportLink.Url);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(info.SupportLink.Url);
        });

        ImGui.Dummy(new Vector2(0, 4));
        Widgets.SectionHeader(Loc.T("License", "Lizenz"));
        Widgets.Card("license", _ =>
        {
            ImGui.TextColored(Theme.Muted, info.Copyright);
            ImGui.TextColored(Theme.Muted, Loc.T($"Licensed under GNU {info.License}, without any warranty.", $"Lizenziert unter GNU {info.License}, ohne jede Gewährleistung."));

            if (info.Links.Count == 0)
                return;

            ImGui.Spacing();
            for (var i = 0; i < info.Links.Count; i++)
            {
                if (i > 0)
                    ImGui.SameLine();

                if (ActionButton($"link{i}", info.Links[i].Label.ToString(), info.Links[i].Icon, info.Links[i].Url))
                    Dalamud.Utility.Util.OpenLink(info.Links[i].Url);
            }
        });
    }

    private static void ContactRow(AboutInfo info, AboutContact contact)
    {
        ImGui.TextColored(Theme.Accent, contact.Title.ToString());
        ImGui.TextUnformatted(contact.Purpose.ToString());
        ImGui.TextColored(Theme.Muted, contact.Mail);

        var form = Loc.T("GitHub form", "GitHub-Formular");
        var mail = Loc.T("Email", "E-Mail");
        var copy = Loc.T("Copy address", "Adresse kopieren");
        var first = true;

        Widgets.Flow(ref first, ActionButtonWidth(form, FontAwesomeIcon.ExternalLinkAlt), 12f);
        if (ActionButton($"{contact.Template}form", form, FontAwesomeIcon.ExternalLinkAlt, null))
            Dalamud.Utility.Util.OpenLink(ContactLinks.Form(contact.Repository, contact.Template, info.Version));

        Widgets.Flow(ref first, ActionButtonWidth(mail, FontAwesomeIcon.Envelope), 12f);
        if (ActionButton($"{contact.Template}mail", mail, FontAwesomeIcon.Envelope, null))
            Dalamud.Utility.Util.OpenLink(ContactLinks.Mail(contact.Mail, $"{info.Name} {info.Version}: {contact.Title}"));

        Widgets.Flow(ref first, ActionButtonWidth(copy, FontAwesomeIcon.Copy), 12f);
        if (ActionButton($"{contact.Template}copy", copy, FontAwesomeIcon.Copy, null))
            ImGui.SetClipboardText(contact.Mail);
    }

    private static float ActionButtonWidth(string label, FontAwesomeIcon icon) => Widgets.PrimaryButtonWidth(label, icon);

    private static void CommandRow(AboutCommand command, float column)
    {
        var start = ImGui.GetCursorScreenPos();
        ImGui.TextColored(Theme.Text, command.Input);
        var next = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(new Vector2(start.X + column, start.Y));
        ImGui.TextColored(Theme.Muted, command.Effect.ToString());
        ImGui.SetCursorScreenPos(next);
    }

    private static bool ActionButton(string id, string label, FontAwesomeIcon icon, string? tooltip)
    {
        var draw = ImGui.GetWindowDrawList();
        var pos = ImGui.GetCursorScreenPos();
        var iconText = icon.ToIconString();

        ImGui.PushFont(UiBuilder.IconFont);
        var iconSize = ImGui.CalcTextSize(iconText);
        ImGui.PopFont();

        var textSize = ImGui.CalcTextSize(label);
        var size = new Vector2(iconSize.X + textSize.X + 30, ImGui.GetFrameHeight());

        var clicked = ImGui.InvisibleButton($"##{id}", size);
        var hovered = ImGui.IsItemHovered();
        if (hovered && tooltip is not null)
            ImGui.SetTooltip(tooltip);

        Bite.Frame(draw, pos, pos + size, false, hovered, flip: true);

        ImGui.PushFont(UiBuilder.IconFont);
        draw.AddText(new Vector2(pos.X + 12, pos.Y + (size.Y - iconSize.Y) / 2), Theme.U32(Theme.Accent), iconText);
        ImGui.PopFont();
        draw.AddText(new Vector2(pos.X + 18 + iconSize.X, pos.Y + (size.Y - textSize.Y) / 2), Theme.U32(hovered ? Theme.Text : Theme.Muted), label);

        return clicked;
    }
}
