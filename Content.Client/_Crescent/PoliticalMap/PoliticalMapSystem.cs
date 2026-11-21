using Content.Shared._Crescent.PoliticalMap;
using Content.Shared.GameTicking;

namespace Content.Client._Crescent.PoliticalMap;

public sealed class PoliticalMapSystem : EntitySystem
{
    public PoliticalMapData? Data { get; private set; }

    // ships our faction's sensor arrays see, empty without one
    public List<PoliticalMapContact> Contacts { get; private set; } = new();

    public event Action<PoliticalMapData>? Updated;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<PoliticalMapUpdateEvent>(OnUpdate);
        SubscribeNetworkEvent<PoliticalMapContactsEvent>(OnContacts);
        SubscribeNetworkEvent<RoundRestartCleanupEvent>(_ => Contacts = new());
    }

    public void Request()
    {
        RaiseNetworkEvent(new PoliticalMapRequestEvent());
    }

    private void OnUpdate(PoliticalMapUpdateEvent ev)
    {
        Data = ev.Data;
        Updated?.Invoke(ev.Data);
    }

    private void OnContacts(PoliticalMapContactsEvent ev)
    {
        Contacts = ev.Contacts;
    }
}
