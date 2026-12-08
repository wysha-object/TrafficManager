import CheckSvg from 'assets/images/common/check.svg'
import EditSvg from 'assets/images/common/edit.svg'
import ResetSettingsSvg from 'assets/images/common/reset-settings.svg'
import { HTMLAttributes, useMemo, useRef, useState } from 'react'
import BaseTipArea from 'components/base/base-tip-area'
import { Button } from 'cs2/ui'
import { useTranslate } from 'hooks/translate'
import TipIcon from 'components/icon/tip-icon'
import BaseRange, { ValueRange } from 'components/base/base-range'

export interface RangeProps extends HTMLAttributes<HTMLDivElement> {
  disabled?: boolean
  singleLine?: boolean
  onValueChange: (value: number, resetToDefault: boolean) => void
  label: string
  value: number
  formatValue?: (value: number) => string
  defaultValue: number
  enableTextField?: boolean
  textFieldRegExp?: string
  range: ValueRange
  tooltip?: React.ReactNode
}

export default function Range(props: RangeProps) {
  const { t } = useTranslate()
  const [value, setValue] = useState(0)
  const [textFieldActive, setTextFieldActive] = useState(false)
  const [textFieldValue, setTextFieldValue] = useState('')
  const textFieldRegExp = useMemo(() => {
    return props.textFieldRegExp ? new RegExp(props.textFieldRegExp) : null
  }, [props.textFieldRegExp])
  const draggingRef = useRef(false)
  const updateHandler = (value: number) => {
    draggingRef.current = true
    setValue(value)
  }
  const changeHandler = (value: number) => {
    draggingRef.current = false
    props.onValueChange(value, false)
  }
  const enableTextField = () => {
    if (props.disabled) return
    setTextFieldValue('')
    setTextFieldActive(true)
  }
  const submitTextField = () => {
    setTextFieldActive(false)
    if (textFieldValue.length > 0) {
      const newValue = parseFloat(textFieldValue)
      if (!isNaN(newValue)) {
        props.onValueChange(newValue, false)
      }
    }
  }

  const preValueRef = useRef(props.value)
  if (
    preValueRef.current !== props.value ||
    (!draggingRef.current && value !== props.value)
  ) {
    setValue(props.value)
    preValueRef.current = props.value
  }

  return (
    <div
      {...props}
      style={{
        display: 'flex',
        flexDirection: props.singleLine ? 'row' : 'column',
        flexShrink: 0,
        opacity: props.disabled ? 0.3 : 1,
        ...props.style,
      }}
    >
      <div
        style={{
          flex: props.singleLine ? '1 0 0' : '0 0 auto',
          width: props.singleLine ? 'auto' : '100%',
        }}
      >
        <div
          style={{
            display: 'flex',
            alignItems: 'center',
            flexWrap: 'wrap',
            width: '100%',
          }}
        >
          <div style={{ display: 'flex', flex: '1' }}>
            <div style={{ flex: '1' }}>{props.label}</div>
            {!textFieldActive
              ? (props.formatValue?.(value) ??
                `${Math.round(value * 100) / 100}`)
              : ''}
          </div>
          {textFieldActive && (
            <input
              autoFocus
              onChange={(event) => {
                if (textFieldRegExp !== null) {
                  if (event.target.value.match(textFieldRegExp)) {
                    setTextFieldValue(event.target.value)
                  }
                } else {
                  setTextFieldValue(event.target.value)
                }
              }}
              onKeyDown={(event) => {
                if (event.key == 'Enter') {
                  submitTextField()
                }
              }}
              style={{ minWidth: '3em', width: '3em' }}
              type='number'
              value={textFieldValue}
            />
          )}
          <div className='vertical-gap' />
          {props.enableTextField && (
            <BaseTipArea
              position='bottom'
              tooltip={t(textFieldActive ? 'Common.Confirm' : 'Common.Edit')}
            >
              {textFieldActive ? (
                <Button
                  onSelect={submitTextField}
                  variant='round'
                >
                  <CheckSvg />
                </Button>
              ) : (
                <Button
                  disabled={props.disabled}
                  onSelect={enableTextField}
                  style={{ opacity: 1 }}
                  variant='round'
                >
                  <EditSvg />
                </Button>
              )}
            </BaseTipArea>
          )}
          <BaseTipArea
            position='bottom'
            tooltip={t('Common.ResetToDefault')}
          >
            <Button
              disabled={props.disabled}
              onSelect={() => {
                if (props.disabled) return
                setTextFieldActive(false)
                props.onValueChange(props.defaultValue, true)
              }}
              style={{ opacity: 1 }}
              variant='round'
            >
              <ResetSettingsSvg />
            </Button>
          </BaseTipArea>
          {props.tooltip && (
            <>
              <div className='vertical-gap' />
              <BaseTipArea
                position='right-start'
                tooltip={props.tooltip}
              >
                <TipIcon />
              </BaseTipArea>
            </>
          )}
        </div>
      </div>
      {props.singleLine ? (
        <div style={{ width: '0.7em' }} />
      ) : (
        <div className='horizontal-gap' />
      )}
      <div className={props.singleLine ? 'horizontal-gap' : 'vertical-gap'} />
      <div
        style={{
          flex: props.singleLine ? '2 0 0' : '0 0 auto',
          width: props.singleLine ? 'auto' : '100%',
        }}
      >
        <BaseRange
          disabled={props.disabled}
          onValueChange={changeHandler}
          onValueUpdate={updateHandler}
          range={props.range}
          value={props.value}
        />
      </div>
    </div>
  )
}
