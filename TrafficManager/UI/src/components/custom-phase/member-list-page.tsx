import { Button, Scrollable } from 'cs2/ui'
import { triggerLookAt } from 'cmds/common'
import {
  triggerSetTrafficLightToolState,
  triggerUpdateTrafficLightGroup,
  useGetTrafficLightMembersValue,
} from 'cmds/traffic-light-tool'
import { BasePage } from 'components/base/base-page'
import TextInput from 'components/common/text-input'
import { entityKey } from 'cs2/utils'
import { useTranslate } from 'hooks/translate'
import type { TrafficLightGroup } from 'types/traffic-light-tool'
import { TrafficLightToolState } from 'enums/traffic-light-tool'
import TitleHeaderPanel from 'components/shared/title-header-row'
import TipPanel from 'components/shared/tip-row'

export default function MemberListPage(props: {
  group: TrafficLightGroup | null
  state: TrafficLightToolState
}) {
  const members = useGetTrafficLightMembersValue()
  const { t } = useTranslate()
  const { group, state } = props
  const adding = state === TrafficLightToolState.AddMember
  const removing = state === TrafficLightToolState.RemoveMember

  return (
    <BasePage
      header={
        <TitleHeaderPanel
          onClose={() =>
            triggerSetTrafficLightToolState(TrafficLightToolState.Disabled)
          }
          title={t('Shared.TrafficLightTool')}
        />
      }
      style={{
        flex: '0 0 auto',
        width: 'var(--traffic-manager-left-page-width)',
        backgroundColor: 'var(--panelColorNormal)',
      }}
    >
      <div
        style={{
          display: 'flex',
          flexDirection: 'column',
          padding: '0.25em',
        }}
      >
        {!group ? (
          <>
            <TipPanel
              tip={t(
                adding
                  ? 'CustomPhase.MemberListPage.SelectAddMember'
                  : removing
                    ? 'CustomPhase.MemberListPage.SelectRemoveMember'
                    : 'CustomPhase.MemberListPage.SelectGroup',
              )}
            />
            {(adding || removing) && (
              <div className='row'>
                <Button
                  onSelect={() =>
                    triggerSetTrafficLightToolState(
                      TrafficLightToolState.ChooseGroup,
                    )
                  }
                  style={{ width: '100%' }}
                  variant='flat'
                >
                  {t('Common.Back')}
                </Button>
              </div>
            )}
          </>
        ) : (
          <>
            <TextInput
              displayWhenEmpty={t('CustomPhase.MemberListPage.GroupName')}
              onValueChange={(name) =>
                triggerUpdateTrafficLightGroup({ ...group, name })
              }
              style={{ margin: '0.2em' }}
              value={group.name}
            />
            <div className='row'>{t('CustomPhase.MemberListPage.Members')}</div>
            <Scrollable style={{ flex: 1, minHeight: 0 }}>
              {members.map((member) => (
                <Button
                  className='row-with-hover-effect'
                  key={entityKey(member.entity)}
                  onSelect={() => triggerLookAt(member.position, 200)}
                  style={{
                    color: 'var(--textColor)',
                  }}
                  variant='round'
                >
                  #{member.entity.index}
                </Button>
              ))}
            </Scrollable>
            <div className='horizontal-divider-with-gap' />
            <div className='row'>
              <Button
                onSelect={() =>
                  triggerSetTrafficLightToolState(
                    TrafficLightToolState.AddMember,
                  )
                }
                style={{ width: '100%' }}
                variant='flat'
              >
                {t('Shared.TrafficLightTool.Tooltips.AddMember')}
              </Button>
            </div>
            <div className='row'>
              <Button
                onSelect={() =>
                  triggerSetTrafficLightToolState(
                    TrafficLightToolState.RemoveMember,
                  )
                }
                style={{ width: '100%' }}
                variant='flat'
              >
                {t('Shared.TrafficLightTool.Tooltips.RemoveMember')}
              </Button>
            </div>
          </>
        )}
      </div>
    </BasePage>
  )
}
