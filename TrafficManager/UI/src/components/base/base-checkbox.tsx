import { HTMLAttributes } from 'react'

export interface BaseCheckboxProps extends HTMLAttributes<HTMLDivElement> {
  isChecked: boolean
}

export default function BaseCheckbox(props: BaseCheckboxProps) {
  return (
    <div
      {...props}
      style={{
        height: '1.2em',
        width: '1.2em',
        margin: '0.2em',
        padding: '0.1em',
        borderRadius: '0.2em',
        borderStyle: 'solid',
        borderWidth: '0.1em',
        borderBottomColor: 'var(--textColorDimmer)',
        borderLeftColor: 'var(--textColorDimmer)',
        borderRightColor: 'var(--textColorDimmer)',
        borderTopColor: 'var(--textColorDimmer)',
        ...props.style,
      }}
    >
      <div
        style={{
          height: '100%',
          width: '100%',
          backgroundColor: 'var(--textColor)',
          maskImage: 'url(Media/Glyphs/Checkmark.svg)',
          maskSize: '100% auto',
          opacity: props.isChecked ? 1 : 0,
        }}
      />
    </div>
  )
}
