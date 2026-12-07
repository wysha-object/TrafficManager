import React, { forwardRef, HTMLAttributes } from 'react'

export interface BasePageProps extends HTMLAttributes<HTMLDivElement> {
  header?: React.ReactNode
  headerStyle?: React.CSSProperties
  footer?: React.ReactNode
  footerStyle?: React.CSSProperties
  children?: React.ReactNode
  contentStyle?: React.CSSProperties
}

export const BasePage = forwardRef<HTMLDivElement, BasePageProps>(
  function BasePage(props, ref) {
    const {
      children,
      contentStyle,
      footer,
      footerStyle,
      header,
      headerStyle,
      ...rootProps
    } = props
    return (
      <div
        ref={ref}
        {...rootProps}
        className={`backdrop-blur ${props.className ?? ''}`}
        style={{
          display: 'flex',
          overflow: 'hidden',
          flexDirection: 'column',
          maxHeight: '100%',
          color: 'var(--textColor)',
          backgroundImage:
            'linear-gradient( var(--panelGradientStart) , var(--panelGradientEnd) )',
          borderRadius: '0.5em',
          pointerEvents: 'auto',
          ...props.style,
        }}
      >
        {props.header && (
          <div
            style={{
              height: '2.5em',
              color: 'var(--accentColorNormal)',
              backgroundColor: 'var(--panelColorDark)',
              ...props.headerStyle,
            }}
          >
            {props.header}
          </div>
        )}
        {props.children && (
          <div style={{ flex: '1 1 auto', ...contentStyle }}>
            {props.children}
          </div>
        )}
        {props.footer && (
          <div
            style={{
              height: '2.5em',
              backgroundColor: 'var(--panelColorDark)',
              ...props.footerStyle,
            }}
          >
            {props.footer}
          </div>
        )}
      </div>
    )
  },
)
