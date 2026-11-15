
using Content.Server.Maps;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Content.Shared.Localizations;

namespace Content.Server.GameTicking.Presets
{
    /// <summary>
    ///     A round-start setup preset, such as which antagonists to spawn.
    /// </summary>
    [Prototype("gamePreset")]
    public sealed partial class GamePresetPrototype : IPrototype
    {
        [IdDataField]
        public string ID { get; private set; } = default!;

        [DataField("alias")]
        public string[] Alias = Array.Empty<string>();

        [DataField("name")]
        private string _modeTitle = "????";

        public string ModeTitle
        {
            get => ProtoLoc.Get("gamePreset", ID, "name", _modeTitle);
            set => _modeTitle = value;
        }

        [DataField("description")]
        private string _description = string.Empty;

        public string Description
        {
            get => ProtoLoc.Get("gamePreset", ID, "description", _description);
            set => _description = value;
        }

        [DataField("showInVote")]
        public bool ShowInVote;

        [DataField("minPlayers")]
        public int? MinPlayers;

        [DataField("maxPlayers")]
        public int? MaxPlayers;

        [DataField("rules")]
        public IReadOnlyList<EntProtoId> Rules { get; private set; } = Array.Empty<EntProtoId>();

        /// <summary>
        /// If specified, the gamemode will only be run with these maps.
        /// If none are elligible, the global fallback will be used.
        /// </summary>
        [DataField("supportedMaps")]
        public ProtoId<GameMapPoolPrototype>? MapPool;

        /// <summary>
        /// When set, character customization will only show these jobs.
        /// When empty/null, all jobs are shown (freeplay behavior).
        /// </summary>
        [DataField("availableJobs")]
        public List<ProtoId<JobPrototype>>? AvailableJobs;

        /// <summary>
        /// Jobs to hide from character customization even when availableJobs is not set.
        /// </summary>
        [DataField("excludedJobs")]
        public List<ProtoId<JobPrototype>>? ExcludedJobs;

        /// <summary>
        /// Custom round-start announcement message for this gamemode.
        /// When set, this replaces the default sector-wide announcement.
        /// </summary>
        [DataField("roundStartMessage")]
        private string? _roundStartMessage;

        public string? RoundStartMessage
        {
            get => ProtoLoc.Get("gamePreset", ID, "roundStartMessage", _roundStartMessage);
            set => _roundStartMessage = value;
        }

        /// <summary>
        /// Custom sender name for the round-start announcement.
        /// When set, this replaces the default announcer name (e.g. "Sector-Wide Announcement").
        /// </summary>
        [DataField("roundStartSender")]
        private string? _roundStartSender;

        public string? RoundStartSender
        {
            get => ProtoLoc.Get("gamePreset", ID, "roundStartSender", _roundStartSender);
            set => _roundStartSender = value;
        }
    }
}
