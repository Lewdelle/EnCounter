using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class EmoteTextConditionTests
{
    private static Rule LoveEmote() => new()
    {
        Id = "love", Name = "Love Emote", Enabled = true,
        Channels = [ChatChannel.StandardEmote, ChatChannel.CustomEmote],
        EmoteIds = [274],
        Direction = CountDirection.Both,

        TriggerTexts = ["love you", "<3"],
        RequiresOwnName = true,
    };

    private static IncomingEvent Herzpose(bool outgoing = false) =>
        new("Vivia Hagen", 21, ChatChannel.StandardEmote,
            TargetedAtMe: !outgoing, FromSelf: outgoing, Text: "",
            EmoteId: 274, Outgoing: outgoing, SenderWorld: "Shiva");

    [Fact]
    public void Triggerwoerter_blockieren_ein_Emote_nicht()
    {
        Assert.True(RuleMatcher.Matches(LoveEmote(), Herzpose(), "Mika"));
    }

    [Fact]
    public void Auch_ausgehend_nicht()
    {
        Assert.True(RuleMatcher.Matches(LoveEmote(), Herzpose(outgoing: true), "Mika"));
    }

    [Fact]
    public void Falsches_Emote_zaehlt_weiterhin_nicht()
    {
        var e = Herzpose() with { EmoteId = 146 };
        Assert.False(RuleMatcher.Matches(LoveEmote(), e, "Mika"));
    }

    [Fact]
    public void Namensliste_gilt_weiterhin()
    {
        var regel = LoveEmote();
        regel.OnlyFrom = ["Marianne Vogel@Shiva"];

        Assert.False(RuleMatcher.Matches(regel, Herzpose(), "Mika"));
    }

    [Fact]
    public void Im_Chat_gelten_Triggerwoerter_weiter()
    {
        var regel = LoveEmote();
        regel.Channels = [ChatChannel.Say];
        regel.RequiresOwnName = false;

        var passt = new IncomingEvent("Vivia Hagen", 21, ChatChannel.Say,
            TargetedAtMe: true, FromSelf: false, Text: "love you Mika", SenderWorld: "Shiva");

        var passtNicht = passt with { Text = "hallo" };

        Assert.True(RuleMatcher.Matches(regel, passt, "Mika"));
        Assert.False(RuleMatcher.Matches(regel, passtNicht, "Mika"));
    }
}
