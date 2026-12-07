import TrafficLightToolIcon from './mod/traffic-light-tool-icon'
import RoadRuleToolIcon from './mod/road-rule-tool-icon'

import {
  triggerSetRoadRuleToolState,
  useGetRoadRuleToolStateValue,
} from 'cmds/road-rule-tool'
import {
  triggerSetTrafficLightToolState,
  useGetTrafficLightToolStateValue,
} from 'cmds/traffic-light-tool'
import { BasePage } from 'components/base/base-page'
import BaseTipArea from 'components/base/base-tip-area'
import { Button } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import { TrafficLightToolState } from 'enums/traffic-light-tool'
import { RoadRuleToolState } from 'enums/road-rule-tool'

export default function ToolButtonPage() {
  const trafficLightToolState = useGetTrafficLightToolStateValue()
  const roadRuleToolState = useGetRoadRuleToolStateValue()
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
                padding: '0.1em',
                backgroundColor: 'var(--panelColorDark)',
              }}
              variant='round'
            >
              <TrafficLightToolIcon />
            </Button>
          </BaseTipArea>
          <BaseTipArea
            position='bottom-start'
            tooltip={t('Shared.RoadRuleTool')}
          >
            <Button
              onSelect={() =>
                triggerSetRoadRuleToolState(
                  roadRuleToolState === RoadRuleToolState.Disabled
                    ? RoadRuleToolState.EditLaneGroup
                    : RoadRuleToolState.Disabled,
                )
              }
              style={{
                padding: '0.1em',
                backgroundColor: 'var(--panelColorDark)',
              }}
              variant='round'
            >
              <RoadRuleToolIcon />
            </Button>
          </BaseTipArea>
        </div>
      </div>
    </BasePage>
  )
}
