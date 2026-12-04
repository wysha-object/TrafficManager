import {
  TrafficLightToolState,
  triggerSetTrafficLightToolState,
} from 'cmds/traffic-light-tool'
import CloseIcon from 'assets/images/common/close.svg'
import { BasePage } from 'components/base/base-page'
import { Button } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'

export default function SelectionPage(props: { state: TrafficLightToolState }) {
  const { t } = useTranslate()
  const adding = props.state === TrafficLightToolState.AddMember
  const removing = props.state === TrafficLightToolState.RemoveMember

  return (
    <BasePage
      header={
        <div
          className='row'
          style={{ justifyContent: 'flex-end', height: '100%' }}
        >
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
      style={{ width: '20em' }}
    >
      <div
        className='row'
        style={{
          justifyContent: 'center',
          padding: '1em',
          textAlign: 'center',
        }}
      >
        {t(
          adding
            ? 'CustomPhase.SelectionPage.SelectAddMember'
            : removing
              ? 'CustomPhase.SelectionPage.SelectRemoveMember'
              : 'CustomPhase.SelectionPage.SelectGroup',
        )}
      </div>
      {(adding || removing) && (
        <div className='row'>
          <Button
            onSelect={() =>
              triggerSetTrafficLightToolState(TrafficLightToolState.ChooseGroup)
            }
            style={{ width: '100%' }}
            variant='flat'
          >
            {t('Common.Back')}
          </Button>
        </div>
      )}
    </BasePage>
  )
}
