// Reinforcement Tracker - settings page (Mod Configuration Menu).
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;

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

        private static readonly string[] Modes = { "Value", "Grade", "Hidden" };

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyDropdown("{=RT_SettingsMembersMode}Men",
            Order = 0, RequireRestart = false,
            HintText = "{=RT_SettingsMembersModeHint}Value shows the number, Grade shows large/medium/small, Hidden hides the column.")]
        public Dropdown<string> MembersMode { get; set; } =
            new Dropdown<string>(Modes, 0);

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyDropdown("{=RT_SettingsDistanceMode}Distance",
            Order = 1, RequireRestart = false,
            HintText = "{=RT_SettingsDistanceModeHint}Value shows the distance, Grade shows close/medium/far, Hidden hides the column.")]
        public Dropdown<string> DistanceMode { get; set; } =
            new Dropdown<string>(Modes, 0);

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyDropdown("{=RT_SettingsTimerMode}Countdown",
            Order = 2, RequireRestart = false,
            HintText = "{=RT_SettingsTimerModeHint}Value shows the timer, Grade shows soon/near/far, Hidden hides the column.")]
        public Dropdown<string> TimerMode { get; set; } =
            new Dropdown<string>(Modes, 0);

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyBool("{=RT_SettingsShowState}Show reinforcement state",
            Order = 3, RequireRestart = false,
            HintText = "{=RT_SettingsShowStateHint}Show whether each candidate would join, as decided by the Reinforcement System rules.")]
        public bool ShowState { get; set; } = true;

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyInteger("{=RT_SettingsCompactRows}Compact rows",
            1, 20, "0", Order = 4, RequireRestart = false,
            HintText = "{=RT_SettingsCompactRowsHint}Rows shown while the panel is compact; press the toggle key to expand.")]
        public int CompactRows { get; set; } = 5;

        [SettingPropertyGroup("{=RT_SettingsGroupColumns}Columns", GroupOrder = 0)]
        [SettingPropertyBool("{=RT_SettingsAutoShow}Show automatically",
            Order = 5, RequireRestart = false,
            HintText = "{=RT_SettingsAutoShowHint}Show the compact panel when a battle starts.")]
        public bool AutoShow { get; set; } = true;

        private static readonly string[] Horizontals =
            { "Left", "Center", "Right" };
        private static readonly string[] Verticals =
            { "Top", "Center", "Bottom" };
        private static readonly string[] LogLevels =
            { "Off", "Brief", "Full" };

        [SettingPropertyGroup("{=RT_SettingsGroupAdvanced}Advanced", GroupOrder = 4)]
        [SettingPropertyDropdown("{=RT_SettingsLogLevel}Log level",
            Order = 0, RequireRestart = false,
            HintText = "{=RT_SettingsLogLevelHint}Brief writes the first parties of each battle; Full writes every party and its score details.")]
        public Dropdown<string> LogLevel { get; set; } =
            new Dropdown<string>(LogLevels, 0);

        [SettingPropertyGroup("{=RT_SettingsGroupPanel}Panel", GroupOrder = 3)]
        [SettingPropertyDropdown("{=RT_SettingsPanelHorizontal}Horizontal position",
            Order = 0, RequireRestart = false,
            HintText = "{=RT_SettingsPanelHorizontalHint}Side of the screen the panel is anchored to.")]
        public Dropdown<string> PanelHorizontal { get; set; } =
            new Dropdown<string>(Horizontals, 2);

        [SettingPropertyGroup("{=RT_SettingsGroupPanel}Panel", GroupOrder = 3)]
        [SettingPropertyDropdown("{=RT_SettingsPanelVertical}Vertical position",
            Order = 1, RequireRestart = false,
            HintText = "{=RT_SettingsPanelVerticalHint}Top or bottom edge the panel is anchored to.")]
        public Dropdown<string> PanelVertical { get; set; } =
            new Dropdown<string>(Verticals, 0);

        [SettingPropertyGroup("{=RT_SettingsGroupPanel}Panel", GroupOrder = 3)]
        [SettingPropertyInteger("{=RT_SettingsPanelOffsetX}Horizontal offset",
            0, 600, "0", Order = 2, RequireRestart = false,
            HintText = "{=RT_SettingsPanelOffsetXHint}Distance from the anchored side.")]
        public int PanelOffsetX { get; set; } = 40;

        [SettingPropertyGroup("{=RT_SettingsGroupPanel}Panel", GroupOrder = 3)]
        [SettingPropertyInteger("{=RT_SettingsPanelOffsetY}Vertical offset",
            0, 600, "0", Order = 3, RequireRestart = false,
            HintText = "{=RT_SettingsPanelOffsetYHint}Distance from the anchored edge.")]
        public int PanelOffsetY { get; set; } = 40;

        [SettingPropertyGroup("{=RT_SettingsGroupPanel}Panel", GroupOrder = 3)]
        [SettingPropertyInteger("{=RT_SettingsPanelOpacity}Background opacity",
            0, 100, "0", Order = 4, RequireRestart = false,
            HintText = "{=RT_SettingsPanelOpacityHint}Lower values let the battle show through.")]
        public int PanelOpacityPercent { get; set; } = 40;

        [SettingPropertyGroup("{=RT_SettingsGroupSides}Sides", GroupOrder = 1)]
        [SettingPropertyBool("{=RT_SettingsAllSides}All sides",
            Order = 0, RequireRestart = false,
            HintText = "{=RT_SettingsAllSidesHint}Show all sides. Selecting this also selects family, friendly and enemy.")]
        public bool ShowAllSides
        {
            get { return _allSides; }
            set
            {
                if (_allSides == value)
                {
                    return;
                }

                _allSides = value;
                _showFamily = value;
                _showFriendly = value;
                _showEnemy = value;
                OnPropertyChanged(nameof(ShowFamily));
                OnPropertyChanged(nameof(ShowFriendly));
                OnPropertyChanged(nameof(ShowEnemy));
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupSides}Sides", GroupOrder = 1)]
        [SettingPropertyBool("{=RT_SettingsFamily}Family",
            Order = 1, RequireRestart = false,
            HintText = "{=RT_SettingsFamilyHint}Show parties of the player's clan.")]
        public bool ShowFamily
        {
            get { return _showFamily; }
            set
            {
                if (_showFamily == value)
                {
                    return;
                }

                _showFamily = value;
                _allSides = _showFamily && _showFriendly && _showEnemy;
                OnPropertyChanged(nameof(ShowAllSides));
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupSides}Sides", GroupOrder = 1)]
        [SettingPropertyBool("{=RT_SettingsFriendly}Friendly",
            Order = 2, RequireRestart = false,
            HintText = "{=RT_SettingsFriendlyHint}Show friendly parties that are not in the player's clan.")]
        public bool ShowFriendly
        {
            get { return _showFriendly; }
            set
            {
                if (_showFriendly == value)
                {
                    return;
                }

                _showFriendly = value;
                _allSides = _showFamily && _showFriendly && _showEnemy;
                OnPropertyChanged(nameof(ShowAllSides));
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupSides}Sides", GroupOrder = 1)]
        [SettingPropertyBool("{=RT_SettingsEnemy}Enemy",
            Order = 3, RequireRestart = false,
            HintText = "{=RT_SettingsEnemyHint}Show enemy parties.")]
        public bool ShowEnemy
        {
            get { return _showEnemy; }
            set
            {
                if (_showEnemy == value)
                {
                    return;
                }

                _showEnemy = value;
                _allSides = _showFamily && _showFriendly && _showEnemy;
                OnPropertyChanged(nameof(ShowAllSides));
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupTypes}Types", GroupOrder = 2)]
        [SettingPropertyBool("{=RT_SettingsAllTypes}All types",
            Order = 0, RequireRestart = false,
            HintText = "{=RT_SettingsAllTypesHint}Show all party types. Selecting this also selects every type below.")]
        public bool ShowAllTypes
        {
            get { return _allTypes; }
            set
            {
                if (_allTypes == value)
                {
                    return;
                }

                _allTypes = value;
                _showLord = value;
                _showPatrol = value;
                _showVillager = value;
                _showMilitia = value;
                _showCaravan = value;
                _showBandit = value;
                _showOther = value;
                OnPropertyChanged(nameof(ShowLord));
                OnPropertyChanged(nameof(ShowPatrol));
                OnPropertyChanged(nameof(ShowVillager));
                OnPropertyChanged(nameof(ShowMilitia));
                OnPropertyChanged(nameof(ShowCaravan));
                OnPropertyChanged(nameof(ShowBandit));
                OnPropertyChanged(nameof(ShowOther));
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupTypes}Types", GroupOrder = 2)]
        [SettingPropertyBool("{=RT_SettingsLord}Lords",
            Order = 1, RequireRestart = false,
            HintText = "{=RT_SettingsLordHint}Show lord parties.")]
        public bool ShowLord
        {
            get { return _showLord; }
            set
            {
                _showLord = value;
                RefreshTypeAll();
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupTypes}Types", GroupOrder = 2)]
        [SettingPropertyBool("{=RT_SettingsPatrol}Patrols",
            Order = 2, RequireRestart = false,
            HintText = "{=RT_SettingsPatrolHint}Show patrol parties.")]
        public bool ShowPatrol
        {
            get { return _showPatrol; }
            set
            {
                _showPatrol = value;
                RefreshTypeAll();
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupTypes}Types", GroupOrder = 2)]
        [SettingPropertyBool("{=RT_SettingsVillager}Villagers",
            Order = 3, RequireRestart = false,
            HintText = "{=RT_SettingsVillagerHint}Show villager parties.")]
        public bool ShowVillager
        {
            get { return _showVillager; }
            set
            {
                _showVillager = value;
                RefreshTypeAll();
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupTypes}Types", GroupOrder = 2)]
        [SettingPropertyBool("{=RT_SettingsMilitia}Militia",
            Order = 4, RequireRestart = false,
            HintText = "{=RT_SettingsMilitiaHint}Show militia parties.")]
        public bool ShowMilitia
        {
            get { return _showMilitia; }
            set
            {
                _showMilitia = value;
                RefreshTypeAll();
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupTypes}Types", GroupOrder = 2)]
        [SettingPropertyBool("{=RT_SettingsCaravan}Caravans",
            Order = 5, RequireRestart = false,
            HintText = "{=RT_SettingsCaravanHint}Show caravan parties.")]
        public bool ShowCaravan
        {
            get { return _showCaravan; }
            set
            {
                _showCaravan = value;
                RefreshTypeAll();
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupTypes}Types", GroupOrder = 2)]
        [SettingPropertyBool("{=RT_SettingsBandit}Bandits",
            Order = 6, RequireRestart = false,
            HintText = "{=RT_SettingsBanditHint}Show bandit and bandit boss parties.")]
        public bool ShowBandit
        {
            get { return _showBandit; }
            set
            {
                _showBandit = value;
                RefreshTypeAll();
            }
        }

        [SettingPropertyGroup("{=RT_SettingsGroupTypes}Types", GroupOrder = 2)]
        [SettingPropertyBool("{=RT_SettingsOther}Other",
            Order = 7, RequireRestart = false,
            HintText = "{=RT_SettingsOtherHint}Show any party that does not match the types above.")]
        public bool ShowOther
        {
            get { return _showOther; }
            set
            {
                _showOther = value;
                RefreshTypeAll();
            }
        }
        private bool _allSides = true;
        private bool _showFamily = true;
        private bool _showFriendly = true;
        private bool _showEnemy = true;
        private bool _allTypes = true;
        private bool _showLord = true;
        private bool _showPatrol = true;
        private bool _showVillager = true;
        private bool _showMilitia = true;
        private bool _showCaravan = true;
        private bool _showBandit = true;
        private bool _showOther = true;

        private void RefreshTypeAll()
        {
            _allTypes = _showLord && _showPatrol && _showVillager &&
                _showMilitia && _showCaravan && _showBandit && _showOther;
            OnPropertyChanged(nameof(ShowAllTypes));
        }

        public static bool IsHidden(Dropdown<string> mode)
        {
            return mode != null && mode.SelectedValue == "Hidden";
        }

        public static bool IsGrade(Dropdown<string> mode)
        {
            return mode != null && mode.SelectedValue == "Grade";
        }

        // Used when MCM is not loaded yet; a fresh instance per call would
        // make every property change a no-op and allocate on every rebuild.
        private static readonly TrackerSettings Fallback =
            new TrackerSettings();

        public static TrackerSettings Current
        {
            get
            {
                TrackerSettings settings = Instance;
                return settings != null ? settings : Fallback;
            }
        }
    }
}
