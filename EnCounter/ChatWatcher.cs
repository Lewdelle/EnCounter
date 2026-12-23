using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.Plugin.Services;
using EnCounter.Core;

namespace EnCounter;

public sealed class ChatWatcher : IDisposable
{
    private readonly IChatGui chat;

    public event Action<IncomingEvent>? OnEvent;

    public ChatWatcher(IChatGui chat)
    {
        this.chat = chat;
        chat.ChatMessage += Handle;
    }

    public bool Diagnostics { get; set; }

    // Die unteren sieben Bit tragen den Kanal, darüber stehen Flags des Spiels.
    private const int ChannelMask = 0x7F;

    private void Handle(IHandleableChatMessage message)
    {
        var roh = (int)message.LogKind;
        var kanal = roh & ChannelMask;
        var (name, world) = Absender(message);

        if (Diagnostics)
            Plugin.Log.Information(
                $"[EnCounter] roh={roh} kanal={kanal} ({message.LogKind}) " +
                $"src={message.SourceKind} tgt={message.TargetKind} " +
                $"sender='{message.Sender.TextValue}' name='{name}' world={world} " +
                $"text='{message.Message.TextValue}'");

        // Standard-Emotes meldet schon der EmoteWatcher, sonst zählen sie doppelt.
        if (!Enum.IsDefined(typeof(ChatChannel), kanal) || kanal == (int)ChatChannel.StandardEmote)
            return;

        if (string.IsNullOrEmpty(name))
            return;

        OnEvent?.Invoke(new IncomingEvent(
            SenderName: name,
            SenderWorldId: world,
            Channel: (ChatChannel)kanal,
            TargetedAtMe: message.TargetKind == XivChatRelationKind.LocalPlayer,
            FromSelf: message.SourceKind == XivChatRelationKind.LocalPlayer,
            Text: message.Message.TextValue,
            SenderWorld: WorldCatalog.NameOf(Plugin.Data, world)));
    }

    // Bei Emotes steht der Urheber oft nur als Payload im Nachrichtentext, nicht im Absenderfeld.
    private static (string Name, uint World) Absender(IChatMessage message)
    {
        if (AusPayloads(message.Sender) is { } ausSender)
            return ausSender;

        if (AusPayloads(message.Message) is { } ausNachricht)
            return ausNachricht;

        var text = message.Sender.TextValue;
        return string.IsNullOrWhiteSpace(text) ? (string.Empty, 0u) : (text.Trim(), 0u);
    }

    private static (string Name, uint World)? AusPayloads(Dalamud.Game.Text.SeStringHandling.SeString se)
    {
        foreach (var payload in se.Payloads)
            if (payload is PlayerPayload spieler)
                return (spieler.PlayerName, spieler.World.RowId);

        return null;
    }

    private static string Vorname(string voll)
    {
        var leer = voll.IndexOf(' ');
        return leer > 0 ? voll[..leer] : voll;
    }

    public void Dispose() => chat.ChatMessage -= Handle;
}
