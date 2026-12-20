import CopyIcon from 'assets/images/common/copy.svg'
import PasteIcon from 'assets/images/common/paste.svg'
import {
  triggerSetRoadRuleToolState,
  useGetRoadRuleToolStateValue,
  triggerToggleRoadRuleToolSelectedLane,
  triggerUpdateRoadRuleToolLaneRules,
  triggerUpdateRoadRuleToolMasterLaneRules,
  triggerUpdateRoadRuleToolSlaveLaneRules,
  useGetRoadRuleToolEdgesValue,
  useGetRoadRuleToolLanesValue,
  useGetRoadRuleToolMasterLanesValue,
  useGetRoadRuleToolSelectedLanesValue,
  useGetRoadRuleToolSlaveLanesValue,
} from 'cmds/road-rule-tool'
import { BasePage } from 'components/base/base-page'
import BaseTipArea from 'components/base/base-tip-area'
import { Button, Scrollable } from 'cs2/ui'
import { entityKey } from 'cs2/utils'
import { FieldState } from 'enums'
import { useTranslate } from 'hooks/translate'
import { useState } from 'react'
import type {
  RoadRuleLane,
  RoadRuleMasterLane,
  RoadRuleSlaveLane,
} from 'types/road-rule-tool'
import LaneRulesSection from './mod/lane-rules-section'
import MasterLaneRulesSection from './mod/master-lane-rules-section'
import SlaveLaneRulesSection from './mod/slave-lane-rules-section'
import {
  mergeMasterLaneVehicleRules,
  mergeSlaveLaneVehicleRules,
} from './mod/vehicle-rules-rows'
import { FieldValue } from 'types'
import { RoadRuleToolState } from 'enums/road-rule-tool'

function mergeField<T>(
  first: FieldValue<T>,
  next: FieldValue<T>,
): FieldValue<T> {
  return {
    state:
      first.state === FieldState.Applied &&
      next.state === FieldState.Applied &&
      first.value === next.value
        ? FieldState.Applied
        : FieldState.PartiallyApplied,
    value: first.value,
  }
}

