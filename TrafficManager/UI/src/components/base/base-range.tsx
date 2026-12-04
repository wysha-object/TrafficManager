import { HTMLAttributes, useCallback, useEffect, useRef, useState } from 'react'
import styled from 'styled-components'

export interface BaseRangeProps extends HTMLAttributes<HTMLDivElement> {
  disabled?: boolean
  range: ValueRange
  value: number
  onValueChange?: (value: number) => void
  onValueUpdate?: (value: number) => void
}

export type ValueRange =
  | {
      type: 'step'
      min: number
      max: number
      step: number
    }
  | {
      type: 'list'
      list: number[]
    }

export default function BaseRange(props: BaseRangeProps) {
  const [dragging, setDragging] = useState(false)
  const [value, setValue] = useState(0)
  const sliderRef = useRef<HTMLDivElement>(null)

  const getNewValue = useCallback(
    (clientX: number) => {
      let sliderLeft = 0
      let sliderWidth = 0
      if (sliderRef.current) {
        const rect = sliderRef.current.getBoundingClientRect()
        sliderLeft = rect.left
        sliderWidth = rect.right - rect.left
      }
      let newValue = 0
      switch (props.range.type) {
        case 'step':
          newValue =
            Math.round(
              (((clientX - sliderLeft) / sliderWidth) *
                (props.range.max - props.range.min)) /
                props.range.step,
            ) *
              props.range.step +
            props.range.min
          if (newValue < props.range.min) {
            newValue = props.range.min
          }
          if (newValue > props.range.max) {
            newValue = props.range.max
          }
          break
        case 'list':
          let list = props.range.list.sort((a, b) => a - b)
          newValue =
            ((clientX - sliderLeft) / sliderWidth) *
              (list[list.length - 1] - list[0]) +
            list[0]
          newValue = list.reduce((prev, curr) =>
            Math.abs(curr - newValue) < Math.abs(prev - newValue) ? curr : prev,
          )
          break
      }
      return newValue
    },
    [JSON.stringify(props.range)],
  )

  const mouseDownHandler = (_event: React.MouseEvent<HTMLElement>) => {
    if (props.disabled) {
      return
    }
    setDragging(true)
  }
  const mouseUpHandler = useCallback(
    (event: MouseEvent) => {
      const newValue = getNewValue(event.clientX)
      setValue(newValue)
      setDragging(false)
      if (props.onValueChange) {
        props.onValueChange(newValue)
      }
    },
    [props, getNewValue],
  )
  const mouseMoveHandler = useCallback(
    (event: MouseEvent) => {
      const newValue = getNewValue(event.clientX)
      setValue(newValue)
      if (props.onValueUpdate) {
        props.onValueUpdate(newValue)
      }
    },
    [props, getNewValue],
  )

  useEffect(() => {
    if (dragging) {
      document.body.addEventListener('mouseup', mouseUpHandler)
      document.body.addEventListener('mousemove', mouseMoveHandler)
      return () => {
        document.body.removeEventListener('mouseup', mouseUpHandler)
        document.body.removeEventListener('mousemove', mouseMoveHandler)
      }
    }
  }, [dragging, mouseMoveHandler, mouseUpHandler])

  useEffect(() => {
    if (!dragging) {
      let min
      let max
      switch (props.range.type) {
        case 'step':
          min = props.range.min
          max = props.range.max
          break
        case 'list':
          min = Math.min(...props.range.list)
          max = Math.max(...props.range.list)
          break
      }
      if (props.value < min || isNaN(props.value)) {
        setValue(min)
      } else if (props.value > max) {
        setValue(max)
      } else {
        setValue(props.value)
      }
    }
  }, [props.value, JSON.stringify(props.range), dragging])

  let min
  let max
  switch (props.range.type) {
    case 'step':
      min = props.range.min
      max = props.range.max
      break
    case 'list':
      min = Math.min(...props.range.list)
      max = Math.max(...props.range.list)
      break
  }
  const sliderValue = ((value - min) / (max - min)) * 100

  return (
    <div
      {...props}
      onMouseDown={mouseDownHandler}
      style={{
        width: '100%',
        padding: '0.25em 0',
        ...props.style,
      }}
    >
      <div
        ref={sliderRef}
        style={{
          display: 'flex',
          alignItems: 'center',
          flexDirection: 'row',
          justifyContent: 'flex-start',
          height: '0.5em',
          width: '100%',
          padding: '0 0.5em',
          backgroundColor: 'rgba(255, 255, 255, 0.5)',
          borderRadius: '0.25em',
        }}
      >
        <div
          style={{
            height: '0.5em',
            width: sliderValue + '%',
            backgroundColor: 'var(--accentColorNormal)',
            borderRadius: '0.25em 0 0 0.25em',
            boxShadow: 'var(--accentColorNormal) -0.5em 0',
          }}
        />
        <Thumb $active={dragging} />
      </div>
    </div>
  )
}

const Thumb = styled.div<{ $active: boolean }>`
  background-color: var(--textColor);
  border-radius: 50%;
  width: 1em;
  height: 1em;
  margin-left: -0.5em;
  transform: ${(props) => (props.$active ? 'scale3d(1.1, 1.1, 1)' : 'none')};
  &:hover {
    transform: scale3d(1.1, 1.1, 1);
  }
`
