// Reinforcement Tracker - localized UI text.
using TaleWorlds.Localization;

namespace Bannerlord.ReinforcementTracker
{
    internal static class Texts
    {
        public static string Header
        {
            get { return T("{=RT_Header}Reinforcement Tracker"); }
        }

        public static string NoCandidates
        {
            get { return T("{=RT_NoCandidates}(no candidates)"); }
        }

        public static string More(int count)
        {
            return new TextObject("{=RT_More}({COUNT} more)")
                .SetTextVariable("COUNT", count)
                .ToString();
        }

        public static string CoreNotFound
        {
            get
            {
                return T("{=RT_CoreNotFound}RS_Core not found (is Reinforcement System loaded?)");
            }
        }

        public static string ReadFailed
        {
            get { return T("{=RT_ReadFailed}read failed"); }
        }

        public static string NoList
        {
            get { return T("{=RT_NoList}no candidate list"); }
        }

        public static string Unknown
        {
            get { return T("{=RT_Unknown}?"); }
        }

        public static string ColIndex
        {
            get { return T("{=RT_ColIndex}#"); }
        }

        public static string ColSide
        {
            get { return T("{=RT_ColSide}Side"); }
        }

        public static string ColName
        {
            get { return T("{=RT_ColName}Party"); }
        }

        public static string ColType
        {
            get { return T("{=RT_ColType}Type"); }
        }

        public static string ColMembers
        {
            get { return T("{=RT_ColMembers}Men"); }
        }

        public static string ColDistance
        {
            get { return T("{=RT_ColDistance}Dist"); }
        }

        public static string ColTimer
        {
            get { return T("{=RT_ColTimer}ETA"); }
        }

        public static string ColState
        {
            get { return T("{=RT_ColState}State"); }
        }

        public static string StateCandidate
        {
            get { return T("{=RT_StateCandidate}candidate"); }
        }

        public static string StateCollected
        {
            get { return T("{=RT_StateCollected}inbound"); }
        }

        public static string StateQueued
        {
            get { return T("{=RT_StateQueued}spawning"); }
        }

        public static string PartyCaravan
        {
            get { return T("{=RT_PartyCaravan}caravan"); }
        }

        public static string PartyVillager
        {
            get { return T("{=RT_PartyVillager}villager"); }
        }

        public static string PartyMilitia
        {
            get { return T("{=RT_PartyMilitia}militia"); }
        }

        public static string PartyLord
        {
            get { return T("{=RT_PartyLord}lord"); }
        }

        public static string PartyBanditBoss
        {
            get { return T("{=RT_PartyBanditBoss}bandit boss"); }
        }

        public static string PartyBandit
        {
            get { return T("{=RT_PartyBandit}bandit"); }
        }

        public static string PartyHero
        {
            get { return T("{=RT_PartyHero}hero"); }
        }

        public static string PartyGeneric
        {
            get { return T("{=RT_PartyGeneric}party"); }
        }

        public static string SettingsDisplayName
        {
            get
            {
                return T("{=RT_SettingsDisplayName}Reinforcement Tracker");
            }
        }

        public static string SettingsGroupColumns
        {
            get { return T("{=RT_SettingsGroupColumns}Columns"); }
        }

        public static string SettingsShowType
        {
            get { return T("{=RT_SettingsShowType}Show party type"); }
        }

        public static string SettingsShowTypeHint
        {
            get
            {
                return T("{=RT_SettingsShowTypeHint}Show the party type column.");
            }
        }

        public static string SettingsShowMembers
        {
            get { return T("{=RT_SettingsShowMembers}Show party size"); }
        }

        public static string SettingsShowMembersHint
        {
            get
            {
                return T("{=RT_SettingsShowMembersHint}Show the number of troops in the party.");
            }
        }

        public static string SettingsShowDistance
        {
            get { return T("{=RT_SettingsShowDistance}Show distance"); }
        }

        public static string SettingsShowDistanceHint
        {
            get
            {
                return T("{=RT_SettingsShowDistanceHint}Show the map distance between the party and yours.");
            }
        }

        public static string SettingsShowState
        {
            get { return T("{=RT_SettingsShowState}Show state"); }
        }

        public static string SettingsShowStateHint
        {
            get
            {
                return T("{=RT_SettingsShowStateHint}Show whether the party is still a candidate, already inbound or queued to spawn.");
            }
        }

        public static string Title(int count)
        {
            return new TextObject("{=RT_Title}Reinforcement Tracker ({COUNT})")
                .SetTextVariable("COUNT", count)
                .ToString();
        }

        public static string Side(object side)
        {
            string value = side != null ? side.ToString() : string.Empty;
            if (value == "Attacker")
            {
                return T("{=RT_SideAttacker}Attacker");
            }

            if (value == "Defender")
            {
                return T("{=RT_SideDefender}Defender");
            }

            return Unknown;
        }

        public static string ToggleHint(string key)
        {
            return new TextObject("{=RT_ToggleHint}{KEY}: toggle")
                .SetTextVariable("KEY", key)
                .ToString();
        }

        private static string T(string text)
        {
            return new TextObject(text).ToString();
        }
    }
}
