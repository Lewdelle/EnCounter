using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class RulePresetsTests
{
    public static TheoryData<RulePreset, bool> Cases()
    {
        var data = new TheoryData<RulePreset, bool>();
        foreach (var preset in RulePresets.All)
        {
            data.Add(preset, true);
            data.Add(preset, false);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Titles_fit_every_first_name(RulePreset preset, bool german)
    {
        var rule = RulePresets.Create(preset, german);
        rule.Direction = CountDirection.Both;

        foreach (var outgoing in new[] { false, true })
        {
            var (withName, withoutName) = TitleTemplate.VorlagenFuer(rule, outgoing);
            Assert.InRange(TitleTemplate.MaxNameLengthFor(withName), TitleTemplate.MinFirstName, 15);
            Assert.InRange(TitleTemplate.FreeTextLength(withoutName), 1, TitleTemplate.MaxTitleLength - 4);
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Only_the_empty_rule_starts_with_a_finding(RulePreset preset, bool german)
    {
        var findings = RuleHealth.Check(RulePresets.Create(preset, german));

        Assert.Equal(preset == RulePreset.Empty, findings.Count > 0);
    }

    [Theory]
    [InlineData(RulePreset.Hug)]
    [InlineData(RulePreset.Pet)]
    [InlineData(RulePreset.Dote)]
    public void Emote_presets_have_their_own_title_for_each_direction(RulePreset preset)
    {
        var rule = RulePresets.Create(preset, german: false);
        rule.Direction = CountDirection.Both;

        Assert.NotEqual(TitleTemplate.Preview(rule), TitleTemplate.Preview(rule, outgoing: true));
    }

    [Theory]
    [InlineData(RulePreset.Hug, new uint[] { 112, 113 })]
    [InlineData(RulePreset.Pet, new uint[] { 105 })]
    [InlineData(RulePreset.Dote, new uint[] { 146 })]
    [InlineData(RulePreset.Chat, new uint[0])]
    [InlineData(RulePreset.Empty, new uint[0])]
    public void Presets_keep_their_emote_numbers(RulePreset preset, uint[] expected)
    {
        Assert.Equal(expected, RulePresets.EmoteIds(preset));

        foreach (var german in new[] { true, false })
            Assert.Equal(expected, RulePresets.Create(preset, german).EmoteIds);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Presets_keep_their_channels(RulePreset preset, bool german)
    {
        ChatChannel[] expected = preset switch
        {
            RulePreset.Hug or RulePreset.Pet or RulePreset.Dote => [ChatChannel.StandardEmote, ChatChannel.CustomEmote],
            RulePreset.Chat =>
            [
                ChatChannel.Say, ChatChannel.Yell, ChatChannel.Shout,
                ChatChannel.TellIncoming, ChatChannel.Party, ChatChannel.CrossParty,
                ChatChannel.FreeCompany,
            ],
            _ => [],
        };

        Assert.Equal(expected, RulePresets.Create(preset, german).Channels);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Presets_keep_their_trigger_words(RulePreset preset, bool german)
    {
        string[] expected = preset != RulePreset.Chat ? []
            : german ? ["liebe dich", "hab dich lieb", "<3"]
            : ["love you", "<3"];

        var rule = RulePresets.Create(preset, german);

        Assert.Equal(expected, rule.TriggerTexts);
        Assert.Equal(preset == RulePreset.Chat, rule.RequiresOwnName);
    }

    [Theory]
    [InlineData(RulePreset.Hug, "Umarmen", "Hug")]
    [InlineData(RulePreset.Pet, "Streicheln", "Pet")]
    [InlineData(RulePreset.Dote, "Kussregen", "Dote")]
    public void Emote_presets_are_named_like_the_emotes(RulePreset preset, string german, string english)
    {
        Assert.Equal(german, RulePresets.Create(preset, german: true).Name);
        Assert.Equal(english, RulePresets.Create(preset, german: false).Name);
    }

    [Fact]
    public void Starting_rules_keep_their_order() =>
        Assert.Equal([RulePreset.Hug, RulePreset.Dote, RulePreset.Pet, RulePreset.Chat], RulePresets.Starting);

    [Fact]
    public void Each_rule_gets_its_own_id() =>
        Assert.NotEqual(RulePresets.Create(RulePreset.Hug, true).Id, RulePresets.Create(RulePreset.Hug, true).Id);
}
