import DeleteIcon from 'assets/images/common/delete.svg'

import { triggerLookAt } from 'cmds/common'
import {
  triggerClearRoadRuleToolSelectedEdges,
  triggerSetRoadRuleToolState,
  useGetRoadRuleToolEdgesValue,
} from 'cmds/road-rule-tool'
import { BasePage } from 'components/base/base-page'
import BaseTipArea from 'components/base/base-tip-area'
import TipPanel from 'components/shared/tip-row'
import TitleHeaderPanel from 'components/shared/title-header-row'
import { Button, Scrollable } from 'cs2/ui'
import { entityKey } from 'cs2/utils'
import { RoadRuleToolState } from 'enums/road-rule-tool'
import { useTranslate } from 'hooks/translate'

export default function EdgeListPage() {
  const edges = useGetRoadRuleToolEdgesValue()
  const { t } = useTranslate()
  const choosing = edges.length === 0

  return (
    <BasePage
      contentStyle={{
        display: 'flex',
        flexDirection: 'column',
        minHeight: 0,
      }}
      footer={
        !choosing && (
          <div
            style={{
              display: 'flex',
              alignItems: 'center',
              height: '100%',
              padding: '0.2em 1em 0',
            }}
          >
            <span style={{ flex: 1 }}>
              {t('EdgeRulesEditor.EdgeListPage.SelectedEdgeCount', {
                count: `${edges.length}`,
              })}
            </span>
            <BaseTipArea
              position='bottom'
              tooltip={t('EdgeRulesEditor.EdgeListPage.ClearSelection')}
            >
              <Button
                onSelect={triggerClearRoadRuleToolSelectedEdges}
                variant='round'
              >
                <DeleteIcon />
              </Button>
            </BaseTipArea>
          </div>
        )
      }
      footerStyle={{ height: '2em' }}
      header={
        <TitleHeaderPanel
          onClose={() =>
            triggerSetRoadRuleToolState(RoadRuleToolState.Disabled)
          }
          title={t('EdgeRulesEditor.EdgeListPage.Title')}
        />
      }
      style={{
        width: 'var(--traffic-manager-left-page-width)',
        backgroundColor: 'var(--panelColorNormal)',
      }}
    >
      <div
        style={{
          display: 'flex',
          flex: '1 1 auto',
          flexDirection: 'column',
        }}
      >
        {choosing ? (
          <TipPanel tip={t('EdgeRulesEditor.EdgeListPage.SelectEdge')} />
        ) : (
          <Scrollable style={{ flex: 1, minHeight: 0 }}>
            {edges.map((edge) => (
              <div
                className='row-with-hover-effect'
                key={entityKey(edge.edgeEntity)}
                onClick={() => triggerLookAt(edge.position, 200)}
              >
                {t('EdgeRulesEditor.EdgeListPage.EdgeEntity', {
                  'entity-index': `${edge.edgeEntity.index}`,
                })}
              </div>
            ))}
          </Scrollable>
        )}
      </div>
    </BasePage>
  )
}
