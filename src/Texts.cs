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
            get { return T("{=RT_ColVerdict}Pass"); }
        }

        public static string ColRate
        {
            get { return T("{=RT_ColRate}Reinforcement rate"); }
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

        public static string MembersGrade(int members)
        {
            if (members >= 150)
            {
                return T("{=RT_GradeLarge}large");
            }

            if (members >= 80)
            {
                return T("{=RT_GradeMedium}medium");
            }

            return T("{=RT_GradeSmall}small");
        }

        public static string DistanceGrade(int distance, float radius)
        {
            if (distance < 0 || radius <= 0f)
            {
                return Unknown;
            }

            float ratio = distance / radius;
            if (ratio <= 1f / 3f)
            {
                return T("{=RT_GradeClose}close");
            }

            if (ratio <= 2f / 3f)
            {
                return T("{=RT_GradeMedium}medium");
            }

            return T("{=RT_GradeFar}far");
        }

        public static string TimerGrade(float seconds)
        {
            if (seconds >= float.MaxValue)
            {
                return Unknown;
            }

            if (seconds <= 60f)
            {
                return T("{=RT_GradeSoon}soon");
            }

            if (seconds <= 180f)
            {
                return T("{=RT_GradeNear}near");
            }

            return T("{=RT_GradeFar}far");
        }

        public static string RateGrade(float rate)
        {
            if (rate < 0f)
            {
                return Unknown;
            }

            if (rate >= 0.70f)
            {
                return T("{=RT_GradeHigh}high");
            }

            if (rate >= 0.40f)
            {
                return T("{=RT_GradeMedium}medium");
            }

            return T("{=RT_GradeLow}low");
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
            get { return T("{=RT_PartyGeneric}other"); }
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

        public static string SettingsGroupSides
        {
            get { return T("{=RT_SettingsGroupSides}Sides"); }
        }

        public static string SettingsGroupTypes
        {
            get { return T("{=RT_SettingsGroupTypes}Types"); }
        }

        public static string SettingsMembersMode
        {
            get { return T("{=RT_SettingsMembersMode}Men"); }
        }

        public static string SettingsMembersModeHint
        {
            get
            {
                return T(
                    "{=RT_SettingsMembersModeHint}Value shows the number, " +
                    "Grade shows large/medium/small, Hidden hides the " +
                    "column.");
            }
        }

        public static string SettingsDistanceMode
        {
            get { return T("{=RT_SettingsDistanceMode}Distance"); }
        }

        public static string SettingsDistanceModeHint
        {
            get
            {
                return T(
                    "{=RT_SettingsDistanceModeHint}Value shows the distance, " +
                    "Grade splits the Reinforcement System search radius " +
                    "into thirds (close/medium/far), Hidden hides the column.");
            }
        }

        public static string SettingsTimerMode
        {
            get { return T("{=RT_SettingsTimerMode}Countdown"); }
        }

        public static string SettingsTimerModeHint
        {
            get
            {
                return T(
                    "{=RT_SettingsTimerModeHint}Value shows the timer, Grade " +
                    "shows soon/near/far, Hidden hides the column.");
            }
        }

        public static string SettingsRateMode
        {
            get { return T("{=RT_SettingsRateMode}Reinforcement rate"); }
        }

        public static string SettingsRateModeHint
        {
            get
            {
                return T(
                    "{=RT_SettingsRateModeHint}Value shows the percentage, " +
                    "Grade shows high/medium/low/very low, Hidden hides the " +
                    "column.");
            }
        }

        public static string SettingsAllSides
        {
            get { return T("{=RT_SettingsAllSides}All sides"); }
        }

        public static string SettingsAllSidesHint
        {
            get
            {
                return T(
                    "{=RT_SettingsAllSidesHint}Show all sides. Selecting this " +
                    "also selects family, friendly and enemy.");
            }
        }

        public static string SettingsFamily
        {
            get { return T("{=RT_SettingsFamily}Family"); }
        }

        public static string SettingsFamilyHint
        {
            get
            {
                return T(
                    "{=RT_SettingsFamilyHint}Show parties of the player's clan.");
            }
        }

        public static string SettingsFriendly
        {
            get { return T("{=RT_SettingsFriendly}Friendly"); }
        }

        public static string SettingsFriendlyHint
        {
            get
            {
                return T(
                    "{=RT_SettingsFriendlyHint}Show friendly parties that are " +
                    "not in the player's clan.");
            }
        }

        public static string SettingsEnemy
        {
            get { return T("{=RT_SettingsEnemy}Enemy"); }
        }

        public static string SettingsEnemyHint
        {
            get { return T("{=RT_SettingsEnemyHint}Show enemy parties."); }
        }

        public static string SettingsAllTypes
        {
            get { return T("{=RT_SettingsAllTypes}All types"); }
        }

        public static string SettingsAllTypesHint
        {
            get
            {
                return T(
                    "{=RT_SettingsAllTypesHint}Show all party types. " +
                    "Selecting this also selects every type below.");
            }
        }

        public static string SettingsLord
        {
            get { return T("{=RT_SettingsLord}Lords"); }
        }

        public static string SettingsLordHint
        {
            get { return T("{=RT_SettingsLordHint}Show lord parties."); }
        }

        public static string SettingsPatrol
        {
            get { return T("{=RT_SettingsPatrol}Patrols"); }
        }

        public static string SettingsPatrolHint
        {
            get { return T("{=RT_SettingsPatrolHint}Show patrol parties."); }
        }

        public static string SettingsVillager
        {
            get { return T("{=RT_SettingsVillager}Villagers"); }
        }

        public static string SettingsVillagerHint
        {
            get
            {
                return T(
                    "{=RT_SettingsVillagerHint}Show villager parties.");
            }
        }

        public static string SettingsMilitia
        {
            get { return T("{=RT_SettingsMilitia}Militia"); }
        }

        public static string SettingsMilitiaHint
        {
            get { return T("{=RT_SettingsMilitiaHint}Show militia parties."); }
        }

        public static string SettingsCaravan
        {
            get { return T("{=RT_SettingsCaravan}Caravans"); }
        }

        public static string SettingsCaravanHint
        {
            get { return T("{=RT_SettingsCaravanHint}Show caravan parties."); }
        }

        public static string SettingsBandit
        {
            get { return T("{=RT_SettingsBandit}Bandits"); }
        }

        public static string SettingsBanditHint
        {
            get
            {
                return T(
                    "{=RT_SettingsBanditHint}Show bandit and bandit boss " +
                    "parties.");
            }
        }

        public static string SettingsOther
        {
            get { return T("{=RT_SettingsOther}Other"); }
        }

        public static string SettingsOtherHint
        {
            get
            {
                return T(
                    "{=RT_SettingsOtherHint}Show any party that does not " +
                    "match the types above.");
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

        public static string TitlePrefix
        {
            get { return T("{=RT_TitlePrefix}Reinforcement Tracker ("); }
        }

        public static string TitleSeparator
        {
            get { return T("{=RT_TitleSeparator} / "); }
        }

        public static string TitleSuffix
        {
            get { return T("{=RT_TitleSuffix})"); }
        }

        public static string Title(int count, int men)
        {
            return new TextObject(
                    "{=RT_TitleWithMen}Reinforcement Tracker ({COUNT}) · {TROOPS} men")
                .SetTextVariable("COUNT", count)
                .SetTextVariable("TROOPS", men)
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
                    "{=RT_FooterLegend}Pass = personal score chance. " +
                    "Lower share is more likely to join.");
            }

            int percent = (int)(limit * 100f + 0.5f);
            return new TextObject(
                    "{=RT_FooterLegendShare}Pass = personal score chance. " +
                    "A side joins only at or below {LIMIT}%.")
                .SetTextVariable("LIMIT", percent)
                .ToString();
        }

        private static string T(string text)
        {
            return new TextObject(text).ToString();
        }
    }
}
