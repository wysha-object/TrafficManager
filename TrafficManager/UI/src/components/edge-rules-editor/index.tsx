import { useGetRoadRuleToolStateValue } from 'cmds/road-rule-tool'
import EdgeListPage from './edge-list-page'
import RulesEditorPage from './rules-editor-page'
import { RoadRuleToolState } from 'enums/road-rule-tool'

export default function EdgeRulesEditor() {
  const state = useGetRoadRuleToolStateValue()
  if (state === RoadRuleToolState.Disabled) return null

  return (
    <div
      style={{
        display: 'flex',
        alignItems: 'flex-start',
        gap: '0.6em',
        maxHeight: '100%',
      }}
    >
      <EdgeListPage />
      <RulesEditorPage />
    </div>
  )
}
