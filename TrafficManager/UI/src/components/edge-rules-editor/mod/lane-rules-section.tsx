import { triggerUpdateRoadRuleToolLaneRules } from 'cmds/road-rule-tool'
import Range from 'components/common/range'
import { PanelFoldout } from 'cs2/ui'
import { FieldState } from 'enums'
import { useTranslate } from 'hooks/translate'
import type { RoadRuleLane } from 'types/road-rule-tool'

export default function LaneRulesSection(props: {
  lane: RoadRuleLane
  selectedIndices: number[]
}) {
  const { lane, selectedIndices } = props
  const { t } = useTranslate()

  return (
    <PanelFoldout
      header={t('EdgeRulesEditor.RulesEditorPage.LaneRules')}
      initialExpanded
    >
      <Range
        className='row-with-hover-effect'
        defaultValue={lane.defaultSpeedLimit}
        enableTextField
        formatValue={(value) =>
          lane.resetToDefault.state === FieldState.Applied &&
          lane.resetToDefault.value
            ? t('Common.Default')
            : `${Math.round(value * 10) / 10}${lane.resetToDefault.state === FieldState.PartiallyApplied || lane.speedLimit.state === FieldState.PartiallyApplied ? '*' : ''}`
        }
        label={t('EdgeRulesEditor.RulesEditorPage.SpeedLimit')}
        onValueChange={(value, resetToDefault) => {
          triggerUpdateRoadRuleToolLaneRules(
            selectedIndices.map((laneIndex) => ({
              ...lane,
              laneIndex,
              resetToDefault: {
                state: FieldState.Applied,
                value: resetToDefault,
              },
              speedLimit: {
                state: FieldState.Applied,
                value: Math.max(0, Math.min(200, value)),
              },
            })),
          )
        }}
        range={{ list: [30, 40, 50, 60, 80, 100, 120, 200], type: 'list' }}
        value={lane.speedLimit.value}
      />
    </PanelFoldout>
  )
}
