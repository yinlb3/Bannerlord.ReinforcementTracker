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
