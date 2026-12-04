import { Button, Scrollable } from 'cs2/ui'
import CloseIcon from 'assets/images/common/close.svg'
import { triggerLookAt } from 'cmds/common'
import {
  TrafficLightToolState,
  triggerSetTrafficLightToolState,
  triggerUpdateTrafficLightGroup,
  useGetTrafficLightMembersValue,
} from 'cmds/traffic-light-tool'
import { BasePage } from 'components/base/base-page'
import TextInput from 'components/common/text-input'
import { entityKey } from 'cs2/utils'
import { useTranslate } from 'hooks/translate'
import type { TrafficLightGroup } from 'types/traffic-light-tool'

export default function MemberListPage(props: { group: TrafficLightGroup }) {
  const members = useGetTrafficLightMembersValue()
  const { t } = useTranslate()

  return (
    <BasePage
      header={
        <div
          className='row'
          style={{
            justifyContent: 'space-between',
            height: '100%',
          }}
        >
          <span>{t('Shared.TrafficLightTool')}</span>
          <Button
            onSelect={() =>
              triggerSetTrafficLightToolState(TrafficLightToolState.Disabled)
            }
            variant='round'
          >
            <CloseIcon />
          </Button>
        </div>
      }
    >
      <div
        style={{
          display: 'flex',
          flexDirection: 'column',
          padding: '0.25em',
          backgroundColor: 'var(--panelColorNormal)',
        }}
      >
        <TextInput
          displayWhenEmpty={t('CustomPhase.MemberListPage.GroupName')}
          onValueChange={(name) =>
            triggerUpdateTrafficLightGroup({ ...props.group, name })
          }
          style={{ margin: '0.2em' }}
          value={props.group.name}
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
              triggerSetTrafficLightToolState(TrafficLightToolState.AddMember)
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
      </div>
    </BasePage>
  )
}
