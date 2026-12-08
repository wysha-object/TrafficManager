import { triggerUpdateTrafficLightGroup } from 'cmds/traffic-light-tool'
import TipArea from 'components/base/base-tip-area'
import { Button, PanelFoldout } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import type { CustomPhase, TrafficLightGroup } from 'types/traffic-light-tool'

const rowStyle = {
  justifyContent: 'space-between',
  color: 'var(--textColorDim)',
}

export default function StatisticsSection(props: {
  group: TrafficLightGroup
  index: number
  phase: CustomPhase
}) {
  const { group, phase } = props
  const { t } = useTranslate()
  const isCurrent = props.index === group.currentPhaseIndex
  const timer = isCurrent ? group.timer : 0
  const targetDuration = isCurrent
    ? Math.min(
        Math.max(group.targetDuration, phase.minimumDuration),
        phase.maximumDuration,
      )
    : phase.minimumDuration

  return (
    <PanelFoldout
      header={
        <div className='row'>{t('CustomPhase.PhaseEditorPage.Statistics')}</div>
      }
      initialExpanded
    >
      <TipArea
        className='row-with-hover-effect'
        position='right-start'
        style={rowStyle}
        tooltip={
          <div style={{ textAlign: 'left' }}>
            {t('CustomPhase.PhaseEditorPage.Timer.Tooltip')}
          </div>
        }
      >
        <span>{t('CustomPhase.PhaseEditorPage.Timer')}</span>
        <span>{`${timer}s / ${targetDuration}s`}</span>
      </TipArea>
      <TipArea
        className='row-with-hover-effect'
        position='right-start'
        style={rowStyle}
        tooltip={
          <div style={{ textAlign: 'left' }}>
            {t('CustomPhase.PhaseEditorPage.Priority.Tooltip')}
          </div>
        }
      >
        <span>{t('CustomPhase.PhaseEditorPage.Priority')}</span>
        <span>{phase.priority}</span>
      </TipArea>
      <div
        className='row-with-hover-effect'
        style={rowStyle}
      >
        <span>{t('CustomPhase.PhaseEditorPage.TurnsSinceLastRun')}</span>
        <span>{phase.turnsSinceLastRun}</span>
      </div>
      <div
        className='row-with-hover-effect'
        style={rowStyle}
      >
        <span>{t('CustomPhase.PhaseEditorPage.PassedCarCount')}</span>
        <span>{(isCurrent ? group.passedCarCount : 0).toFixed(2)}</span>
      </div>
      <div
        className='row-with-hover-effect'
        style={rowStyle}
      >
        <span>{t('CustomPhase.PhaseEditorPage.CarLaneOccupied')}</span>
        <span>{phase.carLaneOccupied}</span>
      </div>
      <div
        className='row-with-hover-effect'
        style={rowStyle}
      >
        <span>{t('CustomPhase.PhaseEditorPage.TrackLaneOccupied')}</span>
        <span>{phase.trackLaneOccupied}</span>
      </div>
      <div
        className='row-with-hover-effect'
        style={rowStyle}
      >
        <span>{t('CustomPhase.PhaseEditorPage.PedestrianLaneOccupied')}</span>
        <span>{phase.pedestrianLaneOccupied}</span>
      </div>
      <TipArea
        className='row-with-hover-effect'
        position='right-start'
        style={rowStyle}
        tooltip={
          <div style={{ textAlign: 'left' }}>
            {t('CustomPhase.PhaseEditorPage.WeightedWaiting.Tooltip')}
          </div>
        }
      >
        <span>{t('CustomPhase.PhaseEditorPage.WeightedWaiting')}</span>
        <span>{phase.weightedWaiting.toFixed(2)}</span>
      </TipArea>
      {group.manualPhaseIndex < 0 && isCurrent && (
        <div className='row'>
          <Button
            disabled={group.endPhasePrematurely}
            onSelect={() =>
              triggerUpdateTrafficLightGroup({
                ...group,
                endPhasePrematurely: true,
              })
            }
            style={{ width: '100%' }}
            variant='flat'
          >
            {t(
              group.endPhasePrematurely
                ? 'CustomPhase.PhaseEditorPage.EndRequested'
                : 'CustomPhase.PhaseEditorPage.EndPhase',
            )}
          </Button>
        </div>
      )}
    </PanelFoldout>
  )
}
