import CheckIcon from 'assets/images/common/check.svg'
import ChevronDownIcon from 'assets/images/common/chevron-down.svg'
import ChevronUpIcon from 'assets/images/common/chevron-up.svg'
import CopyIcon from 'assets/images/common/copy.svg'
import DeleteIcon from 'assets/images/common/delete.svg'
import LinkOffIcon from 'assets/images/common/link-off.svg'
import LinkOnIcon from 'assets/images/common/link-on.svg'
import OutlinedCircleIcon from 'assets/images/common/outlined-circle.svg'
import SolidCircleIcon from 'assets/images/common/solid-circle.svg'
import TuneIcon from 'assets/images/common/tune.svg'
import VisibilityOnIcon from 'assets/images/common/visibility-on.svg'
import VisibilityOffIcon from 'assets/images/common/visibility-off.svg'
import {
  triggerAddCustomPhase,
  triggerCopyCustomPhase,
  triggerRemoveCustomPhase,
  triggerSetTrafficLightToolSelectedPhaseIndex,
  triggerSetTrafficLightToolState,
  triggerSwapCustomPhases,
  triggerUpdateCustomPhase,
  triggerUpdateTrafficLightGroup,
  useGetCustomPhasesValue,
  useGetTrafficLightToolSelectedPhaseIndexValue,
  useGetTrafficLightToolStateValue,
} from 'cmds/traffic-light-tool'
import { BasePage } from 'components/base/base-page'
import BaseTipArea from 'components/base/base-tip-area'
import TextInput from 'components/common/text-input'
import { Button, Scrollable } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import { useState } from 'react'
import type { TrafficLightGroup } from 'types/traffic-light-tool'
import { TrafficLightToolState } from 'enums/traffic-light-tool'

