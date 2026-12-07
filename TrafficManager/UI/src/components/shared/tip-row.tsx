import { HTMLAttributes } from 'react'

export interface TitleHeaderPanelProps extends HTMLAttributes<HTMLDivElement> {
  tip: string
}

export default function TipPanel(props: TitleHeaderPanelProps) {
  return (
    <div
      className='row'
      style={{
        justifyContent: 'center',
        padding: '1em',
        textAlign: 'center',
      }}
    >
      {props.tip}
    </div>
  )
}
