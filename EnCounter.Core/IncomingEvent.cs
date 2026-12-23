namespace EnCounter.Core;

// SenderName ist immer die andere Person, bei eigenen Emotes also das Ziel.
public sealed record IncomingEvent(
    string SenderName,
    uint SenderWorldId,
    ChatChannel Channel,
    bool TargetedAtMe,
    bool FromSelf,
    string Text,
    uint EmoteId = 0,

    bool Outgoing = false,

    string SenderWorld = "");
