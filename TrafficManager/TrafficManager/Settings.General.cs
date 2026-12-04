using System.Collections.Generic;
using Game.Settings;

namespace TrafficManager
{
    public partial class Settings
    {
        private const string GENERAL_TAB = "GENERAL_TAB";
        private const string GENERAL_TAB_VERSION_GROUP = "GENERAL_TAB_VERSION_GROUP";

        [SettingsUISection(GENERAL_TAB, GENERAL_TAB_VERSION_GROUP)]
        public string ReleaseChannel => Mod.s_ReleaseChannel;

        [SettingsUISection(GENERAL_TAB, GENERAL_TAB_VERSION_GROUP)]
        public string Version => Mod.s_InformationalVersion;

        [SettingsUIHidden]
        public Dictionary<string, string> m_Storage;

        public string GetStorage(string key)
        {
            if (m_Storage.TryGetValue(key, out string value))
            {
                return value;
            }
            return null;
        }

        public void SetStorage(string key, string value)
        {
            m_Storage[key] = value;
        }
    }
}
