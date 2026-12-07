import {
  useGetTrafficLightToolLanesValue,
  useGetTrafficLightToolEdgesValue,
  triggerUpdatetTrafficLightEdge,
  triggerUpdatetTrafficLightLane,
  useGetTrafficLightToolStateValue,
} from 'cmds/traffic-light-tool'
import LaneSignalPage from './lane-signal-page'
import { useGetCameraValue } from 'cmds/common'
import { useGetScreenPoint } from 'hooks/screen-point'
import { shallowEqual } from 'cs2/utils'
import type { SignalMask, TrafficLightEdge } from 'types/traffic-light-tool'
import { SignValues } from 'types'
import { TrafficLightToolState } from 'enums/traffic-light-tool'

export default function LaneSignal() {
  const camera = useGetCameraValue()
  const edges = useGetTrafficLightToolEdgesValue()
  const lanes = useGetTrafficLightToolLanesValue()
  const toolState = useGetTrafficLightToolStateValue()

  const getScreenPoint = useGetScreenPoint()

  if (toolState !== TrafficLightToolState.Editing) return null

  return (
    <>
      {edges.map((edge, index) => {
        const edgeLanes = edge.perLane
          ? lanes.filter(
              (lane) =>
                shallowEqual(lane.edgeEntity, edge.edgeEntity) &&
                shallowEqual(lane.memberEntity, edge.memberEntity),
            )
          : undefined
        if (edgeLanes?.length) {
          return edgeLanes.map((lane, laneIndex) => {
            const screenPoint = getScreenPoint(lane.position, camera)
            if (!screenPoint) {
              return
            }

            return (
              <LaneSignalPage
                key={laneIndex}
                perLane={edge.perLane}
                style={{
                  left: screenPoint.left,
                  top: screenPoint.top,
                  opacity: screenPoint.opacity,
                  transform: `scale(${screenPoint.scale}) translate(-50%, ${lane.signals.pedestrian.count > 0 ? -100 : 0}%)`,
                  transformOrigin: 'top left',
                  position: 'fixed',
                  zIndex: screenPoint.zIndex,
                }}
                target={lane}
                updatePerLane={(perLane: boolean) => {
                  const newEdge = {
                    ...edge,
                    perLane: perLane,
                  }
                  triggerUpdatetTrafficLightEdge(newEdge)
                }}
                updateSignals={(newSignals: SignValues<SignalMask>) => {
                  const newLane = {
                    ...lane,
                    signals: newSignals,
                  }
                  triggerUpdatetTrafficLightLane(newLane)
                }}
              />
            )
          })
        }

        const screenPoint = getScreenPoint(edge.position, camera)
        if (!screenPoint) {
          return
        }

        return (
          <LaneSignalPage
            key={index}
            perLane={edge.perLane}
            style={{
              left: screenPoint.left,
              top: screenPoint.top,
              opacity: screenPoint.opacity,
              transform: `scale(${screenPoint.scale * Math.pow(Math.max(edge.width / 20, 1), 0.5)}) translate(-50%, 0)`,
              transformOrigin: 'top left',
              position: 'fixed',
              zIndex: screenPoint.zIndex,
            }}
            target={edge}
            updatePerLane={(perLane: boolean) => {
              const newEdge: TrafficLightEdge = {
                ...edge,
                perLane: perLane,
              }
              triggerUpdatetTrafficLightEdge(newEdge)
            }}
            updateSignals={(newSignals: SignValues<SignalMask>) => {
              const newEdge: TrafficLightEdge = {
                ...edge,
                signals: newSignals,
              }
              triggerUpdatetTrafficLightEdge(newEdge)
            }}
          />
        )
      })}
    </>
  )
}
