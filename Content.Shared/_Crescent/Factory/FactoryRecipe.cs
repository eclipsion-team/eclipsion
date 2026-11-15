using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Content.Shared.Localizations;

namespace Content.Shared.Factory.Components
{
    [Prototype("factoryRecipe"), Serializable, NetSerializable]
    public sealed partial class FactoryRecipe : IPrototype
    {
        [IdDataField]
        public string ID { get; private set; } = default!;

        [DataField("name")]
        private string _rawName = "";

        public string name
        {
            get => ProtoLoc.Get("factoryRecipe", ID, "name", _rawName);
            set => _rawName = value;
        }

        [DataField("inputs")]
        public Dictionary<string, int> Inputs = new();

        [DataField("outputs")]
        public Dictionary<string, int> Outputs = new();
    }
}
