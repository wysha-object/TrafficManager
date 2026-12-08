import type { FieldState } from 'enums'

export interface FieldValue<T> {
  state: FieldState
  value: T
}

export interface SignValues<T> {
  car: TurnMasks<T>
  track: TurnMasks<T>
  pedestrian: T
}

export interface TurnMasks<T> {
  straight: T
  left: T
  right: T
  uTurnLeft: T
  uTurnRight: T
}

export type VehicleValues<T> = Record<
  | 'personalCar'
  | 'taxi'
  | 'publicTransport'
  | 'deliveryTruck'
  | 'maintenance'
  | 'ambulance'
  | 'hearse'
  | 'garbageTruck'
  | 'fireTruck'
  | 'police'
  | 'postVan'
  | 'bicycle',
  FieldValue<T>
>
