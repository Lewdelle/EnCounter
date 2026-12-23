namespace EnCounter;

public sealed class TitlePresenter(HonorificBridge honorific)
{
    private DateTime endsAt = DateTime.MinValue;

    public bool IsShowing => DateTime.UtcNow < endsAt;

    public string CurrentText { get; private set; } = string.Empty;

    public TimeSpan Remaining => IsShowing ? endsAt - DateTime.UtcNow : TimeSpan.Zero;

    public void Show(string text, EnCounter.Core.Rule regel)
    {
        honorific.SetTitle(text, regel);
        CurrentText = text;
        endsAt = DateTime.UtcNow.AddSeconds(Math.Max(1, regel.DisplaySeconds));
    }

    // Honorific hält IPC-Titel, bis sie gelöscht werden.
    public void Tick()
    {
        if (endsAt == DateTime.MinValue || IsShowing)
            return;

        honorific.ClearTitle();
        endsAt = DateTime.MinValue;
    }

    public void Clear()
    {
        if (endsAt == DateTime.MinValue)
            return;

        honorific.ClearTitle();
        endsAt = DateTime.MinValue;
    }
}
