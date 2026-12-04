using System.Collections.Generic;
using Game.Settings;
using Game.UI.Widgets;
using TrafficManager.Models;
using TrafficManager.Models.Settings;
using Unity.Collections;
using Unity.Entities;

namespace TrafficManager
{
    public partial class Settings
    {
        public partial struct Values
        {
            public bool m_ProtectedCentreTurn = settings.ProtectedCentreTurn;
            public bool m_SplitPhasing = settings.SplitPhasing;
            public bool m_AlwaysGreenKerbsideTurn = settings.AlwaysGreenKerbsideTurn;
            public bool m_ExclusivePedestrian = settings.ExclusivePedestrian;
        }

        public const string TRAFFICLIGHT_TAB = "TRAFFICLIGHT_TAB";
        public const string TRAFFICLIGHT_DEFAULTSETUP_GROUP = "TRAFFICLIGHT_DEFAULTSETUP_GROUP";
        public const string TRAFFICLIGHT_DEFAULTOPTIONS_GROUP = "TRAFFICLIGHT_DEFAULTOPTIONS_GROUP";
        public const string TRAFFICLIGHT_DEFAULTPHASE_GROUP = "TRAFFICLIGHT_DEFAULTPHASE_GROUP";
        public const string TRAFFICLIGHT_OPERATION_GROUP = "TRAFFICLIGHT_OPERATION_GROUP";

        [SettingsUISection(TRAFFICLIGHT_TAB, TRAFFICLIGHT_DEFAULTSETUP_GROUP)]
        public bool ProtectedCentreTurn { get; set; }

        [SettingsUISection(TRAFFICLIGHT_TAB, TRAFFICLIGHT_DEFAULTSETUP_GROUP)]
        public bool SplitPhasing { get; set; }

        [SettingsUISection(TRAFFICLIGHT_TAB, TRAFFICLIGHT_DEFAULTOPTIONS_GROUP)]
        public bool AlwaysGreenKerbsideTurn { get; set; }

        [SettingsUISection(TRAFFICLIGHT_TAB, TRAFFICLIGHT_DEFAULTOPTIONS_GROUP)]
        public bool ExclusivePedestrian { get; set; }

        [SettingsUISection(TRAFFICLIGHT_TAB, TRAFFICLIGHT_DEFAULTPHASE_GROUP)]
        [SettingsUIDropdown(typeof(Settings), "GetCustomPhaseTemplateDropdownItemArray")]
        public string DefaultCustomPhaseTemplateName
        {
            get { return DefaultCustomPhaseTemplate.name; }
            set
            {
                var templates = GetCustomPhaseTemplateList();
                var templateIndex = templates.FindIndex(t => t.m_Name.Equals(value));
                if (templateIndex < 0)
                {
                    Mod.s_Log.Warn($"Could not find custom phase template with name {value}");
                    DefaultCustomPhaseTemplate = CustomPhaseTemplate.Default;
                    return;
                }
                DefaultCustomPhaseTemplate = templates[templateIndex];
            }
        }

        [SettingsUISection(TRAFFICLIGHT_TAB, TRAFFICLIGHT_OPERATION_GROUP)]
        [SettingsUIButton]
        [SettingsUIConfirmation(null, null)]
        [SettingsUIDisableByCondition(typeof(Settings), "IsNotInGame")]
        public bool ForceNodeUpdate { get; set; }

        [SettingsUIHidden]
        public List<SettingTypes.CustomPhaseTemplate> CustomPhaseTemplates { get; set; } = [];

        public SettingTypes.CustomPhaseTemplate DefaultCustomPhaseTemplate { get; set; }

        public List<CustomPhaseTemplate> GetCustomPhaseTemplateList()
        {
            var templates = new List<CustomPhaseTemplate>() { CustomPhaseTemplate.Default };
            foreach (var template in CustomPhaseTemplates)
            {
                templates.Add(template);
            }
            return templates;
        }

        public DropdownItem<string>[] GetCustomPhaseTemplateDropdownItemArray()
        {
            List<DropdownItem<string>> list = new List<DropdownItem<string>>();
            var templates = GetCustomPhaseTemplateList();
            foreach (SettingTypes.CustomPhaseTemplate template in templates)
            {
                list.Add(new DropdownItem<string> { value = template.name, displayName = template.name });
            }
            return list.ToArray();
        }
    }
}
