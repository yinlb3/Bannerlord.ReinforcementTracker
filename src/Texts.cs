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

        public static string ColClan
        {
            get { return T("{=RT_ColClan}Clan"); }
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

        public static string ColShare
        {
            get { return T("{=RT_ColShare}Share"); }
        }

        public static string ColVerdict
        {
            get { return T("{=RT_ColVerdict}Chance"); }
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
            get { return T("{=RT_StateCollected}waiting"); }
        }

        public static string StateQueued
        {
            get { return T("{=RT_StateQueued}joined"); }
        }

        public static string VerdictUnknown
        {
            get { return T("{=RT_VerdictUnknown}--"); }
        }

        public static string VerdictHigh
        {
            get { return T("{=RT_VerdictHigh}very likely"); }
        }

        public static string VerdictLikely
        {
            get { return T("{=RT_VerdictLikely}likely"); }
        }

        public static string VerdictMaybe
        {
            get { return T("{=RT_VerdictMaybe}maybe"); }
        }

        public static string VerdictUnlikely
        {
            get { return T("{=RT_VerdictUnlikely}unlikely"); }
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

        public static string PartyPatrol
        {
            get { return T("{=RT_PartyPatrol}patrol"); }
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

        public static string SettingsShowClan
        {
            get { return T("{=RT_SettingsShowClan}Show clan"); }
        }

        public static string SettingsShowClanHint
        {
            get
            {
                return T(
                    "{=RT_SettingsShowClanHint}Show the clan the party " +
                    "belongs to.");
            }
        }

        public static string SettingsShowVerdict
        {
            get { return T("{=RT_SettingsShowVerdict}Show verdict"); }
        }

        public static string SettingsShowVerdictHint
        {
            get
            {
                return T(
                    "{=RT_SettingsShowVerdictHint}Show an estimate of whether " +
                    "the party is likely to join, calculated from " +
                    "Reinforcement System's own score functions.");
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

        public static string SettingsShowShare
        {
            get { return T("{=RT_SettingsShowShare}Show strength share"); }
        }

        public static string SettingsShowShareHint
        {
            get
            {
                return T(
                    "{=RT_SettingsShowShareHint}Show the share of the battle " +
                    "strength the party's side would hold after it joins. A " +
                    "side receives reinforcements only while that share stays " +
                    "at or below the system's limit.");
            }
        }

        public static string Title(int count)
        {
            return new TextObject("{=RT_Title}Reinforcement Tracker ({COUNT})")
                .SetTextVariable("COUNT", count)
                .ToString();
        }

        public static string Page(int page, int count)
        {
            if (count <= 1)
            {
                return string.Empty;
            }

            return new TextObject("{=RT_Page}page {PAGE}/{COUNT}")
                .SetTextVariable("PAGE", page)
                .SetTextVariable("COUNT", count)
                .ToString();
        }

        public static string SideFamily
        {
            get { return T("{=RT_SideFamily}clan"); }
        }

        public static string SideFriendly
        {
            get { return T("{=RT_SideFriendly}friendly"); }
        }

        public static string SideEnemy
        {
            get { return T("{=RT_SideEnemy}enemy"); }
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
            return new TextObject(
                    "{=RT_ToggleHint}{KEY}: close, PgUp/PgDn page")
                .SetTextVariable("KEY", key)
                .ToString();
        }

        public static string FooterLegend(float limit)
        {
            if (limit <= 0f)
            {
                return T(
                    "{=RT_FooterLegend}Clan blue, friendly green, enemy red. " +
                    "Lower share is more likely to join.");
            }

            int percent = (int)(limit * 100f + 0.5f);
            return new TextObject(
                    "{=RT_FooterLegendShare}Clan blue, friendly green, " +
                    "enemy red. A side joins only at or below {LIMIT}%.")
                .SetTextVariable("LIMIT", percent)
                .ToString();
        }

        private static string T(string text)
        {
            return new TextObject(text).ToString();
        }
    }
}
