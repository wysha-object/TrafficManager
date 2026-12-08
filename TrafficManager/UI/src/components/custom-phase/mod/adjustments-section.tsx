import {
  triggerUpdateCustomPhase,
  useGetCustomPhaseTemplatesValue,
  useGetDefaultCustomPhaseTemplateNameValue,
} from 'cmds/traffic-light-tool'
import Range from 'components/common/range'
import { PanelFoldout } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import type { CustomPhase } from 'types/traffic-light-tool'

const unlimitedDuration = 256

export default function AdjustmentsSection(props: {
  index: number
  phase: CustomPhase
}) {
  const { phase } = props
  const templates = useGetCustomPhaseTemplatesValue()
  const defaultTemplateName = useGetDefaultCustomPhaseTemplateNameValue()
  const { t } = useTranslate()
  const defaultTemplate =
    templates.find((template) => template.name === defaultTemplateName) ??
    templates[0]
  const boundToBuiltInTemplate =
    phase.bindWithTemplate && phase.bindTemplate === templates[0]?.name
  const boundToCustomTemplate =
    phase.bindWithTemplate &&
    templates.some(
      (template, index) => index > 0 && template.name === phase.bindTemplate,
    )

  return (
    <PanelFoldout
      header={
        <div className='row'>
          {t('CustomPhase.PhaseEditorPage.Adjustments')}
        </div>
      }
      initialExpanded
    >
      <div
        key={props.index}
        style={{ display: 'flex', flexDirection: 'column', gap: '0.5em' }}
      >
        {boundToBuiltInTemplate && (
          <div className='row'>
            {t('CustomPhase.PhaseEditorPage.TemplateUnbindBuiltInToEdit')}
          </div>
        )}
        {boundToCustomTemplate && (
          <div className='row'>
            {t('CustomPhase.PhaseEditorPage.TemplateSharedAdjustments')}
          </div>
        )}
        <Range
          textFieldRegExp={'^\\d{0,3}$'}
          className='row-with-hover-effect'
          defaultValue={
            defaultTemplate?.minimumDuration ?? phase.minimumDuration
          }
          disabled={boundToBuiltInTemplate}
          enableTextField
          formatValue={(value) => `${value}s`}
          label={t('CustomPhase.PhaseEditorPage.MinimumDuration')}
          onValueChange={(minimumDuration) => {
            if (
              !Number.isInteger(minimumDuration) ||
              minimumDuration < 0 ||
              minimumDuration >= unlimitedDuration ||
              minimumDuration > phase.maximumDuration ||
              minimumDuration === phase.minimumDuration
            )
              return
            triggerUpdateCustomPhase(props.index, { ...phase, minimumDuration })
          }}
          range={{ max: 30, min: 0, step: 1, type: 'step' }}
          value={phase.minimumDuration}
        />
        <Range
          textFieldRegExp={'^\\d{0,3}$'}
          className='row-with-hover-effect'
          defaultValue={Math.min(
            defaultTemplate?.maximumDuration ?? phase.maximumDuration,
            unlimitedDuration,
          )}
          disabled={boundToBuiltInTemplate}
          enableTextField
          formatValue={(value) =>
            value === unlimitedDuration ? t('Common.Unlimited') : `${value}s`
          }
          label={t('CustomPhase.PhaseEditorPage.MaximumDuration')}
          onValueChange={(maximumDuration) => {
            if (
              !Number.isInteger(maximumDuration) ||
              maximumDuration < 0 ||
              maximumDuration > unlimitedDuration ||
              maximumDuration < phase.minimumDuration ||
              maximumDuration === phase.maximumDuration
            )
              return
            triggerUpdateCustomPhase(props.index, { ...phase, maximumDuration })
          }}
          range={{ max: unlimitedDuration, min: 5, step: 1, type: 'step' }}
          value={Math.min(phase.maximumDuration, unlimitedDuration)}
        />
        <Range
          textFieldRegExp={'^\\d{0,3}(\\.\\d{0,2})?$'}
          className='row-with-hover-effect'
          defaultValue={
            defaultTemplate?.targetDurationMultiplier ??
            phase.targetDurationMultiplier
          }
          disabled={boundToBuiltInTemplate}
          enableTextField
          label={t('CustomPhase.PhaseEditorPage.TargetDurationMultiplier')}
          onValueChange={(targetDurationMultiplier) => {
            if (
              !Number.isFinite(targetDurationMultiplier) ||
              targetDurationMultiplier < 0 ||
              targetDurationMultiplier > 100 ||
              targetDurationMultiplier === phase.targetDurationMultiplier
            )
              return
            triggerUpdateCustomPhase(props.index, {
              ...phase,
              targetDurationMultiplier,
            })
          }}
          range={{ max: 10, min: 0.1, step: 0.1, type: 'step' }}
          value={phase.targetDurationMultiplier}
        />
        <Range
          textFieldRegExp={'^\\d{0,3}(\\.\\d{0,2})?$'}
          className='row-with-hover-effect'
          defaultValue={
            defaultTemplate?.turnsSinceLastRunExponent ??
            phase.turnsSinceLastRunExponent
          }
          disabled={boundToBuiltInTemplate}
          enableTextField
          label={t('CustomPhase.PhaseEditorPage.TurnsSinceLastRunExponent')}
          onValueChange={(turnsSinceLastRunExponent) => {
            if (
              !Number.isFinite(turnsSinceLastRunExponent) ||
              turnsSinceLastRunExponent < 0 ||
              turnsSinceLastRunExponent > 100 ||
              turnsSinceLastRunExponent === phase.turnsSinceLastRunExponent
            )
              return
            triggerUpdateCustomPhase(props.index, {
              ...phase,
              turnsSinceLastRunExponent,
            })
          }}
          range={{ max: 10, min: 0.1, step: 0.1, type: 'step' }}
          value={phase.turnsSinceLastRunExponent}
        />
        <Range
          textFieldRegExp={'^\\d{0,3}(\\.\\d{0,2})?$'}
          className='row-with-hover-effect'
          defaultValue={
            defaultTemplate?.carLaneOccupiedMultiplier ??
            phase.carLaneOccupiedMultiplier
          }
          disabled={boundToBuiltInTemplate}
          enableTextField
          label={t('CustomPhase.PhaseEditorPage.CarLaneOccupiedMultiplier')}
          onValueChange={(carLaneOccupiedMultiplier) => {
            if (
              !Number.isFinite(carLaneOccupiedMultiplier) ||
              carLaneOccupiedMultiplier < 0 ||
              carLaneOccupiedMultiplier > 100 ||
              carLaneOccupiedMultiplier === phase.carLaneOccupiedMultiplier
            )
              return
            triggerUpdateCustomPhase(props.index, {
              ...phase,
              carLaneOccupiedMultiplier,
            })
          }}
          range={{ max: 10, min: 0.1, step: 0.1, type: 'step' }}
          value={phase.carLaneOccupiedMultiplier}
        />
        <Range
          textFieldRegExp={'^\\d{0,3}(\\.\\d{0,2})?$'}
          className='row-with-hover-effect'
          defaultValue={
            defaultTemplate?.trackLaneOccupiedMultiplier ??
            phase.trackLaneOccupiedMultiplier
          }
          disabled={boundToBuiltInTemplate}
          enableTextField
          label={t('CustomPhase.PhaseEditorPage.TrackLaneOccupiedMultiplier')}
          onValueChange={(trackLaneOccupiedMultiplier) => {
            if (
              !Number.isFinite(trackLaneOccupiedMultiplier) ||
              trackLaneOccupiedMultiplier < 0 ||
              trackLaneOccupiedMultiplier > 100 ||
              trackLaneOccupiedMultiplier === phase.trackLaneOccupiedMultiplier
            )
              return
            triggerUpdateCustomPhase(props.index, {
              ...phase,
              trackLaneOccupiedMultiplier,
            })
          }}
          range={{ max: 10, min: 0.1, step: 0.1, type: 'step' }}
          value={phase.trackLaneOccupiedMultiplier}
        />
        <Range
          textFieldRegExp={'^\\d{0,3}(\\.\\d{0,2})?$'}
          className='row-with-hover-effect'
          defaultValue={
            defaultTemplate?.pedestrianLaneOccupiedMultiplier ??
            phase.pedestrianLaneOccupiedMultiplier
          }
          disabled={boundToBuiltInTemplate}
          enableTextField
          label={t(
            'CustomPhase.PhaseEditorPage.PedestrianLaneOccupiedMultiplier',
          )}
          onValueChange={(pedestrianLaneOccupiedMultiplier) => {
            if (
              !Number.isFinite(pedestrianLaneOccupiedMultiplier) ||
              pedestrianLaneOccupiedMultiplier < 0 ||
              pedestrianLaneOccupiedMultiplier > 100 ||
              pedestrianLaneOccupiedMultiplier ===
                phase.pedestrianLaneOccupiedMultiplier
            )
              return
            triggerUpdateCustomPhase(props.index, {
              ...phase,
              pedestrianLaneOccupiedMultiplier,
            })
          }}
          range={{ max: 10, min: 0.1, step: 0.1, type: 'step' }}
          value={phase.pedestrianLaneOccupiedMultiplier}
        />
        <Range
          textFieldRegExp={'^\\d{0,3}(\\.\\d{0,2})?$'}
          className='row-with-hover-effect'
          defaultValue={
            defaultTemplate?.weightedWaitingMultiplier ??
            phase.weightedWaitingMultiplier
          }
          disabled={boundToBuiltInTemplate}
          enableTextField
          label={t('CustomPhase.PhaseEditorPage.WeightedWaitingMultiplier')}
          onValueChange={(weightedWaitingMultiplier) => {
            if (
              !Number.isFinite(weightedWaitingMultiplier) ||
              weightedWaitingMultiplier < 0 ||
              weightedWaitingMultiplier > 100 ||
              weightedWaitingMultiplier === phase.weightedWaitingMultiplier
            )
              return
            triggerUpdateCustomPhase(props.index, {
              ...phase,
              weightedWaitingMultiplier,
            })
          }}
          range={{ max: 10, min: 0.1, step: 0.1, type: 'step' }}
          value={phase.weightedWaitingMultiplier}
        />
      </div>
    </PanelFoldout>
  )
}
