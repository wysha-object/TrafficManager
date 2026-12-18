import LinkOn from 'assets/images/common/link-on.svg'
import LinkOff from 'assets/images/common/link-off.svg'
import CarSvg from 'assets/images/lane-signal/car.svg'
import TrackSvg from 'assets/images/lane-signal/track.svg'
import PedestrianSvg from 'assets/images/lane-signal/pedestrian.svg'
import PedestrianGoSvg from 'assets/images/lane-signal/pedestrian-go.svg'
import PedestrianStopSvg from 'assets/images/lane-signal/pedestrian-stop.svg'

import { BasePage } from 'components/base/base-page'
import { HTMLAttributes, ReactElement } from 'react'
import { useGetTrafficLightToolSelectedPhaseIndexValue } from 'cmds/traffic-light-tool'
import type {
  SignalMask,
  TrafficLightEdge,
  TrafficLightLane,
} from 'types/traffic-light-tool'
import { Button } from 'cs2/ui'
import styled from 'styled-components'
import { useTranslate } from 'hooks/translate'
import BaseTipArea from 'components/base/base-tip-area'
import { SignValues } from 'types'

const COLUMN_WIDTH = '2.5em'

export interface LaneSignalPageProps<
  T extends TrafficLightEdge | TrafficLightLane,
> extends HTMLAttributes<HTMLDivElement> {
  target: T
  perLane: boolean
  updateSignals: (newSignals: SignValues<SignalMask>) => void
  updatePerLane: (perLane: boolean) => void
}

export default function LaneSignalPage<
  T extends TrafficLightEdge | TrafficLightLane,
