import type { Entity } from 'cs2/utils'
import type { MasterLaneRuleOption, SlaveLaneRuleOption } from 'enums/road-rule-tool'
import type { FieldValue } from 'types'

export type RoadRuleEdge = {
  edgeEntity: Entity
  position: { x: number; y: number; z: number }
}

export interface RoadRuleLane {
  resetToDefault: FieldValue<boolean>
  laneIndex: number
  defaultSpeedLimit: number
  speedLimit: FieldValue<number>
}

export interface RoadRuleMasterLaneRule {
  option: MasterLaneRuleOption
}

export interface RoadRuleMasterLane {
  laneIndex: number
  vehicleRules: VehicleValues<RoadRuleMasterLaneRule>
}

export interface RoadRuleSlaveLaneRule {
  option: SlaveLaneRuleOption
}

export interface RoadRuleSlaveLane {
  laneIndex: number
  vehicleRules: VehicleValues<RoadRuleSlaveLaneRule>
  keepInLane: FieldValue<boolean>
}
