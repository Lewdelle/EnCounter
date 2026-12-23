using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Network;

namespace EnCounter;

// Nicht über den Chat: Ob dort eine Meldung erscheint, entscheidet der Absender.
public sealed unsafe class EmoteWatcher : IDisposable
{
    // Die Funktion hat kein this, ein zusätzlicher Zeiger verschiebt alle Werte.
    private delegate void ActorControlDelegate(
        uint entityId, uint category,
        uint arg1, uint arg2, uint arg3, uint arg4,
        uint arg5, uint arg6, uint arg7, uint arg8,
        ulong targetId, byte isRecorded);

    private readonly Hook<ActorControlDelegate> hook;

    public event Action<uint, uint, uint>? OnEmote;

    public bool Diagnostics { get; set; }

    // Im Spiel gemessen, steht in keiner Aufzählung; nach großen Patches nachmessen.
    public const uint EmoteCategory = 290;

    public EmoteWatcher(IGameInteropProvider interop)
    {
        hook = interop.HookFromAddress<ActorControlDelegate>(
            (nint)PacketDispatcher.Addresses.HandleActorControlPacket.Value, Detour);

        hook.Enable();
    }

    // Oben stehen Typbits, die untere Hälfte ist die EntityId.
    private static uint AlsEntityId(ulong gameObjectId) => (uint)(gameObjectId & 0xFFFFFFFF);

    private void Detour(
        uint entityId, uint category,
        uint arg1, uint arg2, uint arg3, uint arg4,
        uint arg5, uint arg6, uint arg7, uint arg8,
        ulong targetId, byte isRecorded)
    {
        // Zuerst prüfen: Hier laufen in vollen Städten viele Pakete je Sekunde durch.
        if (category != EmoteCategory)
        {
            hook.Original(entityId, category,
                          arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8,
                          targetId, isRecorded);

            return;
        }

        try
        {
            var ziel = AlsEntityId(targetId);

            if (Diagnostics)
            {
                var eigene = Plugin.PlayerState.IsLoaded ? Plugin.PlayerState.EntityId : 0u;

                Plugin.Log.Information(
                    $"[EnCounter/ActorControl] cat={category} ent={entityId} " +
                    $"tgtRoh={targetId} tgt={ziel} " +
                    $"args=[{arg1},{arg2},{arg3},{arg4},{arg5},{arg6}] eigene={eigene}");
            }

            OnEmote?.Invoke(entityId, ziel, arg1);
        }
        catch (Exception e)
        {
            Plugin.Log.Error(e, "Fehler beim Auswerten eines ActorControl-Pakets");
        }

        hook.Original(entityId, category,
                      arg1, arg2, arg3, arg4, arg5, arg6, arg7, arg8,
                      targetId, isRecorded);
    }

    public void Dispose()
    {
        hook.Disable();
        hook.Dispose();
    }
}
