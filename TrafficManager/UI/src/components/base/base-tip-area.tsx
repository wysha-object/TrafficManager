import {
  CSSProperties,
  HTMLAttributes,
  useCallback,
  useEffect,
  useRef,
  useState,
} from 'react'
import { createPortal } from 'react-dom'

export interface BaseTipAreaProps extends HTMLAttributes<HTMLDivElement> {
  position:
    | 'top-end'
    | 'right'
    | 'right-start'
    | 'bottom'
    | 'bottom-start'
    | 'bottom-end'
  tooltip: React.ReactNode
}

export default function BaseTipArea(props: BaseTipAreaProps) {
  const containerRef = useRef<HTMLDivElement>(null)
  const [show, setShow] = useState(false)
  const [tooltipStyle, setTooltipStyle] = useState<CSSProperties>({})

  const showTooltip = useCallback(() => {
    if (containerRef.current && !show) {
      const element = containerRef.current
      const rect = element.getBoundingClientRect()
      if (props.position == 'top-end') {
        setTooltipStyle({
          bottom: window.innerHeight - rect.top,
          right: window.innerWidth - rect.right,
          marginBottom: '0.25em',
        })
      } else if (props.position == 'right') {
        setTooltipStyle({
          left: rect.right,
          top: rect.top + rect.height / 2,
          marginLeft: '0.25em',
          transform: 'translate(0, -50%)',
        })
      } else if (props.position == 'right-start') {
        setTooltipStyle({
          left: rect.right,
          top: rect.top,
          marginLeft: '0.25em',
        })
      } else if (props.position == 'bottom') {
        setTooltipStyle({
          left: rect.left + rect.width / 2,
          top: rect.bottom,
          marginTop: '0.25em',
          transform: 'translate(-50%, 0)',
        })
      } else if (props.position == 'bottom-start') {
        setTooltipStyle({
          left: rect.left,
          top: rect.bottom,
          marginTop: '0.25em',
        })
      } else if (props.position == 'bottom-end') {
        setTooltipStyle({
          right: window.innerWidth - rect.right,
          top: rect.bottom,
          marginTop: '0.25em',
        })
      }
      setShow(true)
    }
  }, [containerRef, show, props.position])

  const hideTooltip = useCallback(() => {
    setShow(false)
  }, [])

  // Workaround for mouseleave not firing reliably
  useEffect(() => {
    if (containerRef.current && show) {
      const mouseMoveHandler = (e: MouseEvent) => {
        if (containerRef.current) {
          const rect = containerRef.current.getBoundingClientRect()
          const isOutsideHeader =
            e.clientX < rect.left ||
            e.clientX > rect.right ||
            e.clientY < rect.top ||
            e.clientY > rect.bottom
          if (isOutsideHeader) {
            hideTooltip()
          }
        }
      }
      document.body.addEventListener('mousemove', mouseMoveHandler)
      return () =>
        document.body.removeEventListener('mousemove', mouseMoveHandler)
    }
  }, [containerRef, show, hideTooltip])

  return (
    <>
      <div
        onMouseEnter={showTooltip}
        ref={containerRef}
        {...props}
      >
        {props.children}
      </div>
      {show &&
        createPortal(
          <div
            style={{
              maxWidth: '30vw',
              margin: 0,
              padding: '0.5em 0.5em',
              color: 'var(--textColorDim)',
              fontSize: 'var(--fontSizeS)',
              textAlign: 'center',
              backgroundColor: 'var(--tooltipColor)',
              borderRadius: '0.3em',
              filter: 'var(--tooltipFilter)',
              position: 'fixed',
              zIndex: 'var(--traffic-manager-z-index-tooltip)',
              ...tooltipStyle,
            }}
          >
            {props.tooltip}
          </div>,
          document.body,
        )}
    </>
  )
}
