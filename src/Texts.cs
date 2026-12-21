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

        public static string ColRate
        {
            get { return T("{=RT_ColRate}Reinforcement state"); }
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

        public static string StateYes
        {
            get { return T("{=RT_StateYes}reinforce"); }
        }

        public static string StateNo
        {
            get { return T("{=RT_StateNo}no reinforcement"); }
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

        public static string PartyBandit
        {
            get { return T("{=RT_PartyBandit}bandit"); }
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

        public static string ToggleHint(string key, string prev, string next)
        {
            return new TextObject(
                    "{=RT_ToggleHint}{KEY}: expand/collapse, {PREV}/{NEXT} page")
                .SetTextVariable("KEY", key)
                .SetTextVariable("PREV", prev)
                .SetTextVariable("NEXT", next)
                .ToString();
        }

        public static string ExpandHint(string key)
        {
            return new TextObject(
                    "{=RT_ExpandHint}compact view, press {KEY} to expand")
                .SetTextVariable("KEY", key)
                .ToString();
        }

        public static string FooterLegend(bool extracted)
        {
            if (!extracted)
            {
                return T(
                    "{=RT_FooterLegendShare}* built-in constants " +
                    "(RS literals not read).");
            }

            return T(
                "{=RT_FooterLegend}State = RS decision. No deaths, " +
                "processed in arrival order.");
        }

        private static string T(string text)
        {
            return new TextObject(text).ToString();
        }
    }
}
