using Game.Settings;

namespace TrafficManager
{
    public partial class Settings
    {
        public const string ADVANCED_TAB = "ADVANCED_TAB";
        public const string ADVANCED_SYSTEMS_GROUP = "ADVANCED_SYSTEMS_GROUP";

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        public bool DoNotReplaceTrafficLightInitializationSystem { get; set; }
    }
}
