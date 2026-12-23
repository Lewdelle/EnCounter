namespace EnCounter.Core;

// Merkt sich das selbst ausgelöste Emote, damit dessen Rückmeldung nicht als gegeben zählt.
public sealed class EchoGuard
{
    public static readonly TimeSpan Window = TimeSpan.FromSeconds(3);

    private uint expected;
    private DateTime until;

    public void Expect(uint emoteId, DateTime now)
    {
        expected = emoteId;
        until = now + Window;
    }

    public bool Consume(uint emoteId, DateTime now)
    {
        if (expected == 0 || emoteId != expected || now > until)
            return false;

        expected = 0;
        return true;
    }
}
