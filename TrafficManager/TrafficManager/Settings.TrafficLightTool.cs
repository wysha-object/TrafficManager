using System.Collections.Generic;
using System.Text;
using Game.Settings;
using Game.UI.Localization;
using Game.UI.Widgets;
using TrafficManager.Models;
using TrafficManager.Models.Settings;
using Unity.Collections;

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
            public bool m_DisplayCurrentPhase = settings.DisplayCurrentPhase;
        }

        public const string TRAFFICLIGHTTOOL_TAB = "TRAFFICLIGHTTOOL_TAB";
        public const string TRAFFICLIGHTTOOL_OPERATION_GROUP = "TRAFFICLIGHTTOOL_OPERATION_GROUP";
        public const string TRAFFICLIGHTTOOL_DEFAULTSETUP_GROUP = "TRAFFICLIGHTTOOL_DEFAULTSETUP_GROUP";
        public const string TRAFFICLIGHTTOOL_DEFAULTOPTIONS_GROUP = "TRAFFICLIGHTTOOL_DEFAULTOPTIONS_GROUP";
        public const string TRAFFICLIGHTTOOL_DEFAULTPHASE_GROUP = "TRAFFICLIGHTTOOL_DEFAULTPHASE_GROUP";
        public const string TRAFFICLIGHTTOOL_GIZMO_GROUP = "TRAFFICLIGHTTOOL_GIZMO_GROUP";

        [SettingsUISection(TRAFFICLIGHTTOOL_TAB, TRAFFICLIGHTTOOL_OPERATION_GROUP)]
        [SettingsUIButton]
        [SettingsUIConfirmation(null, null)]
        [SettingsUIDisableByCondition(typeof(Settings), "IsNotInGame")]
        public bool ForceNodeUpdate { get; set; }

        [SettingsUISection(TRAFFICLIGHTTOOL_TAB, TRAFFICLIGHTTOOL_DEFAULTSETUP_GROUP)]
        public bool ProtectedCentreTurn { get; set; }

        [SettingsUISection(TRAFFICLIGHTTOOL_TAB, TRAFFICLIGHTTOOL_DEFAULTSETUP_GROUP)]
        public bool SplitPhasing { get; set; }

        [SettingsUISection(TRAFFICLIGHTTOOL_TAB, TRAFFICLIGHTTOOL_DEFAULTOPTIONS_GROUP)]
        public bool AlwaysGreenKerbsideTurn { get; set; }

        [SettingsUISection(TRAFFICLIGHTTOOL_TAB, TRAFFICLIGHTTOOL_DEFAULTOPTIONS_GROUP)]
        public bool ExclusivePedestrian { get; set; }

        [SettingsUISection(TRAFFICLIGHTTOOL_TAB, TRAFFICLIGHTTOOL_DEFAULTPHASE_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(GetCustomPhaseTemplateDropdownItems))]
        public string DefaultCustomPhaseTemplateName { get; set; }

        [SettingsUISection(TRAFFICLIGHTTOOL_TAB, TRAFFICLIGHTTOOL_GIZMO_GROUP)]
        public bool DisplayCurrentPhase { get; set; }

        [SettingsUIHidden]
        public List<SettingTypes.CustomPhaseTemplate> CustomPhaseTemplates { get; set; } = [];

        public CustomPhaseTemplate DefaultCustomPhaseTemplate
        {
            get
            {
                var templates = GetCustomPhaseTemplateList();
                var index = templates.FindIndex(template => template.m_Name == DefaultCustomPhaseTemplateName);
                return index >= 0 ? templates[index] : CustomPhaseTemplate.Default;
            }
        }

        public List<CustomPhaseTemplate> GetCustomPhaseTemplateList()
        {
            var templates = new List<CustomPhaseTemplate>() { CustomPhaseTemplate.Default };
            foreach (var template in CustomPhaseTemplates)
            {
                templates.Add(template);
            }
            return templates;
        }

        public void SaveCustomPhaseTemplate(CustomPhaseTemplate template)
        {
            if (template.m_Name == CustomPhaseTemplate.Default.m_Name)
            {
                return;
            }
            int templateIndex = CustomPhaseTemplates.FindIndex(item => item.name == template.m_Name);
            if (templateIndex >= 0)
            {
                CustomPhaseTemplates[templateIndex] = template;
            }
            else
            {
                CustomPhaseTemplates.Add(template);
            }
            Apply();
        }

        public void RemoveCustomPhaseTemplate(FixedString64Bytes name)
        {
            if (name == DefaultCustomPhaseTemplateName)
            {
                DefaultCustomPhaseTemplateName = CustomPhaseTemplate.Default.m_Name.ToString();
            }
            int index = CustomPhaseTemplates.FindIndex(template => template.name == name);
            if (index < 0)
            {
                return;
            }
            CustomPhaseTemplates.RemoveAt(index);
            Apply();
        }

        public DropdownItem<string>[] GetCustomPhaseTemplateDropdownItems()
        {
            List<DropdownItem<string>> list = new List<DropdownItem<string>>();
            var templates = GetCustomPhaseTemplateList();
            foreach (SettingTypes.CustomPhaseTemplate template in templates)
            {
                list.Add(new DropdownItem<string> { value = template.name, displayName = LocalizedString.Value(template.name) });
            }
            return list.ToArray();
        }
    }
}
