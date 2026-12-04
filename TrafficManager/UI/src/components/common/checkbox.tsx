import BaseCheckbox from 'components/base/base-checkbox'
import BaseTipArea from 'components/base/base-tip-area'
import TipIcon from 'components/icon/tip-icon'
import { HTMLAttributes, ReactNode } from 'react'

export interface CheckboxProps extends HTMLAttributes<HTMLDivElement> {
  isChecked: boolean
  label: string
  tooltip?: ReactNode
  onClick: () => void
}

export default function Checkbox(props: CheckboxProps) {
  const content = (
    <>
      <BaseCheckbox isChecked={props.isChecked} />
      <div>{props.label}</div>
    </>
  )

  return (
    <>
      {props.tooltip ? (
        <BaseTipArea
          {...props}
          onClick={props.onClick}
          position='right-start'
          style={{
            display: 'flex',
            alignItems: 'center',
            ...props.style,
          }}
          tooltip={props.tooltip}
        >
          <div style={{ display: 'flex', alignItems: 'center', flex: '1' }}>
            {content}
          </div>
          <div className='vertical-gap' />
          <TipIcon />
        </BaseTipArea>
      ) : (
        <div
          {...props}
          style={{ display: 'flex', alignItems: 'center', ...props.style }}
        >
          {content}
        </div>
      )}
    </>
  )
}
