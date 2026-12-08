import mod from 'mod.json'

import { bindMap, trigger, useMapValue } from 'cs2/api'
import { Waypoint } from 'types/boarding-tool'
import { Entity } from 'cs2/bindings'

const GetWaypoints = bindMap<Entity, Waypoint[]>(mod.id, 'GetWaypoints')

export function useGetWaypointsValue(line: Entity): Waypoint[] {
  const t = useMapValue(GetWaypoints, line)
  console.log(t)
  return t
}

export function triggerSetWaypoint(waypoint: Waypoint): void {
  trigger(mod.id, 'SetWaypoint', waypoint)
}
