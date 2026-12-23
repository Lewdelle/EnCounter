namespace EnCounter.Core;

public sealed class Rule
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = "New rule";
    public bool Enabled { get; set; } = true;

    public bool EnsureId()
    {
        if (!string.IsNullOrEmpty(Id))
            return false;

        Id = Guid.NewGuid().ToString("N");
        return true;
    }

    // Nur noch zum Wandern alter Konfigurationen.
    public string LegacyCounterId(bool outgoing) => outgoing ? Id + ":given" : Id;

    // Jedes neue Feld gehört hier hinein.
    public Rule Copy(string? name = null)
    {
        var kopie = new Rule
        {
            Name = name ?? Name,
            Enabled = Enabled,
            Channels = [.. Channels],
            TriggerTexts = [.. TriggerTexts],
            RequiresOwnName = RequiresOwnName,
            EmoteIds = [.. EmoteIds],
            Direction = Direction,
            CooldownSeconds = CooldownSeconds,
            ShowName = ShowName,
            PersonalTemplate = PersonalTemplate,
            GeneralTemplate = GeneralTemplate,
            GivenPersonalTemplate = GivenPersonalTemplate,
            GivenGeneralTemplate = GivenGeneralTemplate,
            OnlyFrom = [.. OnlyFrom],
            IsPrefix = IsPrefix,
            DisplaySeconds = DisplaySeconds,
            UseColours = UseColours,
            ColourR = ColourR, ColourG = ColourG, ColourB = ColourB,
            GlowR = GlowR, GlowG = GlowG, GlowB = GlowB,
            UseGradient = UseGradient,
            Colour3R = Colour3R, Colour3G = Colour3G, Colour3B = Colour3B,
            GradientStyle = GradientStyle,
            ReactionEnabled = ReactionEnabled,
            ReactionKind = ReactionKind,
            ReactionEmoteIds = [.. ReactionEmoteIds],
            ReactionTarget = ReactionTarget,
            ReactionCooldownSeconds = ReactionCooldownSeconds,
        };

        kopie.EnsureId();
        return kopie;
    }

    public List<ChatChannel> Channels { get; set; } = [];

    public List<string> TriggerTexts { get; set; } = [];

    public bool RequiresOwnName { get; set; }

    public List<uint> EmoteIds { get; set; } = [];

    public CountDirection Direction { get; set; } = CountDirection.Received;

    public int CooldownSeconds { get; set; } = 3;

    public bool ShowName { get; set; } = true;

    public string PersonalTemplate { get; set; } = "[Name] petted me [Count]x";

    public string GeneralTemplate { get; set; } = "petted [Count]x";

    // Leer heißt: Die normale Vorlage gilt für beide Richtungen.
    public string GivenPersonalTemplate { get; set; } = string.Empty;

    public string GivenGeneralTemplate { get; set; } = string.Empty;

    public List<string> OnlyFrom { get; set; } = [];

    public bool IsPrefix { get; set; } = true;

    public int DisplaySeconds { get; set; } = 10;

    public bool UseColours { get; set; }

    public float ColourR { get; set; } = 1f;
    public float ColourG { get; set; } = 1f;
    public float ColourB { get; set; } = 1f;

    public float GlowR { get; set; } = 0.98f;
    public float GlowG { get; set; }
    public float GlowB { get; set; } = 1f;

    public bool UseGradient { get; set; }
    public float Colour3R { get; set; }
    public float Colour3G { get; set; } = 1f;
    public float Colour3B { get; set; } = 0.93f;

    // 0 Pulse, 1 Wave, 2 Static, wie in Honorific.
    public int GradientStyle { get; set; } = 1;

    public bool ReactionEnabled { get; set; }

    public ReactionEmote ReactionKind { get; set; } = ReactionEmote.Same;

    public List<uint> ReactionEmoteIds { get; set; } = [];

    public ReactionTarget ReactionTarget { get; set; } = ReactionTarget.Person;

    public int ReactionCooldownSeconds { get; set; } = ReactionScheduler.DefaultCooldownSeconds;
}
