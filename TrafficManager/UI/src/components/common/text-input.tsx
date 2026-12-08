import CheckSvg from 'assets/images/common/check.svg'
import EditSvg from 'assets/images/common/edit.svg'
import BaseTipArea from 'components/base/base-tip-area'
import { useTranslate } from 'hooks/translate'

import {
  ChangeEvent,
  HTMLAttributes,
  KeyboardEvent,
  useEffect,
  useState,
} from 'react'
import { Button } from 'cs2/ui'

export interface TextInputProps extends HTMLAttributes<HTMLDivElement> {
  value: string
  displayWhenEmpty?: string
  onValueChange: (value: string) => void
}

export default function TextInput(props: TextInputProps) {
  const { t } = useTranslate()
  const [textFieldActive, setTextFieldActive] = useState(false)
  const [textFieldValue, setTextFieldValue] = useState(props.value)
  const enableTextField = () => {
    setTextFieldValue(props.value)
    setTextFieldActive(true)
  }
  const submitTextField = () => {
    setTextFieldActive(false)
    props.onValueChange(textFieldValue)
  }
  const textFieldChangeHandler = (event: ChangeEvent<HTMLInputElement>) => {
    setTextFieldValue(event.target.value)
  }
  const textFieldKeyDownHandler = (event: KeyboardEvent<HTMLInputElement>) => {
    if (event.key == 'Enter') {
      submitTextField()
    }
  }
  useEffect(() => {
    setTextFieldValue(props.value)
  }, [props.value])
  return (
    <div
      {...props}
      style={{
        display: 'flex',
        alignItems: 'center',
        ...props.style,
      }}
    >
      <div style={{ flexBasis: 0, flexGrow: 1 }}>
        {textFieldActive ? (
          <input
            autoFocus
            onChange={textFieldChangeHandler}
            onKeyDown={textFieldKeyDownHandler}
            style={{
              width: '100%',
            }}
            type='text'
            value={textFieldValue}
          />
        ) : (
          <>
            {props.value || (
              <div style={{ opacity: 0.5 }}>{props.displayWhenEmpty}</div>
            )}
          </>
        )}
      </div>
      <div className='vertical-gap' />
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
            onSelect={enableTextField}
            variant='round'
          >
            <EditSvg />
          </Button>
        )}
      </BaseTipArea>
    </div>
  )
}
