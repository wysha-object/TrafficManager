import DeleteIcon from 'assets/images/common/delete.svg'
import {
  triggerRemoveCustomPhaseTemplate,
  triggerSaveCustomPhaseTemplate,
  triggerUpdateCustomPhase,
  useGetCustomPhaseTemplatesValue,
  useGetDefaultCustomPhaseTemplateNameValue,
} from 'cmds/traffic-light-tool'
import BaseTipArea from 'components/base/base-tip-area'
import TextInput from 'components/common/text-input'
import { getModule } from 'cs2/modding'
import {
  Button,
  Dropdown,
  DropdownItem,
  DropdownToggle,
  PanelFoldout,
} from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import { useState } from 'react'
import type { CustomPhase } from 'types/traffic-light-tool'

type TemplateSectionProps = {
  phase: CustomPhase
  index: number
}

export default function TemplateSection(props: TemplateSectionProps) {
  const { t } = useTranslate()

  return (
    <PanelFoldout
      header={
        <div className='row'>
          {t('CustomPhase.PhaseEditorPage.TemplateTitle')}
        </div>
      }
      initialExpanded
    >
      <TemplateContent
        {...props}
        key={props.index}
      />
    </PanelFoldout>
  )
}

function TemplateContent(props: TemplateSectionProps) {
  const templates = useGetCustomPhaseTemplatesValue()
  const defaultName = useGetDefaultCustomPhaseTemplateNameValue()
  const [selection, setSelection] = useState('')
  const [name, setName] = useState('')
  const { t } = useTranslate()
  const selected =
    templates.find((template) => template.name === selection) ??
    templates.find((template) => template.name === defaultName) ??
    templates[0]
  const canSave = name.trim() !== '' && name !== templates[0]?.name

  const apply = (bind: boolean) => {
    if (!selected) return
    triggerUpdateCustomPhase(props.index, {
      ...props.phase,
      bindTemplate: bind ? selected.name : '',
      bindWithTemplate: bind,
      carLaneOccupiedMultiplier: selected.carLaneOccupiedMultiplier,
      maximumDuration: selected.maximumDuration,
      minimumDuration: selected.minimumDuration,
      pedestrianLaneOccupiedMultiplier:
        selected.pedestrianLaneOccupiedMultiplier,
      targetDurationMultiplier: selected.targetDurationMultiplier,
      trackLaneOccupiedMultiplier: selected.trackLaneOccupiedMultiplier,
      turnsSinceLastRunExponent: selected.turnsSinceLastRunExponent,
      weightedWaitingMultiplier: selected.weightedWaitingMultiplier,
    })
  }

  return props.phase.bindWithTemplate ? (
    <>
      <div
        className='row'
        style={{ justifyContent: 'space-between' }}
      >
        <span>{t('CustomPhase.PhaseEditorPage.TemplateBoundWith')}</span>
        <span style={{ color: 'lightgreen' }}>{props.phase.bindTemplate}</span>
      </div>
      {!templates.some(
        (template) => template.name === props.phase.bindTemplate,
      ) && (
        <>
          <div className='row'>
            {t('CustomPhase.PhaseEditorPage.TemplateMissing')}
          </div>
          <div className='row'>
            <Button
              disabled={props.phase.bindTemplate.trim() === ''}
              onSelect={() =>
                triggerSaveCustomPhaseTemplate({
                  ...props.phase,
                  bindTemplate: props.phase.bindTemplate,
                })
              }
              style={{ width: '100%' }}
              variant='flat'
            >
              {t('Common.SaveAndBind')}
            </Button>
          </div>
        </>
      )}
      <div className='row'>
        <Button
          onSelect={() =>
            triggerUpdateCustomPhase(props.index, {
              ...props.phase,
              bindTemplate: '',
              bindWithTemplate: false,
            })
          }
          style={{ width: '100%' }}
          variant='flat'
        >
          {t('CustomPhase.PhaseEditorPage.TemplateUnbind')}
        </Button>
      </div>
    </>
  ) : (
    <>
      <div
        className='row-with-hover-effect'
        style={{ alignItems: 'stretch', flexDirection: 'column', gap: '0.3em' }}
      >
        <Dropdown
          content={templates.map((template, templateIndex) => (
            <div
              key={template.name}
              style={{ display: 'flex' }}
            >
              <div style={{ flex: '1' }}>
                <DropdownItem
                  onChange={setSelection}
                  value={template.name}
                >
                  {template.name}
                </DropdownItem>
              </div>
              {templateIndex > 0 && (
                <BaseTipArea
                  position='right'
                  style={{ display: 'flex' }}
                  tooltip={t('CustomPhase.PhaseEditorPage.TemplateDelete')}
                >
                  <Button
                    onSelect={() =>
                      triggerRemoveCustomPhaseTemplate(template.name)
                    }
                    style={{
                      display: 'flex',
                      alignItems: 'center',
                      padding: '0 0.7em',
                      borderRadius: '0',
                    }}
                    variant='round'
                  >
                    <DeleteIcon />
                  </Button>
                </BaseTipArea>
              )}
            </div>
          ))}
          theme={getModule(
            'game-ui/menu/themes/dropdown.module.scss',
            'classes',
          )}
        >
          <DropdownToggle style={{ width: '100%' }}>
            {selected?.name}
          </DropdownToggle>
        </Dropdown>
        <div style={{ display: 'flex', gap: '1em' }}>
          <Button
            disabled={!selected}
            onSelect={() => apply(false)}
            style={{ flex: '1 1 0' }}
            variant='flat'
          >
            {t('Common.Apply')}
          </Button>
          <Button
            disabled={!selected}
            onSelect={() => apply(true)}
            style={{ flex: '1 1 0' }}
            variant='flat'
          >
            {t('Common.ApplyAndBind')}
          </Button>
        </div>
      </div>
      <div className='horizontal-gap' />
      <div
        className='row-with-hover-effect'
        style={{ alignItems: 'stretch', flexDirection: 'column', gap: '0.3em' }}
      >
        <TextInput
          displayWhenEmpty={t('CustomPhase.PhaseEditorPage.TemplateName')}
          onValueChange={setName}
          value={name}
        />
        <div style={{ display: 'flex', gap: '1em' }}>
          <Button
            disabled={!canSave}
            onSelect={() =>
              triggerSaveCustomPhaseTemplate({
                ...props.phase,
                bindTemplate: name,
              })
            }
            style={{ flex: '1 1 0' }}
            variant='flat'
          >
            {t('Common.Save')}
          </Button>
          <Button
            disabled={!canSave}
            onSelect={() => {
              triggerSaveCustomPhaseTemplate({
                ...props.phase,
                bindTemplate: name,
              })
              triggerUpdateCustomPhase(props.index, {
                ...props.phase,
                bindTemplate: name,
                bindWithTemplate: true,
              })
            }}
            style={{ flex: '1 1 0' }}
            variant='flat'
          >
            {t('Common.SaveAndBind')}
          </Button>
        </div>
      </div>
    </>
  )
}
