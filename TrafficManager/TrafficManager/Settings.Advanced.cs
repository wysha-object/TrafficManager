using System.Collections.Generic;
using Game.Modding;
using Game.Settings;
using Game.UI.Localization;
using Game.UI.Widgets;

namespace TrafficManager
{
    public partial class Settings
    {
        public enum SystemMode
        {
            Disabled = 0,
            Restricted = 1,
            Normal = 2,
            Extended = 3,
        }

        public const string ADVANCED_TAB = "ADVANCED_TAB";
        public const string ADVANCED_OPERATION_GROUP = "ADVANCED_OPERATION_GROUP";
        public const string ADVANCED_VANILLA_GROUP = "ADVANCED_VANILLA_GROUP";
        public const string ADVANCED_SYSTEMS_GROUP = "ADVANCED_SYSTEMS_GROUP";
        public const string ADVANCED_PATCHES_GROUP = "ADVANCED_PATCHES_GROUP";

        [SettingsUISection(ADVANCED_TAB, ADVANCED_OPERATION_GROUP)]
        [SettingsUIButton]
        [SettingsUIConfirmation(null, null)]
        public bool ApplyTLECompatibilityPreset { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledRestrictedNormalDropdownItems))]
        public SystemMode TrafficLightInitializationSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(RestrictedNormalDropdownItems))]
        public SystemMode TrafficLightSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode CarNavigationSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode RoutesModifiedSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode RoutePathSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode ResidentAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode TransportAircraftAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode TransportCarAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode TransportTrainAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_VANILLA_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode TransportWatercraftAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledRestrictedNormalDropdownItems))]
        public SystemMode PatchedTrafficLightInitializationSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode TrafficLightGroupSystemSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode TrafficLightMemberSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode PatchedCarNavigationSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode PatchedRoutesModifiedSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode PatchedRoutePathSystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode PatchedResidentAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode PatchedTransportAircraftAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode PatchedTransportCarAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode PatchedTransportTrainAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_SYSTEMS_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(DisabledNormalDropdownItems))]
        public SystemMode PatchedTransportWatercraftAISystemMode { get; set; }

        [SettingsUISection(ADVANCED_TAB, ADVANCED_PATCHES_GROUP)]
        [SettingsUIDropdown(typeof(Settings), nameof(NormalExtendedDropdownItems))]
        public SystemMode PathfindQueueSystemMode { get; set; }

        public DropdownItem<int>[] DisabledRestrictedNormalDropdownItems { get; } =
        [
            new DropdownItem<int> { value = (int)SystemMode.Disabled, displayName = LocalizedString.Value("Disabled") },
            new DropdownItem<int> { value = (int)SystemMode.Restricted, displayName = LocalizedString.Value("Restricted") },
            new DropdownItem<int> { value = (int)SystemMode.Normal, displayName = LocalizedString.Value("Normal") },
        ];

        public DropdownItem<int>[] RestrictedNormalDropdownItems { get; } =
        [
            new DropdownItem<int> { value = (int)SystemMode.Restricted, displayName = LocalizedString.Value("Restricted") },
            new DropdownItem<int> { value = (int)SystemMode.Normal, displayName = LocalizedString.Value("Normal") },
        ];

        public DropdownItem<int>[] DisabledNormalDropdownItems { get; } =
        [
            new DropdownItem<int> { value = (int)SystemMode.Disabled, displayName = LocalizedString.Value("Disabled") },
            new DropdownItem<int> { value = (int)SystemMode.Normal, displayName = LocalizedString.Value("Normal") },
        ];

        public DropdownItem<int>[] NormalExtendedDropdownItems { get; } =
        [
            new DropdownItem<int> { value = (int)SystemMode.Normal, displayName = LocalizedString.Value("Normal") },
            new DropdownItem<int> { value = (int)SystemMode.Extended, displayName = LocalizedString.Value("Extended") },
        ];
    }
}
