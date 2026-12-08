import CloseIcon from 'assets/images/common/close.svg'

import { Button } from 'cs2/ui'
import { HTMLAttributes } from 'react'

export interface TitleHeaderPanelProps extends HTMLAttributes<HTMLDivElement> {
  title: string
  onClose: () => void
}

export default function TitleHeaderPanel(props: TitleHeaderPanelProps) {
  return (
    <div
      className='row'
      style={{
        gap: '1em',
        justifyContent: 'space-between',
        height: '2em',
      }}
    >
      <span>{props.title}</span>
      <Button
        onSelect={props.onClose}
        variant='round'
      >
        <CloseIcon />
      </Button>
    </div>
  )
}
