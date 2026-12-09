import 'assets/styles/index.scss'
import LogoSvg from 'assets/images/tool-button/logo.svg'
import BaseTipArea from 'components/base/base-tip-area'

import CustomPhase from 'components/custom-phase'
import LaneSignal from 'components/lane-signal'
import EdgeRulesEditor from 'components/edge-rules-editor'
import ToolButton from 'components/tool-button'
import { useValue } from 'cs2/api'
import { ModRegistrar } from 'cs2/modding'
import { Button } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import { showToolButtonBinding } from 'bindings'
import { LineItemExtend } from 'components/extend/list-item-extend'

const register: ModRegistrar = (moduleRegistry) => {
  moduleRegistry.append('GameTopRight', () => <ModButton />)
  moduleRegistry.append('Game', () => <UI />)

  moduleRegistry.extend(
    'game-ui/game/components/selected-info-panel/selected-info-sections/lines-section/lines-section.tsx',
    'LineItem',
    LineItemExtend,
  )
}

function ModButton() {
  const { t } = useTranslate()

  return (
    <div className='traffic-manager-root'>
      <BaseTipArea
        position={'bottom-start'}
        tooltip={t('Options.SECTION[TrafficManager.TrafficManager.Mod]')}
      >
        <Button
          onSelect={() =>
            showToolButtonBinding.update(!showToolButtonBinding.value)
          }
          variant='floating'
        >
          <LogoSvg style={{ height: '3em', width: '3em', padding: '-1em' }} />
        </Button>
      </BaseTipArea>
    </div>
  )
}

function UI() {
  const showToolButton = useValue(showToolButtonBinding)
  const toolSideColumn = document.querySelector('.tool-side-column_l9i')
  const toolSideColumnRect = toolSideColumn?.getBoundingClientRect()
  return (
    <div
      className='traffic-manager-root'
      style={{
        bottom: `calc(var(--infoLayoutBottom)*2+var(--toolbarHeight)*2+${toolSideColumnRect?.height}px)`,
        left: 'var(--screenPadding)',
        right: 'var(--screenPadding)',
        top: 'calc(var(--screenPadding)*2+var(--floatingToggleSize))',
        display: 'flex',
        alignItems: 'flex-start',
        justifyContent: 'space-between',
        maxHeight: '100%',
        position: 'fixed',
        zIndex: 'var(--traffic-manager-z-index-ui)',
      }}
    >
      <div
        style={{
          display: 'flex',
          alignItems: 'flex-start',
          gap: '1em',
          height: '100%',
          maxHeight: '100%',
        }}
      >
        <CustomPhase />
        <LaneSignal />
        <EdgeRulesEditor />
      </div>
      <div
        style={{
          display: 'flex',
          alignItems: 'flex-start',
          flexDirection: 'row-reverse',
          gap: '1em',
          height: '100%',
          maxHeight: '100%',
        }}
      >
        {showToolButton && <ToolButton />}
      </div>
    </div>
  )
}

export default register
