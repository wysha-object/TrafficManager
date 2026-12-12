import TrafficLightToolSvg from 'assets/images/tool-button/traffic-light-tool.svg'
import RoadRuleToolSvg from 'assets/images/tool-button/road-rule-tool.svg'
import ForceUpdateTrafficLightsSvg from 'assets/images/tool-button/force-update-traffic-lights.svg'
import RerunPathfindingSvg from 'assets/images/tool-button/rerun-pathfinding.svg'
import RemoveResidentsAndVehiclesSvg from 'assets/images/tool-button/remove-residents-and-vehicles.svg'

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
import TitleHeaderPanel from 'components/shared/title-header-row'
import { showToolButtonBinding } from 'bindings'
import {
  triggerForceUpdateTrafficLights,
  triggerRemoveResidentsAndVehicles,
  triggerRerunPathfinding,
} from 'cmds/common'

export default function ToolButtonPage() {
  const trafficLightToolState = useGetTrafficLightToolStateValue()
  const roadRuleToolState = useGetRoadRuleToolStateValue()
  const { t } = useTranslate()

  return (
    <BasePage
      header={
        <TitleHeaderPanel
          onClose={() =>
            showToolButtonBinding.update(!showToolButtonBinding.value)
          }
          title={t('Options.SECTION[TrafficManager.TrafficManager.Mod]')}
        />
      }
    >
      <div style={{ display: 'flex', flexDirection: 'column' }}>
        <div
          style={{
            display: 'flex',
            gap: '0.5em',
            padding: '0.5em',
          }}
        >
          <BaseTipArea
            position='bottom-end'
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
              <TrafficLightToolSvg
                style={{
                  height: '30rem',
                  width: '30rem',
                }}
              />
            </Button>
          </BaseTipArea>
          <BaseTipArea
            position='bottom-end'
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
              <RoadRuleToolSvg
                style={{
                  height: '30rem',
                  width: '30rem',
                }}
              />
            </Button>
          </BaseTipArea>
        </div>
        <div className='horizontal-divider-with-gap' />
        <div
          style={{
            display: 'flex',
            gap: '0.5em',
            padding: '0.5em',
          }}
        >
          <BaseTipArea
            position='bottom-end'
            tooltip={t('ToolButton.ToolButtonPage.ForceUpdateTrafficLights')}
          >
            <Button
              onSelect={() => triggerForceUpdateTrafficLights()}
              style={{
                padding: '0.1em',
                backgroundColor: 'var(--panelColorDark)',
              }}
              variant='round'
            >
              <ForceUpdateTrafficLightsSvg
                style={{
                  height: '25rem',
                  width: '25rem',
                }}
              />
            </Button>
          </BaseTipArea>
          <BaseTipArea
            position='bottom-end'
            tooltip={t('ToolButton.ToolButtonPage.RerunPathfinding')}
          >
            <Button
              onSelect={() => triggerRerunPathfinding()}
              style={{
                padding: '0.1em',
                backgroundColor: 'var(--panelColorDark)',
              }}
              variant='round'
            >
              <RerunPathfindingSvg
                style={{
                  height: '25rem',
                  width: '25rem',
                }}
              />
            </Button>
          </BaseTipArea>
          <BaseTipArea
            position='bottom-end'
            tooltip={t('ToolButton.ToolButtonPage.RemoveResidentsAndVehicles')}
          >
            <Button
              onSelect={() => triggerRemoveResidentsAndVehicles()}
              style={{
                padding: '0.1em',
                backgroundColor: 'var(--panelColorDark)',
              }}
              variant='round'
            >
              <RemoveResidentsAndVehiclesSvg
                style={{
                  height: '25rem',
                  width: '25rem',
                }}
              />
            </Button>
          </BaseTipArea>
        </div>
      </div>
    </BasePage>
  )
}
