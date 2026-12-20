import { triggerUpdateRoadRuleToolSlaveLaneRules } from 'cmds/road-rule-tool'
import Checkbox from 'components/common/checkbox'
import { PanelFoldout } from 'cs2/ui'
import { FieldState } from 'enums'
import { SlaveLaneRuleOption } from 'enums/road-rule-tool'
import { useTranslate } from 'hooks/translate'
import type { RoadRuleSlaveLane } from 'types/road-rule-tool'
import VehicleRulesRows, { vehicleRuleChange } from './vehicle-rules-rows'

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
          isChecked={
            lane.keepInLane.state === FieldState.Applied &&
            lane.keepInLane.value
          }
          label={`${t('EdgeRulesEditor.RulesEditorPage.KeepInLane')}${
            lane.keepInLane.state === FieldState.PartiallyApplied ? ' *' : ''
          }`}
          onClick={() => {
            const vehicleRules = { ...lane.vehicleRules }
            for (const vehicle of Object.keys(
              vehicleRules,
            ) as (keyof typeof vehicleRules)[]) {
              vehicleRules[vehicle] = {
                ...vehicleRules[vehicle],
                state: FieldState.PartiallyApplied,
              }
            }
            triggerUpdateRoadRuleToolSlaveLaneRules(
              selectedIndices.map((laneIndex) => ({
                keepInLane: {
                  state: FieldState.Applied,
                  value:
                    lane.keepInLane.state === FieldState.PartiallyApplied ||
                    !lane.keepInLane.value,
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
        laneType='slave'
        onOptionChange={(vehicle, option) =>
          triggerUpdateRoadRuleToolSlaveLaneRules(
            selectedIndices.map((laneIndex) => ({
              keepInLane: {
                ...lane.keepInLane,
                state: FieldState.PartiallyApplied,
              },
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
            case SlaveLaneRuleOption.Prefer:
              return t('EdgeRulesEditor.RulesEditorPage.Prefer')
            case SlaveLaneRuleOption.Forbidden:
              return t('EdgeRulesEditor.RulesEditorPage.Forbidden')
            case SlaveLaneRuleOption.Disallow:
              return t('EdgeRulesEditor.RulesEditorPage.Disallow')
            case SlaveLaneRuleOption.None:
            default:
              return t('EdgeRulesEditor.RulesEditorPage.None')
          }
        }}
      />
    </div>
  )
}
