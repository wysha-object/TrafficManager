import {
  TrafficLightToolState,
  useGetTrafficLightToolStateValue,
  useGetTrafficLightGroupValue,
  useGetTrafficLightToolSelectedPhaseIndexValue,
} from 'cmds/traffic-light-tool'
import { entityKey } from 'cs2/utils'
import MemberListPage from './member-list-page'
import PhaseEditorPage from './phase-editor-page'
import PhaseListPage from './phase-list-page'
import SelectionPage from './selection-page'

export default function CustomPhase() {
  const state = useGetTrafficLightToolStateValue()
  const group = useGetTrafficLightGroupValue()
  const selected = useGetTrafficLightToolSelectedPhaseIndexValue()
  const groupKey = group ? entityKey(group.entity) : ''

  if (state === TrafficLightToolState.Disabled) return null

  return (
    <>
      {group &&
      (state === TrafficLightToolState.ChooseGroup ||
        state === TrafficLightToolState.Editing) ? (
        <>
          <div
            style={{
              display: 'flex',
              alignItems: 'stretch',
              flexDirection: 'column',
              gap: '1em',
              height: '100%',
              maxHeight: '100%',
              width: '16em',
            }}
          >
            <MemberListPage group={group} key={`members:${groupKey}`} />
            <PhaseListPage group={group} key={`phases:${groupKey}`} />
          </div>
          <PhaseEditorPage
            group={group}
            key={`editor:${groupKey}-${selected >= 0 ? selected : group?.currentPhaseIndex}`}
          />
        </>
      ) : (
        <SelectionPage state={state} />
      )}
    </>
  )
}
