import {
  TrafficLightToolState,
  triggerSetTrafficLightToolState,
  useGetTrafficLightToolStateValue,
} from 'cmds/traffic-light-tool'
import { BasePage } from 'components/base/base-page'
import BaseTipArea from 'components/base/base-tip-area'
import { Button } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import TrafficLightToolIcon from './mod/traffic-light-tool-icon'

export default function ToolButton() {
  const trafficLightToolState = useGetTrafficLightToolStateValue()
  const { t } = useTranslate()

  return (
    <BasePage
      header={
        <div
          style={{
            display: 'flex',
            alignItems: 'center',
            justifyContent: 'center',
            height: '100%',
          }}
        >
          {t('Options.SECTION[TrafficManager.TrafficManager.Mod]')}
        </div>
      }
      style={{
        width: '10em',
      }}
    >
      <div>
        <div
          style={{
            display: 'flex',
            gap: '0.5em',
            padding: '0.5em',
          }}
        >
          <BaseTipArea
            position='bottom-start'
            tooltip={t('Shared.TrafficLightTool')}
          >
            <Button
              onSelect={() => {
                if (trafficLightToolState !== TrafficLightToolState.Disabled) {
                  triggerSetTrafficLightToolState(
                    TrafficLightToolState.Disabled,
                  )
                } else {
                  triggerSetTrafficLightToolState(
                    TrafficLightToolState.ChooseGroup,
                  )
                }
              }}
              style={{
                backgroundColor: 'var(--panelColorDark)',
              }}
              variant='round'
            >
              <TrafficLightToolIcon />
            </Button>
          </BaseTipArea>
        </div>
      </div>
    </BasePage>
  )
}