export default function PhaseListPage(props: { group: TrafficLightGroup }) {
  const phases = useGetCustomPhasesValue()
  const selected = useGetTrafficLightToolSelectedPhaseIndexValue()
  const state = useGetTrafficLightToolStateValue()
  const { currentPhaseIndex: current, manualPhaseIndex: manual } = props.group
  const [manualControl, setManualControl] = useState(false)
  const { t } = useTranslate()
  const editing = state === TrafficLightToolState.Editing

  const select = (index: number, edit = false) => {
    triggerSetTrafficLightToolSelectedPhaseIndex(index)
    triggerSetTrafficLightToolState(
      edit ? TrafficLightToolState.Editing : TrafficLightToolState.ChooseGroup,
    )
  }

  return (
    <BasePage
      style={{
        width: 'var(--traffic-manager-left-page-width)',
      }}
    >
      <div
        style={{
          flexDirection: 'column',
          minHeight: 0,
          padding: '0.25em',
          backgroundColor: 'var(--panelColorNormal)',
        }}
      >
        <Scrollable style={{ flex: 1, minHeight: 0 }}>
          {manualControl ? (
            <>
              <div className='row'>
                {t('Shared.TrafficLightTool.ManualControl')}
              </div>
              {phases.map((phase, index) => (
                <Button
                  className='row'
                  key={index}
                  onSelect={() =>
                    triggerUpdateTrafficLightGroup({
                      ...props.group,
                      manualPhaseIndex: index,
                    })
                  }
                  style={{
                    justifyContent: 'flex-start',
                    color: 'var(--textColorDim)',
                  }}
                  variant='round'
                >
                  {manual === index ? (
                    <SolidCircleIcon />
                  ) : (
                    <OutlinedCircleIcon />
                  )}
                  <span style={{ marginLeft: '0.5em' }}>
                    {phase.name ||
                      t('Shared.TrafficLightTool.Phase', {
                        'phase-number': `${index + 1}`,
                      })}
                  </span>
                </Button>
              ))}
            </>
          ) : (
            phases.map((phase, index) => {
              const focused = selected === index
              return (
                <div key={index}>
                  <div
                    className='row'
                    style={{ padding: '0.25em' }}
                  >
                    <div style={{ width: '1em', paddingLeft: '0.3em' }}>
                      {current === index && (
                        <SolidCircleIcon
                          style={{
                            height: '0.3em',
                            width: '0.3em',
                            fill: 'lightgreen',
                          }}
                        />
                      )}
                    </div>
                    <TextInput
                      displayWhenEmpty={t('Shared.TrafficLightTool.Phase', {
                        'phase-number': `${index + 1}`,
                      })}
                      onValueChange={(name) => {
                        if (name !== phase.name)
                          triggerUpdateCustomPhase(index, { ...phase, name })
                      }}
                      style={{
                        width: '6em',
                        color: focused
                          ? 'var(--textColor)'
                          : 'var(--textColorDim)',
                      }}
                      value={phase.name}
                    />
                    <div
                      style={{
                        display: 'flex',
                        flex: 1,
                        justifyContent: 'flex-end',
                      }}
                    >
                      {focused && editing ? (
                        <>
                          <BaseTipArea
                            position='bottom'
                            tooltip={t('CustomPhase.PhaseListPage.Delete')}
                          >
                            <Button
                              onSelect={() => {
                                triggerRemoveCustomPhase(index)
                                select(-1)
                              }}
                              variant='round'
                            >
                              <DeleteIcon />
                            </Button>
                          </BaseTipArea>
                          <BaseTipArea
                            position='bottom'
                            tooltip={t('Common.Confirm')}
                          >
                            <Button
                              onSelect={() => select(-1)}
                              variant='round'
                            >
                              <CheckIcon />
                            </Button>
                          </BaseTipArea>
                          <BaseTipArea
                            position='bottom'
                            tooltip={t('Common.MoveUp')}
                          >
                            <Button
                              disabled={index === 0}
                              onSelect={() =>
                                triggerSwapCustomPhases(index, index - 1)
                              }
                              variant='round'
                            >
                              <ChevronUpIcon />
                            </Button>
                          </BaseTipArea>
                          <BaseTipArea
                            position='bottom'
                            tooltip={t('Common.MoveDown')}
                          >
                            <Button
                              disabled={index === phases.length - 1}
                              onSelect={() =>
                                triggerSwapCustomPhases(index, index + 1)
                              }
                              variant='round'
                            >
                              <ChevronDownIcon />
                            </Button>
                          </BaseTipArea>
                        </>
                      ) : (
                        <>
                          <BaseTipArea
                            position='bottom'
                            tooltip={t(
                              focused
                                ? 'CustomPhase.PhaseListPage.Hide'
                                : 'CustomPhase.PhaseListPage.View',
                            )}
                          >
                            <Button
                              onSelect={() => select(focused ? -1 : index)}
                              variant='round'
                            >
                              {focused ? (
                                <VisibilityOffIcon />
                              ) : (
                                <VisibilityOnIcon />
                              )}
                            </Button>
                          </BaseTipArea>
                          <BaseTipArea
                            position='bottom'
                            tooltip={t('Common.Edit')}
                          >
                            <Button
                              onSelect={() => select(index, true)}
                              variant='round'
                            >
                              <TuneIcon />
                            </Button>
                          </BaseTipArea>
                          <BaseTipArea
                            position='bottom'
                            tooltip={t('CustomPhase.PhaseListPage.Copy')}
                          >
                            <Button
                              disabled={phases.length >= 16}
                              onSelect={() => {
                                triggerCopyCustomPhase(index)
                                triggerSetTrafficLightToolState(
                                  TrafficLightToolState.ChooseGroup,
                                )
                              }}
                              variant='round'
                            >
                              <CopyIcon />
                            </Button>
                          </BaseTipArea>
                        </>
                      )}
                    </div>
                  </div>
                  <div style={{ display: 'flex', alignItems: 'center' }}>
                    <div style={{ flex: 1 }}>
                      {!phase.linkedWithNextPhase && (
                        <div className='horizontal-divider' />
                      )}
                    </div>
                    <BaseTipArea
                      position='bottom-start'
                      tooltip={t(
                        phase.linkedWithNextPhase
                          ? 'CustomPhase.PhaseListPage.Unlink.Tooltip'
                          : 'CustomPhase.PhaseListPage.Link.Tooltip',
                      )}
                    >
                      <Button
                        onSelect={() =>
                          triggerUpdateCustomPhase(index, {
                            ...phase,
                            linkedWithNextPhase: !phase.linkedWithNextPhase,
                          })
                        }
                        variant='round'
                      >
                        {phase.linkedWithNextPhase ? (
                          <LinkOnIcon />
                        ) : (
                          <LinkOffIcon />
                        )}
                      </Button>
                    </BaseTipArea>
                    <div style={{ flex: 1 }}>
                      {!phase.linkedWithNextPhase && (
                        <div className='horizontal-divider' />
                      )}
                    </div>
                  </div>
                </div>
              )
            })
          )}
        </Scrollable>
        {manualControl ? (
          <>
            <div className='horizontal-divider-with-gap' />
            <div className='row'>
              <Button
                onSelect={() => {
                  triggerUpdateTrafficLightGroup({
                    ...props.group,
                    manualPhaseIndex: -1,
                  })
                  setManualControl(false)
                }}
                style={{ width: '100%' }}
                variant='flat'
              >
                {t('Common.Back')}
              </Button>
            </div>
          </>
        ) : (
          <>
            {phases.length > 0 && (
              <>
                <div className='horizontal-divider-with-gap' />
                <div className='row'>
                  <Button
                    onSelect={() => {
                      select(-1)
                      setManualControl(true)
                    }}
                    style={{ width: '100%' }}
                    variant='flat'
                  >
                    {t('Shared.TrafficLightTool.ManualControl')}
                  </Button>
                </div>
              </>
            )}
            {phases.length < 16 && (
              <div className='row'>
                <Button
                  onSelect={triggerAddCustomPhase}
                  style={{ width: '100%' }}
                  variant='flat'
                >
                  {t('CustomPhase.PhaseListPage.Add')}
                </Button>
              </div>
            )}
          </>
        )}
      </div>
    </BasePage>
  )
}
