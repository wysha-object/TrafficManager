import { triggerUpdateRoadRuleToolMasterLaneRules } from 'cmds/road-rule-tool'
import { MasterLaneRuleOption } from 'enums/road-rule-tool'
import { useTranslate } from 'hooks/translate'
import type { RoadRuleMasterLane } from 'types/road-rule-tool'
import VehicleRulesRows, { vehicleRuleChange } from './vehicle-rules-rows'

export default function MasterLaneRulesSection(props: {
  lane: RoadRuleMasterLane
  selectedIndices: number[]
}) {
  const { lane, selectedIndices } = props
  const { t } = useTranslate()

  return (
    <VehicleRulesRows
      laneType='master'
      onOptionChange={(vehicle, option) =>
        triggerUpdateRoadRuleToolMasterLaneRules(
          selectedIndices.map((laneIndex) => ({
            laneIndex,
            vehicleRules: vehicleRuleChange(lane.vehicleRules, vehicle, {
              option,
            }),
          })),
        )
      }
      rules={lane.vehicleRules}
      toLabel={(option) => {
        switch (option) {
          case MasterLaneRuleOption.Prefer:
            return t('EdgeRulesEditor.RulesEditorPage.Prefer')
          case MasterLaneRuleOption.Forbidden:
            return t('EdgeRulesEditor.RulesEditorPage.Forbidden')
          case MasterLaneRuleOption.Disallow:
            return t('EdgeRulesEditor.RulesEditorPage.Disallow')
          case MasterLaneRuleOption.None:
          default:
            return t('EdgeRulesEditor.RulesEditorPage.None')
        }
      }}
    />
  )
}
