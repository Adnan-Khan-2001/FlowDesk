import { useCallback, useEffect, useState } from 'react'
import { get } from './api'

interface Result<T> {
  path: string
  data?: T
  error?: unknown
}

/** Loads a path and keeps showing the last result while the same path reloads. */
export function useApi<T>(path: string) {
  const [result, setResult] = useState<Result<T>>()
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    get<T>(path, controller.signal)
      .then((data) => setResult({ path, data }))
      .catch((error: unknown) => {
        if (!controller.signal.aborted) setResult({ path, error })
      })
    return () => controller.abort()
  }, [path, attempt])

  const reload = useCallback(() => setAttempt((n) => n + 1), [])
  const setData = useCallback((data: T) => setResult({ path, data }), [path])

  const current = result?.path === path ? result : undefined
  return { data: current?.data, error: current?.error, reload, setData }
}
