import {
  useGetTrafficLightToolStateValue,
  useGetTrafficLightGroupValue,
  useGetTrafficLightToolSelectedPhaseIndexValue,
} from 'cmds/traffic-light-tool'
import { entityKey } from 'cs2/utils'
import MemberListPage from './member-list-page'
import PhaseEditorPage from './phase-editor-page'
import PhaseListPage from './phase-list-page'
import { TrafficLightToolState } from 'enums/traffic-light-tool'

export default function CustomPhase() {
  const state = useGetTrafficLightToolStateValue()
  const group = useGetTrafficLightGroupValue()
  const selected = useGetTrafficLightToolSelectedPhaseIndexValue()
  const groupKey = group ? entityKey(group.entity) : ''

  if (state === TrafficLightToolState.Disabled) return null
  const editing =
    group &&
    (state === TrafficLightToolState.ChooseGroup ||
      state === TrafficLightToolState.Editing)

  return (
    <>
      <div
        style={{
          display: 'flex',
          flexDirection: 'column',
          gap: '1em',
          height: '100%',
          maxHeight: '100%',
        }}
      >
        <MemberListPage
          group={editing ? group : null}
          state={state}
        />
        {editing && (
          <PhaseListPage
            group={group}
            key={`phases:${groupKey}`}
          />
        )}
      </div>
      {editing && (
        <PhaseEditorPage
          group={group}
          key={`editor:${groupKey}-${selected >= 0 ? selected : group?.currentPhaseIndex}`}
        />
      )}
    </>
  )
}
