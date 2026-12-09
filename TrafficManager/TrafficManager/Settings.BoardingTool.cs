using Game.Settings;

namespace TrafficManager
{
    public partial class Settings
    {
        public partial struct Values
        {
            public bool m_EnableConcurrentBusBoarding = settings.EnableConcurrentBusBoarding;
        }

        public const string BOARDINGTOOL_TAB = "BOARDINGTOOL_TAB";
        public const string BOARDINGTOOL_CONCURRENTBUSBOARDING_GROUP = "BOARDINGTOOL_CONCURRENTBUSBOARDING_GROUP";

        [SettingsUISection(BOARDINGTOOL_TAB, BOARDINGTOOL_CONCURRENTBUSBOARDING_GROUP)]
        public bool EnableConcurrentBusBoarding { get; set; }
    }
}