>(props: LaneSignalPageProps<T>) {
  const { perLane, target, updatePerLane, updateSignals, ...pageProps } = props
  const selectedPhaseIndex = useGetTrafficLightToolSelectedPhaseIndexValue()
  const { t } = useTranslate()

  const signals = props.target.signals
  const hasCarSignals =
    signals.car.straight.count +
      signals.car.left.count +
      signals.car.right.count +
      signals.car.uTurnLeft.count +
      signals.car.uTurnRight.count >
    0
  const hasTrackSignals =
    signals.track.straight.count +
      signals.track.left.count +
      signals.track.right.count >
    0
  const hasPedestrianSignals = signals.pedestrian.count > 0
  return (
    <BasePage
      {...pageProps}
      footer={
        <div
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            height: '100%',
            width: '100%',
          }}
        >
          <BaseTipArea
            position={'bottom'}
            tooltip={t('LaneSignal.LaneSignalPage.PerLane')}
          >
            <Button
              onSelect={() => props.updatePerLane(!props.perLane)}
              variant='round'
            >
              {props.perLane ? <LinkOff /> : <LinkOn />}
            </Button>
          </BaseTipArea>
        </div>
      }
      footerStyle={{
        backgroundColor: 'transparent',
      }}
      header={
        <div
          style={{
            display: 'flex',
            flexDirection: 'row',
            color: 'white',
          }}
        >
          {hasCarSignals && (
            <div
              style={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                width: COLUMN_WIDTH,
              }}
            >
              <CarSvg
                style={{ height: '25rem', width: '25rem', margin: '0.5em' }}
              />
            </div>
          )}
          {hasTrackSignals && (
            <div
              style={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                width: COLUMN_WIDTH,
              }}
            >
              <TrackSvg
                style={{ height: '25rem', width: '25rem', margin: '0.5em' }}
              />
            </div>
          )}
          {hasPedestrianSignals && (
            <div
              style={{
                display: 'flex',
                alignItems: 'center',
                justifyContent: 'center',
                width: COLUMN_WIDTH,
              }}
            >
              <PedestrianSvg
                style={{ height: '25rem', width: '25rem', margin: '0.5em' }}
              />
            </div>
          )}
        </div>
      }
    >
      <div
        style={{
          display: 'flex',
        }}
      >
        {hasCarSignals && (
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              flexDirection: 'column',
              width: COLUMN_WIDTH,
              position: 'relative',
            }}
          >
            {signals.car.straight.count > 0 && (
              <Sign
                icon={<StraightSvg />}
                onClick={() => {
                  const newSignals: SignValues<SignalMask> = {
                    ...signals,
                    car: {
                      ...signals.car,
                      straight: {
                        ...signals.car.straight,
                        signals: [...signals.car.straight.signals],
                      },
                    },
                  }
                  newSignals.car.straight.signals[selectedPhaseIndex] =
                    !newSignals.car.straight.signals[selectedPhaseIndex]
                  props.updateSignals(newSignals)
                }}
                signal={signals.car.straight.signals[selectedPhaseIndex]}
              />
            )}
            {signals.car.left.count > 0 && (
              <Sign
                icon={<LeftSvg />}
                onClick={() => {
                  const newSignals: SignValues<SignalMask> = {
                    ...signals,
                    car: {
                      ...signals.car,
                      left: {
                        ...signals.car.left,
                        signals: [...signals.car.left.signals],
                      },
                    },
                  }
                  newSignals.car.left.signals[selectedPhaseIndex] =
                    !newSignals.car.left.signals[selectedPhaseIndex]
                  props.updateSignals(newSignals)
                }}
                signal={signals.car.left.signals[selectedPhaseIndex]}
              />
            )}
            {signals.car.right.count > 0 && (
              <Sign
                icon={<RightSvg />}
                onClick={() => {
                  const newSignals: SignValues<SignalMask> = {
                    ...signals,
                    car: {
                      ...signals.car,
                      right: {
                        ...signals.car.right,
                        signals: [...signals.car.right.signals],
                      },
                    },
                  }
                  newSignals.car.right.signals[selectedPhaseIndex] =
                    !newSignals.car.right.signals[selectedPhaseIndex]
                  props.updateSignals(newSignals)
                }}
                signal={signals.car.right.signals[selectedPhaseIndex]}
              />
            )}
            {signals.car.uTurnLeft.count > 0 && (
              <Sign
                icon={<UTurnLeftSvg />}
                onClick={() => {
                  const newSignals: SignValues<SignalMask> = {
                    ...signals,
                    car: {
                      ...signals.car,
                      uTurnLeft: {
                        ...signals.car.uTurnLeft,
                        signals: [...signals.car.uTurnLeft.signals],
                      },
                    },
                  }
                  newSignals.car.uTurnLeft.signals[selectedPhaseIndex] =
                    !newSignals.car.uTurnLeft.signals[selectedPhaseIndex]
                  props.updateSignals(newSignals)
                }}
                signal={signals.car.uTurnLeft.signals[selectedPhaseIndex]}
              />
            )}
            {signals.car.uTurnRight.count > 0 && (
              <Sign
                icon={<UTurnRightSvg />}
                onClick={() => {
                  const newSignals: SignValues<SignalMask> = {
                    ...signals,
                    car: {
                      ...signals.car,
                      uTurnRight: {
                        ...signals.car.uTurnRight,
                        signals: [...signals.car.uTurnRight.signals],
                      },
                    },
                  }
                  newSignals.car.uTurnRight.signals[selectedPhaseIndex] =
                    !newSignals.car.uTurnRight.signals[selectedPhaseIndex]
                  props.updateSignals(newSignals)
                }}
                signal={signals.car.uTurnRight.signals[selectedPhaseIndex]}
              />
            )}
            {(hasTrackSignals || hasPedestrianSignals) && (
              <div
                className='vertical-divider-with-gap'
                style={{
                  left: '100%',
                  transform: 'translateX(-50%)',
                  position: 'absolute',
                }}
              />
            )}
          </div>
        )}
        {hasTrackSignals && (
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              flexDirection: 'column',
              width: COLUMN_WIDTH,
              position: 'relative',
            }}
          >
            {signals.track.straight.count > 0 && (
              <Sign
                icon={<StraightSvg />}
                onClick={() => {
                  const newSignals: SignValues<SignalMask> = {
                    ...signals,
                    track: {
                      ...signals.track,
                      straight: {
                        ...signals.track.straight,
                        signals: [...signals.track.straight.signals],
                      },
                    },
                  }
                  newSignals.track.straight.signals[selectedPhaseIndex] =
                    !newSignals.track.straight.signals[selectedPhaseIndex]
                  props.updateSignals(newSignals)
                }}
                signal={signals.track.straight.signals[selectedPhaseIndex]}
              />
            )}
            {signals.track.left.count > 0 && (
              <Sign
                icon={<LeftSvg />}
                onClick={() => {
                  const newSignals: SignValues<SignalMask> = {
                    ...signals,
                    track: {
                      ...signals.track,
                      left: {
                        ...signals.track.left,
                        signals: [...signals.track.left.signals],
                      },
                    },
                  }
                  newSignals.track.left.signals[selectedPhaseIndex] =
                    !newSignals.track.left.signals[selectedPhaseIndex]
                  props.updateSignals(newSignals)
                }}
                signal={signals.track.left.signals[selectedPhaseIndex]}
              />
            )}
            {signals.track.right.count > 0 && (
              <Sign
                icon={<RightSvg />}
                onClick={() => {
                  const newSignals: SignValues<SignalMask> = {
                    ...signals,
                    track: {
                      ...signals.track,
                      right: {
                        ...signals.track.right,
                        signals: [...signals.track.right.signals],
                      },
                    },
                  }
                  newSignals.track.right.signals[selectedPhaseIndex] =
                    !newSignals.track.right.signals[selectedPhaseIndex]
                  props.updateSignals(newSignals)
                }}
                signal={signals.track.right.signals[selectedPhaseIndex]}
              />
            )}
            {hasPedestrianSignals && (
              <div
                className='vertical-divider-with-gap'
                style={{
                  left: '100%',
                  transform: 'translateX(-50%)',
                  position: 'absolute',
                }}
              />
            )}
          </div>
        )}
        {hasPedestrianSignals && (
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              flexDirection: 'column',
              width: COLUMN_WIDTH,
            }}
          >
            <Sign
              falseIcon={
                <PedestrianStopSvg
                  height='1.3em'
                  width='1.3em'
                />
              }
              icon={
                <PedestrianGoSvg
                  height='1.3em'
                  width='1.3em'
                />
              }
              onClick={() => {
                const newSignals: SignValues<SignalMask> = {
                  ...signals,
                  pedestrian: {
                    ...signals.pedestrian,
                    signals: [...signals.pedestrian.signals],
                  },
                }
                newSignals.pedestrian.signals[selectedPhaseIndex] =
                  !newSignals.pedestrian.signals[selectedPhaseIndex]
                props.updateSignals(newSignals)
              }}
              signal={signals.pedestrian.signals[selectedPhaseIndex]}
            />
          </div>
        )}
      </div>
    </BasePage>
  )
}

