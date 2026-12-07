import { triggerUpdateRoadRuleToolMasterLaneRules } from 'cmds/road-rule-tool'
import type { RoadRuleMasterLane } from 'types/road-rule-tool'
import VehicleRulesRows, { vehicleRuleChange } from './vehicle-rules-rows'

const options = [
  'EdgeRulesEditor.RulesEditorPage.None',
  'EdgeRulesEditor.RulesEditorPage.Forbidden',
  'EdgeRulesEditor.RulesEditorPage.Disallow',
  'EdgeRulesEditor.RulesEditorPage.FixedCost',
]

export default function MasterLaneRulesSection(props: {
  lane: RoadRuleMasterLane
  selectedIndices: number[]
}) {
  const { lane, selectedIndices } = props

  return (
    <VehicleRulesRows
      onOptionChange={(vehicle, option) =>
        triggerUpdateRoadRuleToolMasterLaneRules(
          selectedIndices.map((laneIndex) => ({
            laneIndex,
            vehicleRules: vehicleRuleChange(lane.vehicleRules, vehicle, {
              fixedCost: 0,
              option,
            }),
          })),
        )
      }
      onFixedCostChange={(vehicle, value) =>
        triggerUpdateRoadRuleToolMasterLaneRules(
          selectedIndices.map((laneIndex) => ({
            laneIndex,
            vehicleRules: vehicleRuleChange(lane.vehicleRules, vehicle, {
              fixedCost: Math.min(65535, Math.max(0, Math.round(value))),
              option: 3,
            }),
          })),
        )
      }
      options={options}
      rules={lane.vehicleRules}
    />
  )
}
