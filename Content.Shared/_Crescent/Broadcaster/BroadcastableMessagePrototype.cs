using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Content.Shared.Localizations;

namespace Content.Server._Crescent.Broadcaster;

/// <summary>
/// This is a prototype for...
/// </summary>
[Prototype("broadcastMessage")]
public sealed partial class BroadcastableMessagePrototype : IPrototype
{
    /// <inheritdoc/>
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Name that shows in the Broadcasting Console
    /// </summary>
    [DataField]
    public string Name = default!;

    [DataField("sound")]
    public SoundPathSpecifier announceSound = default!;

    /// <summary>
    ///  Identifier for letting it know what can play it and what can't
    /// </summary>
    [DataField("outpost")]
    public string Outpost = default!;

    [DataField("text")]
    private string _text = default!;

    public string Text
    {
        get => ProtoLoc.Get("broadcastMessage", ID, "text", _text);
        set => _text = value;
    }
}
