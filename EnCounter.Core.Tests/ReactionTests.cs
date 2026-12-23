using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class ReactionTests
{
    private static readonly DateTime Start = new(2026, 12, 23, 12, 0, 0, DateTimeKind.Utc);

    private sealed class Lowest : Random
    {
        public override int Next(int maxValue) => 0;
        public override int Next(int minValue, int maxValue) => minValue;
    }

    private sealed class Highest : Random
    {
        public override int Next(int maxValue) => maxValue - 1;
        public override int Next(int minValue, int maxValue) => maxValue - 1;
    }

    private static Rule Reacting(int cooldown = 60)
    {
        var rule = new Rule
        {
            Channels = [ChatChannel.StandardEmote],
            ReactionEnabled = true,
            ReactionCooldownSeconds = cooldown,
        };
        rule.EnsureId();
        return rule;
    }

    private static IncomingEvent Emote(string name = "Mika Sommer", uint emote = 112) =>
        new(name, 1, ChatChannel.StandardEmote, TargetedAtMe: true, FromSelf: false, Text: "", EmoteId: emote);

    private static PendingReaction? Plan(ReactionScheduler s, Rule rule, IncomingEvent e, double second) =>
        s.Plan([rule], e, 7, Start.AddSeconds(second), new Lowest());

    private static void Take(ReactionScheduler s, double second) => s.TakeDue(Start.AddSeconds(second));

    [Fact]
    public void Plans_the_same_emote_at_the_person_by_default()
    {
        var rule = Reacting();
        var planned = Plan(new ReactionScheduler(), rule, Emote(), 0);

        Assert.NotNull(planned);
        Assert.Equal(rule.Id, planned.RuleId);
        Assert.Equal(112u, planned.EmoteId);
        Assert.Equal(7u, planned.EntityId);
        Assert.Equal("Mika Sommer", planned.Name);
        Assert.Equal(ReactionTarget.Person, planned.Target);
    }

    [Fact]
    public void Delay_is_between_one_and_two_seconds()
    {
        var early = new ReactionScheduler().Plan([Reacting()], Emote(), 7, Start, new Lowest());
        var late = new ReactionScheduler().Plan([Reacting()], Emote(), 7, Start, new Highest());

        Assert.Equal(Start.AddSeconds(1), early!.Due);
        Assert.Equal(Start.AddSeconds(2), late!.Due);
    }

    [Fact]
    public void Due_reaction_is_handed_out_once_and_not_early()
    {
        var s = new ReactionScheduler();
        Plan(s, Reacting(), Emote(), 0);

        Assert.Null(s.TakeDue(Start.AddSeconds(0.9)));
        Assert.True(s.IsWaiting);
        Assert.NotNull(s.TakeDue(Start.AddSeconds(1)));
        Assert.Null(s.TakeDue(Start.AddSeconds(1)));
    }

    [Fact]
    public void Custom_choice_picks_from_the_list()
    {
        var rule = Reacting();
        rule.ReactionKind = ReactionEmote.Custom;
        rule.ReactionEmoteIds = [105, 146];
        rule.ReactionTarget = ReactionTarget.None;

        var first = new ReactionScheduler().Plan([rule], Emote(), 7, Start, new Lowest());
        var last = new ReactionScheduler().Plan([rule], Emote(), 7, Start, new Highest());

        Assert.Equal(105u, first!.EmoteId);
        Assert.Equal(146u, last!.EmoteId);
        Assert.Equal(ReactionTarget.None, last.Target);
    }

    [Fact]
    public void Empty_custom_choice_plans_nothing_and_starts_no_pause()
    {
        var rule = Reacting();
        rule.ReactionKind = ReactionEmote.Custom;
        var s = new ReactionScheduler();

        Assert.Null(Plan(s, rule, Emote(), 0));

        rule.ReactionEmoteIds.Add(105);
        Assert.NotNull(Plan(s, rule, Emote(), 0));
    }

    [Theory]
    [InlineData(true, false, true, ChatChannel.StandardEmote)]
    [InlineData(false, true, true, ChatChannel.StandardEmote)]
    [InlineData(false, false, false, ChatChannel.StandardEmote)]
    [InlineData(false, false, true, ChatChannel.Say)]
    public void Only_received_emotes_trigger(bool outgoing, bool fromSelf, bool atMe, ChatChannel channel)
    {
        var e = Emote() with { Outgoing = outgoing, FromSelf = fromSelf, TargetedAtMe = atMe, Channel = channel };

        Assert.Null(Plan(new ReactionScheduler(), Reacting(), e, 0));
    }

    [Fact]
    public void Rule_without_reaction_does_nothing()
    {
        var rule = Reacting();
        rule.ReactionEnabled = false;

        Assert.Null(Plan(new ReactionScheduler(), rule, Emote(), 0));
    }

    [Fact]
    public void No_matching_rule_plans_nothing() =>
        Assert.Null(new ReactionScheduler().Plan([], Emote(), 7, Start, new Lowest()));

    [Fact]
    public void Most_specific_reacting_rule_wins()
    {
        var general = Reacting();
        var specific = Reacting();
        specific.OnlyFrom = ["Mika Sommer@Shiva"];
        var silent = Reacting();
        silent.OnlyFrom = ["Mika Sommer@Shiva"];
        silent.EmoteIds = [112];
        silent.ReactionEnabled = false;

        Assert.Same(specific, ReactionScheduler.Pick([general, silent, specific]));
    }

    [Theory]
    [InlineData(59.9, false)]
    [InlineData(60, true)]
    public void Person_is_paused_for_the_set_time_across_rules(double second, bool expected)
    {
        var s = new ReactionScheduler();
        Plan(s, Reacting(60), Emote(), 0);
        Take(s, 2);

        Assert.Equal(expected, Plan(s, Reacting(10), Emote(), second) is not null);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(5000, 600)]
    public void Pause_is_kept_in_range(int set, int effective)
    {
        var s = new ReactionScheduler();
        Plan(s, Reacting(set), Emote(), 0);
        Take(s, 2);

        Assert.Null(Plan(s, Reacting(set), Emote(), effective - 0.1));
        Assert.NotNull(Plan(s, Reacting(set), Emote(), effective));
    }

    [Theory]
    [InlineData(4.9, false)]
    [InlineData(5, true)]
    public void Five_seconds_lie_between_any_two_reactions(double second, bool expected)
    {
        var s = new ReactionScheduler();
        Plan(s, Reacting(), Emote(), 0);
        Take(s, 2);

        Assert.Equal(expected, Plan(s, Reacting(), Emote("Nova Lind"), second) is not null);
    }

    [Fact]
    public void Only_one_reaction_waits_and_the_dropped_person_is_not_paused()
    {
        var s = new ReactionScheduler();
        Plan(s, Reacting(), Emote(), 0);

        Assert.Null(Plan(s, Reacting(), Emote("Nova Lind"), 6));
        Take(s, 6);
        Assert.NotNull(Plan(s, Reacting(), Emote("Nova Lind"), 6));
    }

    [Theory]
    [InlineData(10)]
    [InlineData(600)]
    public void Two_players_with_the_plugin_do_not_answer_each_other_forever(int cooldown)
    {
        var sides = new[] { new ReactionScheduler(), new ReactionScheduler() };
        var names = new[] { "Mika Sommer", "Nova Lind" };
        var sent = 0;

        // Mika grüßt von Hand, ab da antworten nur noch die Plugins.
        Plan(sides[1], Reacting(cooldown), Emote(names[0]), 0);

        for (var tick = 0; tick <= 6000; tick++)
        {
            var now = Start.AddMilliseconds(tick * 100);
            for (var i = 0; i < 2; i++)
            {
                if (sides[i].TakeDue(now) is null)
                    continue;

                sent++;
                sides[1 - i].Plan([Reacting(cooldown)], Emote(names[i]), 7, now, new Highest());
            }
        }

        Assert.Equal(2, sent);
    }

    [Fact]
    public void Echo_is_consumed_once()
    {
        var echo = new EchoGuard();
        echo.Expect(112, Start);

        Assert.True(echo.Consume(112, Start.AddSeconds(0.3)));
        Assert.False(echo.Consume(112, Start.AddSeconds(0.4)));
    }

    [Fact]
    public void Echo_ignores_other_emotes_and_keeps_waiting()
    {
        var echo = new EchoGuard();
        echo.Expect(112, Start);

        Assert.False(echo.Consume(105, Start));
        Assert.True(echo.Consume(112, Start));
    }

    [Fact]
    public void Echo_expires()
    {
        var echo = new EchoGuard();
        echo.Expect(112, Start);

        Assert.False(echo.Consume(112, Start + EchoGuard.Window + TimeSpan.FromMilliseconds(1)));
    }

    [Fact]
    public void Nothing_is_consumed_without_a_reaction() =>
        Assert.False(new EchoGuard().Consume(0, Start));

    [Fact]
    public void Old_rules_start_with_the_reaction_off()
    {
        var rule = new Rule();

        Assert.False(rule.ReactionEnabled);
        Assert.Equal(ReactionEmote.Same, rule.ReactionKind);
        Assert.Empty(rule.ReactionEmoteIds);
        Assert.Equal(ReactionTarget.Person, rule.ReactionTarget);
        Assert.Equal(60, rule.ReactionCooldownSeconds);
    }

    [Theory]
    [InlineData(ReactionEmote.Custom, CountDirection.Received, true)]
    [InlineData(ReactionEmote.Custom, CountDirection.Given, false)]
    [InlineData(ReactionEmote.Same, CountDirection.Received, false)]
    public void Health_warns_about_an_empty_choice(ReactionEmote kind, CountDirection direction, bool expected)
    {
        var rule = Reacting();
        rule.ReactionKind = kind;
        rule.Direction = direction;

        var findings = RuleHealth.Check(rule);

        Assert.Equal(expected, findings.Any(f => f.Severity == HealthSeverity.Warnung && f.Message.StartsWith("Reaction")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Emote_rule_from_the_search_names_the_emote_when_it_fits(bool german)
    {
        var rule = RulePresets.ForEmote(5, "Abklatsch", german);

        Assert.Equal("Abklatsch", rule.Name);
        Assert.Equal([5u], rule.EmoteIds);
        Assert.Equal(CountDirection.Received, rule.Direction);
        Assert.Equal([ChatChannel.StandardEmote, ChatChannel.CustomEmote], rule.Channels);
        Assert.Equal("[Name]: Abklatsch [Count]x", rule.PersonalTemplate);
        Assert.Equal("Abklatsch [Count]x", rule.GeneralTemplate);
        Assert.NotEmpty(rule.Id);
        Assert.Empty(RuleHealth.Check(rule));
    }

    [Theory]
    [InlineData(9, true)]
    [InlineData(10, false)]
    public void Title_with_name_drops_a_long_emote_name(int length, bool named)
    {
        var name = new string('a', length);
        var rule = RulePresets.ForEmote(5, name, german: false);

        Assert.Equal(named ? $"[Name]: {name} [Count]x" : "[Name]: [Count]x", rule.PersonalTemplate);
        Assert.Equal(15, TitleTemplate.MaxNameLengthFor(rule.PersonalTemplate));
    }

    [Theory]
    [InlineData(26, true)]
    [InlineData(27, false)]
    public void Title_without_name_drops_a_too_long_emote_name(int length, bool named)
    {
        var name = new string('a', length);
        var rule = RulePresets.ForEmote(5, name, german: false);

        Assert.Equal(named ? $"{name} [Count]x" : "[Count]x", rule.GeneralTemplate);
        Assert.Empty(RuleHealth.Check(rule));
    }

    [Theory]
    [InlineData(112u, RulePreset.Hug)]
    [InlineData(105u, RulePreset.Pet)]
    [InlineData(146u, RulePreset.Dote)]
    public void First_emote_of_a_preset_gives_that_preset(uint id, RulePreset preset)
    {
        var rule = RulePresets.ForEmote(id, "Spielname", german: true);
        var expected = RulePresets.Create(preset, german: true);

        Assert.Equal("Spielname", rule.Name);
        Assert.Equal(expected.EmoteIds, rule.EmoteIds);
        Assert.Equal(expected.PersonalTemplate, rule.PersonalTemplate);
        Assert.Equal(expected.GivenPersonalTemplate, rule.GivenPersonalTemplate);
    }

    [Fact]
    public void Second_emote_of_a_preset_gives_its_own_rule()
    {
        var rule = RulePresets.ForEmote(113, "Umarmen", german: true);

        Assert.Equal([113u], rule.EmoteIds);
    }

    [Fact]
    public void Dropped_reaction_blocks_the_person_only_for_the_minimum()
    {
        var s = new ReactionScheduler();
        var rule = Reacting(600);
        Plan(s, rule, Emote(), 0);
        var due = s.TakeDue(Start.AddSeconds(2));

        s.Dropped(due!, Start.AddSeconds(2));

        Assert.Null(Plan(s, rule, Emote(), 11));
        Assert.NotNull(Plan(s, rule, Emote(), 12));
    }

    [Fact]
    public void Empty_custom_list_does_not_hide_another_rule()
    {
        var empty = Reacting();
        empty.OnlyFrom = ["Mika Sommer"];
        empty.ReactionKind = ReactionEmote.Custom;
        var other = Reacting();

        var planned = new ReactionScheduler().Plan([empty, other], Emote(), 7, Start, new Lowest());

        Assert.Equal(other.Id, planned?.RuleId);
    }
}
