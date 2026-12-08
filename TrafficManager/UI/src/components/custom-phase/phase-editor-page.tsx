import {
  useGetCustomPhasesValue,
  useGetTrafficLightToolSelectedPhaseIndexValue,
  useGetTrafficLightToolStateValue,
} from 'cmds/traffic-light-tool'
import { BasePage } from 'components/base/base-page'
import { Scrollable } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import type { TrafficLightGroup } from 'types/traffic-light-tool'
import AdjustmentsSection from './mod/adjustments-section'
import StatisticsSection from './mod/statistics-section'
import TemplateSection from './mod/template-section'
import { TrafficLightToolState } from 'enums/traffic-light-tool'

export default function PhaseEditorPage(props: { group: TrafficLightGroup }) {
  const phases = useGetCustomPhasesValue()
  const selected = useGetTrafficLightToolSelectedPhaseIndexValue()
  const state = useGetTrafficLightToolStateValue()
  const { t } = useTranslate()
  const detailIndex = phases[selected]
    ? selected
    : props.group.currentPhaseIndex
  const detail = phases[detailIndex]
  if (!detail) return null

  const editing = state === TrafficLightToolState.Editing

  return (
    <BasePage
      header={
        <div
          className='row'
          style={{
            height: '100%',
            color: 'var(--textColor)',
          }}
        >
          {detail.name
            ? detail.name
            : t('Shared.TrafficLightTool.Phase', {
                'phase-number': `${detailIndex + 1}`,
              })}
        </div>
      }
      style={{
        width: 'var(--traffic-manager-right-page-width)',
      }}
    >
      <div
        style={{
          left: '0',
          top: '0',
          display: 'flex',
          backgroundColor: 'var(--sectionBackgroundColor)',
        }}
      >
        <Scrollable
          style={{ flex: 1, padding: '0.25em' }}
          trackVisibility='always'
        >
          {editing && selected === detailIndex && (
            <>
              <TemplateSection
                index={detailIndex}
                phase={detail}
              />
              <div className='horizontal-divider' />
              <AdjustmentsSection
                index={detailIndex}
                phase={detail}
              />
              <div className='horizontal-divider' />
            </>
          )}
          <StatisticsSection
            group={props.group}
            index={detailIndex}
            phase={detail}
          />
        </Scrollable>
      </div>
    </BasePage>
  )
}
