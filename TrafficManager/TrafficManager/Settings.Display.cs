using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Game.Settings;

namespace TrafficManager
{
    public partial class Settings
    {
        public partial struct Values { }

        public const string DISPLAY_TAB = "DISPLAY_TAB";
        public const string DISPLAY_GIZMO_GROUP = "DISPLAY_GIZMO_GROUP";

        [SettingsUISection(DISPLAY_TAB, DISPLAY_GIZMO_GROUP)]
        public bool DisplayCurrentPhase { get; set; }
    }
}
