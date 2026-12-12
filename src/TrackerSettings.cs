// Reinforcement Tracker - settings page (Mod Configuration Menu).
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;

namespace Bannerlord.ReinforcementTracker
{
    public sealed class TrackerSettings : AttributeGlobalSettings<TrackerSettings>
    {
        public override string Id
        {
            get { return "ReinforcementTracker"; }
        }

        public override string DisplayName
        {
            get { return Texts.SettingsDisplayName; }
        }

        public override string FolderName
        {
            get { return "ReinforcementTracker"; }
        }

        public override string FormatType
        {
            get { return "json2"; }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyBool("{=RT_SettingsShowType}Show party type",
            Order = 0, RequireRestart = false,
            HintText = "{=RT_SettingsShowTypeHint}Show the party type column.")]
        public bool ShowType { get; set; } = true;

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyBool("{=RT_SettingsShowMembers}Show party size",
            Order = 1, RequireRestart = false,
            HintText = "{=RT_SettingsShowMembersHint}Show the number of troops in the party.")]
        public bool ShowMembers { get; set; } = true;

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyBool("{=RT_SettingsShowDistance}Show distance",
            Order = 2, RequireRestart = false,
            HintText = "{=RT_SettingsShowDistanceHint}Show the map distance between the party and yours.")]
        public bool ShowDistance { get; set; } = true;

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyBool("{=RT_SettingsShowShare}Show strength share",
            Order = 3, RequireRestart = false,
            HintText = "{=RT_SettingsShowShareHint}Show the share of the battle strength the party's side would hold after it joins.")]
        public bool ShowShare { get; set; } = true;

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyBool("{=RT_SettingsShowClan}Show clan",
            Order = 4, RequireRestart = false,
            HintText = "{=RT_SettingsShowClanHint}Show the clan the party belongs to.")]
        public bool ShowClan { get; set; } = true;

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyBool("{=RT_SettingsShowVerdict}Show verdict",
            Order = 5, RequireRestart = false,
            HintText = "{=RT_SettingsShowVerdictHint}Show an estimate of whether the party is likely to join, calculated from Reinforcement System's own score functions.")]
        public bool ShowVerdict { get; set; } = true;

        public static TrackerSettings Current
        {
            get
            {
                TrackerSettings settings = Instance;
                return settings != null ? settings : new TrackerSettings();
            }
        }
    }
}