function StraightSvg() {
  return (
    <svg
      height='100%'
      width='100%'
      viewBox='0 0 100 100'
    >
      <text
        fontFamily='Overpass'
        fontSize={85}
        fontWeight='700'
        textAnchor='middle'
        fill='currentColor'
        dominantBaseline='middle'
        x={50}
        y={80}
      >
        ↑
      </text>
    </svg>
  )
}

function LeftSvg() {
  return (
    <svg
      height='100%'
      width='100%'
      viewBox='0 0 100 100'
    >
      <text
        fontFamily='Overpass'
        fontSize={85}
        fontWeight='700'
        textAnchor='middle'
        fill='currentColor'
        dominantBaseline='middle'
        x={50}
        y={80}
      >
        ←
      </text>
    </svg>
  )
}

function RightSvg() {
  return (
    <svg
      height='100%'
      width='100%'
      viewBox='0 0 100 100'
    >
      <text
        fontFamily='Overpass'
        fontSize={85}
        fontWeight='700'
        textAnchor='middle'
        fill='currentColor'
        dominantBaseline='middle'
        x={50}
        y={80}
      >
        →
      </text>
    </svg>
  )
}

function UTurnLeftSvg() {
  return (
    <svg
      height='100%'
      width='100%'
      viewBox='0 0 100 100'
    >
      <text
        fontFamily='Overpass'
        fontSize={80}
        fontWeight='700'
        textAnchor='middle'
        fill='currentColor'
        dominantBaseline='middle'
        x={45}
        y={75}
      >
        ↶
      </text>
    </svg>
  )
}

function UTurnRightSvg() {
  return (
    <svg
      height='100%'
      width='100%'
      viewBox='0 0 100 100'
    >
      <text
        fontFamily='Overpass'
        fontSize={80}
        fontWeight='700'
        textAnchor='middle'
        fill='currentColor'
        dominantBaseline='middle'
        x={55}
        y={75}
      >
        ↷
      </text>
    </svg>
  )
}

function Sign(props: {
  signal: boolean
  icon: ReactElement
  falseIcon?: ReactElement
  onClick: () => void
}) {
  const icon = props.signal ? props.icon : (props.falseIcon ?? props.icon)
  const color = props.signal ? '#406040' : '#a03010'
  return (
    <Button
      onClick={props.onClick}
      style={{ margin: '0.1em' }}
      variant='icon'
    >
      <SignIconContainer>
        <div style={{ flex: '1 0 0', color: color }}>{icon}</div>
      </SignIconContainer>
    </Button>
  )
}

const SignIconContainer = styled.div`
  width: 1.5em;
  height: 1.5em;
  padding: -1em;
  border-radius: 50%;
  background-color: rgb(32, 32, 32);
  display: flex;
  justify-content: center;
  align-items: center;
  &:hover {
    background-color: rgba(48, 48, 48, 1);
  }
  &:active {
    background-color: rgba(16, 16, 16, 1);
  }
`
