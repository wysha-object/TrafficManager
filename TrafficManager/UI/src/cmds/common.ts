import mod from 'mod.json'

import { bindValue, call, trigger, useValue } from 'cs2/api'
import { Camera } from 'types/common'

const GetCamera = bindValue<Camera | null>(mod.id, 'GetCamera')

export function useGetCameraValue(): Camera | null {
  return useValue(GetCamera)
}

export function triggerLookAt(
  pivot: { x: number; y: number; z: number },
  distance: number,
) {
  trigger(mod.id, 'LookAt', pivot, distance)
}

export function triggerForceUpdateTrafficLights(): void {
  trigger(mod.id, 'ForceUpdateTrafficLights')
}

export function triggerRerunPathfinding(): void {
  trigger(mod.id, 'RerunPathfinding')
}

export function triggerRemoveResidentsAndVehicles(): void {
  trigger(mod.id, 'RemoveResidentsAndVehicles')
}

export function triggerSetStorage(key: string, value: object): void {
  trigger(mod.id, 'SetStorage', key, JSON.stringify(value))
}

export async function callGetStorage(key: string): Promise<object | null> {
  const jsonString = await call<string>(mod.id, 'GetStorage', key)
  if (!jsonString) {
    return null
  }
  return JSON.parse(jsonString)
}
