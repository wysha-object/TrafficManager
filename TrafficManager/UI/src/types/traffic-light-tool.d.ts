import type { Entity } from 'cs2/utils'

export interface TrafficLightEdge {
  perLane: boolean
  memberEntity: Entity
  edgeEntity: Entity
  signals: SignalMasks
  position: {
    x: number
    y: number
    z: number
  }
  width: number
}

export interface TrafficLightLane {
  memberEntity: Entity
  edgeEntity: Entity
  subLaneEntity: Entity
  signals: SignalMasks
  position: {
    x: number
    y: number
    z: number
  }
}

export interface SignalMasks {
  car: TurnSignalMasks
  track: TurnSignalMasks
  pedestrian: SignalMask
}

export interface TurnSignalMasks {
  straight: SignalMask
  left: SignalMask
  right: SignalMask
  uTurnLeft: SignalMask
  uTurnRight: SignalMask
}

export interface SignalMask {
  count: number
  signals: boolean[]
}

export interface TrafficLightGroup {
  entity: Entity
  name: string
  currentPhaseIndex: number
  manualPhaseIndex: number
  timer: number
  targetDuration: number
  passedCarCount: number
  endPhasePrematurely: boolean
}

export interface TrafficLightMember {
  entity: Entity
  position: {
    x: number
    y: number
    z: number
  }
}

export interface CustomPhase {
  turnsSinceLastRun: number
  carLaneOccupied: number
  trackLaneOccupied: number
  pedestrianLaneOccupied: number
  weightedWaiting: number
  priority: number
  linkedWithNextPhase: boolean
  bindWithTemplate: boolean
  minimumDuration: number
  maximumDuration: number
  targetDurationMultiplier: number
  turnsSinceLastRunExponent: number
  carLaneOccupiedMultiplier: number
  trackLaneOccupiedMultiplier: number
  pedestrianLaneOccupiedMultiplier: number
  weightedWaitingMultiplier: number
  name: string
  bindTemplate: string
}
