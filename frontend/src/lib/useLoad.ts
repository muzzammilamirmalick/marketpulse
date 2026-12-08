import { useEffect, useState } from 'react'

interface LoadState<T> {
  key: string
  data?: T
  error?: string
}

// Loads data when the inputs change and keeps track of errors.
// Pass refreshMs to reload on a timer so the page stays live.
export function useLoad<T>(load: () => Promise<T>, inputs: unknown[], refreshMs?: number) {
  // Turn the inputs into one string so the effect below has a fixed list of dependencies.
  const key = JSON.stringify(inputs)
  const [state, setState] = useState<LoadState<T>>({ key: '' })
  const [version, setVersion] = useState(0)

  useEffect(() => {
    // Ignore a slow reply that arrives after the inputs have already changed.
    let ignore = false
    load()
      .then((data) => {
        if (!ignore) setState({ key, data })
      })
      .catch((e: unknown) => {
        const error = e instanceof Error ? e.message : 'Something went wrong.'
        // Keep showing the last good data for these inputs when a reload fails.
        if (!ignore) setState((prev) => ({ key, data: prev.key === key ? prev.data : undefined, error }))
      })
    return () => {
      ignore = true
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key, version])

  useEffect(() => {
    if (!refreshMs) return
    const timer = setInterval(() => setVersion((v) => v + 1), refreshMs)
    return () => clearInterval(timer)
  }, [refreshMs])

  // Data saved for older inputs (for example the previous ticker) is never shown.
  const current: LoadState<T> = state.key === key ? state : { key }

  return {
    data: current.data,
    error: current.error ?? null,
    loading: current.data === undefined && current.error === undefined,
    reload: () => setVersion((v) => v + 1),
  }
}
