using EnCounter.Core;
using Newtonsoft.Json;
using Xunit;

namespace EnCounter.Core.Tests;

public class ReactionEdgeTests
{
    private static readonly DateTime Start = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    private static Rule Reacting()
    {
        var rule = new Rule { Channels = [ChatChannel.StandardEmote], ReactionEnabled = true };
        rule.EnsureId();
        return rule;
    }

    private static IncomingEvent Emote(uint world) =>
        new("Mika Sommer", world, ChatChannel.StandardEmote, TargetedAtMe: true, FromSelf: false, Text: "", EmoteId: 112);

    [Fact]
    public void Stored_rule_without_reaction_fields_loads_switched_off()
    {
        var rule = JsonConvert.DeserializeObject<Rule>("{\"Name\":\"alt\",\"EmoteIds\":[112]}")!;

        Assert.False(rule.ReactionEnabled);
        Assert.Empty(rule.ReactionEmoteIds);
        Assert.Equal(ReactionTarget.Person, rule.ReactionTarget);
        Assert.Equal(ReactionScheduler.DefaultCooldownSeconds, rule.ReactionCooldownSeconds);
    }

    [Fact]
    public void Reaction_settings_survive_saving()
    {
        var rule = Reacting();
        rule.ReactionKind = ReactionEmote.Custom;
        rule.ReactionEmoteIds = [105, 146];
        rule.ReactionTarget = ReactionTarget.None;

        var loaded = JsonConvert.DeserializeObject<Rule>(JsonConvert.SerializeObject(rule))!;

        Assert.Equal([105u, 146u], loaded.ReactionEmoteIds);
        Assert.Equal(ReactionEmote.Custom, loaded.ReactionKind);
        Assert.Equal(ReactionTarget.None, loaded.ReactionTarget);
    }

    [Fact]
    public void Same_name_on_another_world_is_another_person()
    {
        var s = new ReactionScheduler();
        s.Plan([Reacting()], Emote(1), 7, Start, new Random(1));
        s.TakeDue(Start.AddSeconds(2));

        Assert.NotNull(s.Plan([Reacting()], Emote(2), 8, Start.AddSeconds(5), new Random(1)));
    }

    [Fact]
    public void Late_tick_hands_out_the_waiting_reaction_and_frees_the_slot()
    {
        var s = new ReactionScheduler();
        s.Plan([Reacting()], Emote(1), 7, Start, new Random(1));

        Assert.NotNull(s.TakeDue(Start.AddMinutes(10)));
        Assert.False(s.IsWaiting);
    }

    [Fact]
    public void Newer_expectation_replaces_the_older_one()
    {
        var echo = new EchoGuard();
        echo.Expect(112, Start);
        echo.Expect(105, Start.AddSeconds(5));

        Assert.False(echo.Consume(112, Start.AddSeconds(5)));
        Assert.True(echo.Consume(105, Start.AddSeconds(5)));
    }

    [Fact]
    public void Emote_zero_from_the_search_never_becomes_a_preset()
    {
        var rule = RulePresets.ForEmote(0, "Nichts", german: true);

        Assert.Equal("Nichts", rule.Name);
        Assert.Equal([0u], rule.EmoteIds);
    }
}
