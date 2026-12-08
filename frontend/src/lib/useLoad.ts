import { useEffect, useState } from 'react'

// Loads data when the inputs change and keeps track of errors.
// Pass refreshMs to reload on a timer so the page stays live.
export function useLoad<T>(load: () => Promise<T>, inputs: unknown[], refreshMs?: number) {
  const [data, setData] = useState<T | undefined>(undefined)
  const [error, setError] = useState<string | null>(null)
  const [version, setVersion] = useState(0)

  // Turn the inputs into one string so the effects below have a fixed list of dependencies.
  const key = JSON.stringify(inputs)

  // New inputs (for example a different ticker) should not show the old data.
  useEffect(() => {
    setData(undefined)
    setError(null)
  }, [key])

  useEffect(() => {
    // Ignore a slow reply that arrives after the inputs have already changed.
    let ignore = false
    load()
      .then((result) => {
        if (!ignore) {
          setData(result)
          setError(null)
        }
      })
      .catch((e: unknown) => {
        if (!ignore) setError(e instanceof Error ? e.message : 'Something went wrong.')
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

  const reload = () => setVersion((v) => v + 1)
  const loading = data === undefined && error === null

  return { data, error, loading, reload }
}
