import mod from 'mod.json'

import { bindValue, trigger, useValue } from 'cs2/api'
import type {
  TrafficLightEdge,
  TrafficLightLane,
  TrafficLightGroup,
  TrafficLightMember,
  CustomPhase,
} from 'types/traffic-light-tool'

export enum TrafficLightToolState {
  Disabled = 0,
  ChooseGroup = 1,
  AddMember = 2,
  RemoveMember = 3,
  Editing = 4,
}

const GetTrafficLightToolState = bindValue<number>(
  mod.id,
  'GetTrafficLightToolState',
)
const GetTrafficLightToolSelectedPhaseIndex = bindValue<number>(
  mod.id,
  'GetTrafficLightToolSelectedPhaseIndex',
)
const GetTrafficLightGroup = bindValue<TrafficLightGroup | null>(
  mod.id,
  'GetTrafficLightGroup',
)

const GetTrafficLightToolEdges = bindValue<TrafficLightEdge[]>(
  mod.id,
  'GetTrafficLightToolEdges',
)
const GetTrafficLightToolLanes = bindValue<TrafficLightLane[]>(
  mod.id,
  'GetTrafficLightToolLanes',
)
const GetTrafficLightMembers = bindValue<TrafficLightMember[]>(
  mod.id,
  'GetTrafficLightMembers',
  [],
)
const GetCustomPhases = bindValue<CustomPhase[]>(mod.id, 'GetCustomPhases')
const GetCustomPhaseTemplates = bindValue<CustomPhase[]>(
  mod.id,
  'GetCustomPhaseTemplates',
  [],
)
const GetDefaultCustomPhaseTemplateName = bindValue<string>(
  mod.id,
  'GetDefaultCustomPhaseTemplateName',
)

export function useGetTrafficLightToolStateValue(): TrafficLightToolState {
  return useValue(GetTrafficLightToolState)
}
export function useGetTrafficLightToolSelectedPhaseIndexValue(): number {
  return useValue(GetTrafficLightToolSelectedPhaseIndex)
}
export function useGetTrafficLightGroupValue(): TrafficLightGroup | null {
  return useValue(GetTrafficLightGroup)
}

export function useGetTrafficLightToolEdgesValue(): TrafficLightEdge[] {
  return useValue(GetTrafficLightToolEdges)
}
export function useGetTrafficLightToolLanesValue(): TrafficLightLane[] {
  return useValue(GetTrafficLightToolLanes)
}
export function useGetTrafficLightMembersValue(): TrafficLightMember[] {
  return useValue(GetTrafficLightMembers)
}
export function useGetCustomPhasesValue(): CustomPhase[] {
  return useValue(GetCustomPhases)
}
export function useGetCustomPhaseTemplatesValue(): CustomPhase[] {
  return useValue(GetCustomPhaseTemplates)
}
export function useGetDefaultCustomPhaseTemplateNameValue(): string {
  return useValue(GetDefaultCustomPhaseTemplateName)
}

export function triggerSetTrafficLightToolState(
  toolState: TrafficLightToolState,
) {
  trigger(mod.id, 'SetTrafficLightToolState', toolState)
}
export function triggerSetTrafficLightToolSelectedPhaseIndex(
  selectedPhaseIndex: number,
) {
  trigger(mod.id, 'SetTrafficLightToolSelectedPhaseIndex', selectedPhaseIndex)
}
export function triggerUpdatetTrafficLightEdge(edge: TrafficLightEdge) {
  trigger(mod.id, 'UpdatetTrafficLightEdge', edge)
}
export function triggerUpdatetTrafficLightLane(lane: TrafficLightLane) {
  trigger(mod.id, 'UpdatetTrafficLightLane', lane)
}
export function triggerAddCustomPhase() {
  trigger(mod.id, 'AddCustomPhase', 0)
}
export function triggerCopyCustomPhase(index: number) {
  trigger(mod.id, 'CopyCustomPhase', index)
}
export function triggerRemoveCustomPhase(index: number) {
  trigger(mod.id, 'RemoveCustomPhase', index)
}
export function triggerSwapCustomPhases(first: number, second: number) {
  trigger(mod.id, 'SwapCustomPhases', first, second)
}
export function triggerUpdateCustomPhase(index: number, phase: CustomPhase) {
  trigger(mod.id, 'UpdateCustomPhase', index, phase)
}
export function triggerUpdateTrafficLightGroup(group: TrafficLightGroup) {
  trigger(mod.id, 'UpdateTrafficLightGroup', group)
}
export function triggerSaveCustomPhaseTemplate(index: number, name: string) {
  trigger(mod.id, 'SaveCustomPhaseTemplate', index, name)
}
export function triggerRemoveCustomPhaseTemplate(name: string) {
  trigger(mod.id, 'RemoveCustomPhaseTemplate', name)
}
