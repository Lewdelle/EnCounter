using System.Text.Json;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

namespace EnCounter;

// Statt eines eigenen Nameplate-Hooks, weil Sync-Plugins den Titel nur von Honorific übertragen.
public sealed class HonorificBridge(IDalamudPluginInterface plugin)
{
    private const int LocalPlayerIndex = 0;

    private readonly ICallGateSubscriber<(uint, uint)> apiVersion =
        plugin.GetIpcSubscriber<(uint, uint)>("Honorific.ApiVersion");

    private readonly ICallGateSubscriber<int, string, object> setTitle =
        plugin.GetIpcSubscriber<int, string, object>("Honorific.SetCharacterTitle");

    private readonly ICallGateSubscriber<int, object> clearTitle =
        plugin.GetIpcSubscriber<int, object>("Honorific.ClearCharacterTitle");

    public LocText? LastError { get; private set; }

    public bool IsAvailable
    {
        get
        {
            try
            {
                var (major, _) = apiVersion.InvokeFunc();
                if (major >= 3) return true;

                LastError = new($"Honorific API {major} is too old, version 3 or newer is required",
                                $"Honorific-API {major} ist zu alt, Version 3 oder neuer wird benötigt");
                return false;
            }
            catch (Exception e)
            {
                LastError = new($"Honorific is not reachable: {e.GetType().Name}", $"Honorific ist nicht erreichbar: {e.GetType().Name}");
                return false;
            }
        }
    }

    // Ohne Farben gilt die Darstellung des Spiels, nicht die von Honorific.
    public void SetTitle(string text, EnCounter.Core.Rule? regel = null)
    {
        try
        {
            object? farbe = null, glow = null, farbe3 = null;
            int? verlaufSet = null, verlaufStil = null;

            if (regel is { UseColours: true })
            {
                farbe = new { X = regel.ColourR, Y = regel.ColourG, Z = regel.ColourB };
                glow = new { X = regel.GlowR, Y = regel.GlowG, Z = regel.GlowB };

                if (regel.UseGradient)
                {
                    farbe3 = new { X = regel.Colour3R, Y = regel.Colour3G, Z = regel.Colour3B };
                    // -1 heißt eigene Farben.
                    verlaufSet = -1;
                    verlaufStil = regel.GradientStyle;
                }
            }

            var daten = new
            {
                Title = text,

                IsPrefix = regel?.IsPrefix ?? true,
                IsOriginal = false,
                Color = farbe,
                Glow = glow,
                Color3 = farbe3,
                GradientColourSet = verlaufSet,
                GradientAnimationStyle = verlaufStil,
            };

            setTitle.InvokeAction(LocalPlayerIndex, JsonSerializer.Serialize(daten));
            LastError = null;
        }
        catch (Exception e)
        {
            LastError = new LocText(e.GetType().Name + ": " + e.Message, e.GetType().Name + ": " + e.Message);
        }
    }

    public void ClearTitle()
    {
        try
        {
            clearTitle.InvokeAction(LocalPlayerIndex);
            LastError = null;
        }
        catch (Exception e)
        {
            LastError = new LocText(e.GetType().Name + ": " + e.Message, e.GetType().Name + ": " + e.Message);
        }
    }
}
