import mod from 'mod.json'

import { bindValue, trigger, useValue } from 'cs2/api'
import type {
  RoadRuleEdge,
  RoadRuleLane,
  RoadRuleMasterLane,
  RoadRuleSlaveLane,
} from 'types/road-rule-tool'
import { RoadRuleToolState } from 'enums/road-rule-tool'

const GetRoadRuleToolState = bindValue<number>(mod.id, 'GetRoadRuleToolState')

const GetRoadRuleToolEdges = bindValue<RoadRuleEdge[]>(
  mod.id,
  'GetRoadRuleToolEdges',
  [],
)
const GetRoadRuleToolLanes = bindValue<RoadRuleLane[]>(
  mod.id,
  'GetRoadRuleToolLanes',
  [],
)
const GetRoadRuleToolMasterLanes = bindValue<RoadRuleMasterLane[]>(
  mod.id,
  'GetRoadRuleToolMasterLanes',
  [],
)
const GetRoadRuleToolSlaveLanes = bindValue<RoadRuleSlaveLane[]>(
  mod.id,
  'GetRoadRuleToolSlaveLanes',
  [],
)
const GetRoadRuleToolSelectedLanes = bindValue<number[]>(
  mod.id,
  'GetRoadRuleToolSelectedLanes',
  [],
)

export function useGetRoadRuleToolStateValue(): RoadRuleToolState {
  return useValue(GetRoadRuleToolState)
}

export function useGetRoadRuleToolEdgesValue() {
  return useValue(GetRoadRuleToolEdges)
}
export function useGetRoadRuleToolLanesValue() {
  return useValue(GetRoadRuleToolLanes)
}
export function useGetRoadRuleToolMasterLanesValue() {
  return useValue(GetRoadRuleToolMasterLanes)
}
export function useGetRoadRuleToolSlaveLanesValue() {
  return useValue(GetRoadRuleToolSlaveLanes)
}
export function useGetRoadRuleToolSelectedLanesValue() {
  return useValue(GetRoadRuleToolSelectedLanes)
}

export function triggerToggleRoadRuleToolSelectedLane(laneIndex: number) {
  trigger(mod.id, 'ToggleRoadRuleToolSelectedLane', laneIndex)
}
export function triggerClearRoadRuleToolSelectedEdges() {
  trigger(mod.id, 'ClearRoadRuleToolSelectedEdges')
}
export function triggerSetRoadRuleToolState(state: RoadRuleToolState) {
  trigger(mod.id, 'SetRoadRuleToolState', state)
}
export function triggerUpdateRoadRuleToolLaneRules(lanes: RoadRuleLane[]) {
  trigger(mod.id, 'UpdateRoadRuleToolLaneRules', lanes)
}
export function triggerUpdateRoadRuleToolMasterLaneRules(
  lanes: RoadRuleMasterLane[],
) {
  trigger(mod.id, 'UpdateRoadRuleToolMasterLaneRules', lanes)
}
export function triggerUpdateRoadRuleToolSlaveLaneRules(
  lanes: RoadRuleSlaveLane[],
) {
  trigger(mod.id, 'UpdateRoadRuleToolSlaveLaneRules', lanes)
}
