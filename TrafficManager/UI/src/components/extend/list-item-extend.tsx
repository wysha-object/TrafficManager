import { ModuleRegistryExtend } from 'cs2/modding'
import { Button } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import { Waypoint } from 'types/boarding-tool'
import { useGetWaypointsValue, triggerSetWaypoint } from 'cmds/boarding-tool'
import BaseCheckbox from 'components/base/base-checkbox'
import BaseTipArea from 'components/base/base-tip-area'
import { entityKey } from 'cs2/utils'

export const LineItemExtend: ModuleRegistryExtend = (CurrLineItem) => {
  return (props: any) => {
    const waypoints = useGetWaypointsValue(props.line.entity)

    return (
      <>
        <CurrLineItem {...props} />
        <div className='traffic-manager-root'>
          {waypoints?.map((waypoint) => {
            return (
              <WaypointItem
                key={entityKey(waypoint.customWaypointEntity)}
                waypoint={waypoint}
              />
            )
          })}
        </div>
      </>
    )
  }
}

const WaypointItem = (props: { waypoint: Waypoint }) => {
  const { t } = useTranslate()
  return (
    <div style={{ display: 'flex', alignItems: 'center', padding: '0 1em' }}>
      <div>{`#${props.waypoint.customWaypointEntity.index}`}</div>
      <div style={{ display: 'flex', alignItems: 'center', flex: '1' }}>
        <div style={{ flex: '1' }} />
        <BaseTipArea
          position='right-start'
          style={{ display: 'flex', alignItems: 'center' }}
          tooltip={t('LineItemExtend.LinkToNextWaypoint.Tooltip')}
        >
          <Button
            onClick={() => {
              triggerSetWaypoint({
                customWaypointEntity: props.waypoint.customWaypointEntity,
                isLinked: !props.waypoint.isLinked,
              })
            }}
            variant='icon'
          >
            <BaseCheckbox isChecked={props.waypoint.isLinked} />
          </Button>
          <div>{t('LineItemExtend.LinkToNextWaypoint')}</div>
        </BaseTipArea>
      </div>
    </div>
  )
}
