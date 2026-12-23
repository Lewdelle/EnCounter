namespace EnCounter.Core;

public sealed record LastEvent(
    string Person,
    string EventName,
    int Count,
    string RuleName,
    DateTime Time);