export default function RulesEditorPage() {
  const lanes = useGetRoadRuleToolLanesValue()
  const masterLanes = useGetRoadRuleToolMasterLanesValue()
  const slaveLanes = useGetRoadRuleToolSlaveLanesValue()
  const edges = useGetRoadRuleToolEdgesValue()
  const selectedLanes = useGetRoadRuleToolSelectedLanesValue()
  const mode = useGetRoadRuleToolStateValue()
  const editLaneGroup = mode === RoadRuleToolState.EditLaneGroup
  const [copied, setCopied] = useState<{
    lane: RoadRuleLane
    masterLane?: RoadRuleMasterLane
    slaveLane?: RoadRuleSlaveLane
  }>()
  const { t } = useTranslate()
  const modeLanes: readonly (RoadRuleMasterLane | RoadRuleSlaveLane)[] =
    editLaneGroup ? masterLanes : slaveLanes
  const selectedIndices = modeLanes
    .filter((item) => selectedLanes.includes(item.laneIndex))
    .map((item) => item.laneIndex)
  let lane: RoadRuleLane | undefined
  let masterLane: RoadRuleMasterLane | undefined
  let slaveLane: RoadRuleSlaveLane | undefined
  for (const item of lanes) {
    if (!selectedIndices.includes(item.laneIndex)) continue
    lane = lane
      ? {
          ...lane,
          resetToDefault: mergeField(lane.resetToDefault, item.resetToDefault),
          speedLimit: mergeField(lane.speedLimit, item.speedLimit),
        }
      : item
  }
  if (editLaneGroup) {
    for (const item of masterLanes) {
      if (!selectedIndices.includes(item.laneIndex)) continue
      masterLane = masterLane
        ? {
            ...masterLane,
            vehicleRules: mergeMasterLaneVehicleRules(
              masterLane.vehicleRules,
              item.vehicleRules,
            ),
          }
        : item
    }
  } else {
    for (const item of slaveLanes) {
      if (!selectedIndices.includes(item.laneIndex)) continue
      slaveLane = slaveLane
        ? {
            ...slaveLane,
            keepInLane: mergeField(slaveLane.keepInLane, item.keepInLane),
            vehicleRules: mergeSlaveLaneVehicleRules(
              slaveLane.vehicleRules,
              item.vehicleRules,
            ),
          }
        : item
    }
  }

  function pasteRules() {
    if (!lane || !copied) return
    const {
      lane: copiedLane,
      masterLane: copiedMasterLane,
      slaveLane: copiedSlaveLane,
    } = copied
    if (
      copiedLane.resetToDefault.state === FieldState.Applied &&
      (copiedLane.resetToDefault.value ||
        copiedLane.speedLimit.state === FieldState.Applied)
    ) {
      triggerUpdateRoadRuleToolLaneRules(
        selectedIndices.map((laneIndex) => ({ ...copiedLane, laneIndex })),
      )
    }
    if (masterLane && copiedMasterLane) {
      triggerUpdateRoadRuleToolMasterLaneRules(
        selectedIndices.map((laneIndex) => ({
          ...copiedMasterLane,
          laneIndex,
        })),
      )
    }
    if (slaveLane && copiedSlaveLane) {
      triggerUpdateRoadRuleToolSlaveLaneRules(
        selectedIndices.map((laneIndex) => ({ ...copiedSlaveLane, laneIndex })),
      )
    }
  }

  return (
    <BasePage
      contentStyle={{
        display: 'flex',
        flexDirection: 'column',
        minHeight: 0,
      }}
      footer={
        lane && (
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              height: '100%',
              padding: '0 0.5em',
            }}
          >
            <BaseTipArea
              position='top-end'
              tooltip={t('Common.Copy')}
            >
              <Button
                onSelect={() =>
                  lane && setCopied({ lane, masterLane, slaveLane })
                }
                variant='round'
              >
                <CopyIcon />
              </Button>
            </BaseTipArea>
            <div className='vertical-gap' />
            <BaseTipArea
              position='top-end'
              tooltip={t('Common.Paste')}
            >
              <Button
                disabled={!copied}
                onSelect={pasteRules}
                variant='round'
              >
                <PasteIcon />
              </Button>
            </BaseTipArea>
          </div>
        )
      }
      footerStyle={{ flexShrink: 0, height: '2em' }}
      header={
        <div
          style={{
            display: 'flex',
            alignItems: 'flex-end',
            height: '100%',
            padding: '0 0.5em',
          }}
        >
          <Button
            className='top-option-button'
            onSelect={() =>
              triggerSetRoadRuleToolState(RoadRuleToolState.EditLaneGroup)
            }
            style={{
              flex: '1 0 0',
              margin: '0 0.3em',
              border: 'solid transparent',
              borderColor: editLaneGroup ? 'white' : 'transparent',
              borderRadius: '0.3em 0.3em 0 0',
              borderWidth: '0.06em 0.12em 0',
            }}
            variant='flat'
          >
            {t('EdgeRulesEditor.RulesEditorPage.MasterLaneRules')}
          </Button>
          <Button
            className='top-option-button'
            onSelect={() =>
              triggerSetRoadRuleToolState(RoadRuleToolState.EditLane)
            }
            style={{
              flex: '1 0 0',
              margin: '0 0.3em',
              border: 'solid transparent',
              borderColor: !editLaneGroup ? 'white' : 'transparent',
              borderRadius: '0.3em 0.3em 0 0',
              borderWidth: '0.06em 0.12em 0',
            }}
            variant='flat'
          >
            {t('EdgeRulesEditor.RulesEditorPage.SlaveLaneRules')}
          </Button>
        </div>
      }
      style={{
        width: 'var(--traffic-manager-right-page-width)',
        borderRadius: '1em',
      }}
    >
      {modeLanes.length > 0 && (
        <div
          className='row'
          style={{ flexShrink: 0 }}
        >
          {modeLanes.map((item, index) => (
            <div
              key={item.laneIndex}
              style={{ flex: 1, margin: '0.1em 0.2em' }}
            >
              <Button
                onSelect={() =>
                  triggerToggleRoadRuleToolSelectedLane(item.laneIndex)
                }
                style={{
                  color: selectedIndices.includes(item.laneIndex)
                    ? 'lightblue'
                    : 'gray',
                  border: '0.06em solid',
                  borderColor: selectedIndices.includes(item.laneIndex)
                    ? 'lightblue'
                    : 'gray',
                }}
                variant='flat'
              >
                #{index + 1}
              </Button>
            </div>
          ))}
        </div>
      )}
      {edges.length > 0 && (
        <Scrollable
          style={{ flex: '1 1 auto', minHeight: 0 }}
          trackVisibility='always'
        >
          {lane ? (
            <div
              key={`${edges.map((edge) => entityKey(edge.edgeEntity)).join(',')}:${mode}:${selectedIndices.join(',')}`}
            >
              <LaneRulesSection
                lane={lane}
                selectedIndices={selectedIndices}
              />
              {masterLane && (
                <MasterLaneRulesSection
                  lane={masterLane}
                  selectedIndices={selectedIndices}
                />
              )}
              {slaveLane && (
                <SlaveLaneRulesSection
                  lane={slaveLane}
                  selectedIndices={selectedIndices}
                />
              )}
            </div>
          ) : (
            <div
              style={{
                display: 'flex',
                justifyContent: 'center',
                padding: '2em',
                textAlign: 'center',
              }}
            >
              {t(
                editLaneGroup
                  ? 'EdgeRulesEditor.RulesEditorPage.SelectMasterLane'
                  : 'EdgeRulesEditor.RulesEditorPage.SelectLane',
              )}
            </div>
          )}
        </Scrollable>
      )}
    </BasePage>
  )
}
