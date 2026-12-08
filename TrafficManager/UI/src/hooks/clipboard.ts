import { callGetStorage, triggerSetStorage } from 'cmds/common'
import {
  createContext,
  createElement,
  ProviderProps,
  useCallback,
  useEffect,
  useState,
} from 'react'

export interface Clipboard<T> {
  history: ClipboardHistoryItem<T>[]
  selectedIndex: number
}

export interface ClipboardHistoryItem<T> {
  value: T
  name: string
}

export interface ClipboardContext<T> extends Clipboard<T> {
  set: (callback: (prev: Clipboard<T>) => Clipboard<T>) => void
}

export function createClipboard<T>(key: string): {
  context: React.Context<ClipboardContext<T>>
  Provider: (
    props: Omit<ProviderProps<ClipboardContext<T>>, 'value'>,
  ) => JSX.Element
} {
  const context = createContext<ClipboardContext<T>>({
    history: [],
    selectedIndex: -1,
    set: () => {},
  })

  return {
    context,
    Provider: (props: Omit<ProviderProps<ClipboardContext<T>>, 'value'>) => {
      const [clipboard, setClipboard] = useState<Clipboard<T>>({
        history: [],
        selectedIndex: -1,
      })
      const [initialized, setInitialized] = useState(false)

      const set = useCallback(
        (callback: (prev: Clipboard<T>) => Clipboard<T>) => {
          setClipboard((prev) => callback(prev))
        },
        [setClipboard],
      )

      const loadClipboard = async () => {
        const stored = (await callGetStorage(key)) as Clipboard<T>
        if (!stored) {
          setClipboard({ history: [], selectedIndex: -1 })
        } else {
          setClipboard(stored)
        }
      }
      useEffect(() => {
        loadClipboard().then(() => setInitialized(true))
      }, [])
      useEffect(() => {
        if (!initialized) return
        triggerSetStorage(key, clipboard)
      }, [JSON.stringify(clipboard)])

      return createElement(context.Provider, {
        value: { ...clipboard, set },
        ...props,
      })
    },
  }
}
