import { triggerUpdateRoadRuleToolSlaveLaneRules } from 'cmds/road-rule-tool'
import Checkbox from 'components/common/checkbox'
import { PanelFoldout } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import type { RoadRuleSlaveLane } from 'types/road-rule-tool'
import VehicleRulesRows, { vehicleRuleChange } from './vehicle-rules-rows'

const options = [
  'EdgeRulesEditor.RulesEditorPage.None',
  'EdgeRulesEditor.RulesEditorPage.Prefer',
  'EdgeRulesEditor.RulesEditorPage.Forbidden',
  'EdgeRulesEditor.RulesEditorPage.Disallow',
]

export default function SlaveLaneRulesSection(props: {
  lane: RoadRuleSlaveLane
  selectedIndices: number[]
}) {
  const { lane, selectedIndices } = props
  const { t } = useTranslate()

  return (
    <div>
      <PanelFoldout
        header={t('EdgeRulesEditor.RulesEditorPage.Options')}
        initialExpanded
      >
        <Checkbox
          className='row-with-hover-effect'
          isChecked={lane.keepInLane.state === 0 && lane.keepInLane.value}
          label={
            lane.keepInLane.state === 1
              ? `${t('EdgeRulesEditor.RulesEditorPage.KeepInLane')} *`
              : t('EdgeRulesEditor.RulesEditorPage.KeepInLane')
          }
          onClick={() => {
            const vehicleRules = { ...lane.vehicleRules }
            for (const vehicle of Object.keys(
              vehicleRules,
            ) as (keyof typeof vehicleRules)[]) {
              vehicleRules[vehicle] = { ...vehicleRules[vehicle], state: 1 }
            }
            triggerUpdateRoadRuleToolSlaveLaneRules(
              selectedIndices.map((laneIndex) => ({
                keepInLane: {
                  state: 0,
                  value: lane.keepInLane.state === 1 || !lane.keepInLane.value,
                },
                laneIndex,
                vehicleRules,
              })),
            )
          }}
          tooltip={t('EdgeRulesEditor.RulesEditorPage.KeepInLaneTooltip')}
        />
      </PanelFoldout>
      <VehicleRulesRows
        onOptionChange={(vehicle, option) =>
          triggerUpdateRoadRuleToolSlaveLaneRules(
            selectedIndices.map((laneIndex) => ({
              keepInLane: { ...lane.keepInLane, state: 1 },
              laneIndex,
              vehicleRules: vehicleRuleChange(lane.vehicleRules, vehicle, {
                option,
              }),
            })),
          )
        }
        options={options}
        rules={lane.vehicleRules}
      />
    </div>
  )
}
