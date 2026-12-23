namespace EnCounter.Core;

public enum RulePreset { Hug, Pet, Dote, Chat, Empty }

public static class RulePresets
{
    public static readonly IReadOnlyList<RulePreset> All = [RulePreset.Hug, RulePreset.Pet, RulePreset.Dote, RulePreset.Chat, RulePreset.Empty];

    public static readonly IReadOnlyList<RulePreset> Starting = [RulePreset.Hug, RulePreset.Dote, RulePreset.Pet, RulePreset.Chat];

    // 105 ist /pet, 112 /hug, 113 /embrace, 146 /dote.
    public static IReadOnlyList<uint> EmoteIds(RulePreset preset) => preset switch
    {
        RulePreset.Hug => [112, 113],
        RulePreset.Pet => [105],
        RulePreset.Dote => [146],
        _ => [],
    };

    public static Rule Create(RulePreset preset, bool german)
    {
        var rule = preset switch
        {
            RulePreset.Hug => Emote(german ? "Umarmen" : "Hug", EmoteIds(preset), german ? "umarmt" : "hugged", german),
            RulePreset.Pet => Emote(german ? "Streicheln" : "Pet", EmoteIds(preset), german ? "streichelt" : "petted", german),
            RulePreset.Dote => Emote(german ? "Kussregen" : "Dote", EmoteIds(preset), german ? "verehrt" : "doted", german),
            RulePreset.Chat => Love(german),
            _ => new Rule
            {
                Name = german ? "Neue Regel" : "New rule",
                PersonalTemplate = "[Name]: [Count]x",
                GeneralTemplate = "[Count]x",
            },
        };

        rule.EnsureId();
        return rule;
    }

    public static Rule ForEmote(uint emoteId, string emoteName, bool german)
    {
        foreach (var preset in All)
        {
            if (EmoteIds(preset).FirstOrDefault() != emoteId || emoteId == 0)
                continue;

            var fromPreset = Create(preset, german);
            fromPreset.Name = emoteName;
            return fromPreset;
        }

        var withName = $"[Name]: {emoteName} [Count]x";
        var withoutName = $"{emoteName} [Count]x";

        var rule = new Rule
        {
            Name = emoteName,
            Channels = [ChatChannel.StandardEmote, ChatChannel.CustomEmote],
            EmoteIds = [emoteId],
            PersonalTemplate = TitleTemplate.FreeTextLength(withName) <= TitleTemplate.MaxPersonalFreeText
                ? withName
                : "[Name]: [Count]x",
            GeneralTemplate = TitleTemplate.FreeTextLength(withoutName) <= TitleTemplate.MaxTitleLength - TitleTemplate.MaxDigits
                ? withoutName
                : "[Count]x",
        };

        rule.EnsureId();
        return rule;
    }

    private static Rule Emote(string name, IReadOnlyList<uint> emoteIds, string verb, bool german) => new()
    {
        Name = name,
        Channels = [ChatChannel.StandardEmote, ChatChannel.CustomEmote],
        EmoteIds = [.. emoteIds],
        PersonalTemplate = german ? $"[Name] {verb} [Count]x" : $"[Name] {verb} me [Count]x",
        GeneralTemplate = $"{verb} [Count]x",
        GivenPersonalTemplate = $"{verb} [Name] [Count]x",
        GivenGeneralTemplate = german ? $"{verb} andere [Count]x" : $"{verb} others [Count]x",
    };

    private static Rule Love(bool german) => new()
    {
        Name = german ? "Liebe" : "Love",
        Channels =
        [
            ChatChannel.Say, ChatChannel.Yell, ChatChannel.Shout,
            ChatChannel.TellIncoming, ChatChannel.Party, ChatChannel.CrossParty,
            ChatChannel.FreeCompany,
        ],
        TriggerTexts = german ? ["liebe dich", "hab dich lieb", "<3"] : ["love you", "<3"],
        RequiresOwnName = true,
        PersonalTemplate = german ? "[Name] liebt mich [Count]x" : "[Name] loves me [Count]x",
        GeneralTemplate = german ? "[Count]x geliebt" : "got love [Count]x",
    };
}
