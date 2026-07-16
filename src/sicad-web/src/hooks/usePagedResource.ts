import { useCallback, useEffect, useState } from 'react'
import { api, isAbortError, normalizePaged } from '../api/client'
import type { ApiQuery, EntityRecord, PagedResponse } from '../types'

const emptyPage: PagedResponse<EntityRecord> = {
  items: [],
  page: 1,
  pageSize: 10,
  total: 0,
  totalPages: 1,
}

export function usePagedResource<T extends EntityRecord>(endpoint: string, query: ApiQuery) {
  const [data, setData] = useState<PagedResponse<T>>(emptyPage as PagedResponse<T>)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [reloadKey, setReloadKey] = useState(0)
  const serializedQuery = JSON.stringify(query)

  const reload = useCallback(() => setReloadKey((value) => value + 1), [])

  useEffect(() => {
    const controller = new AbortController()
    setLoading(true)
    setError(null)
    api.get<PagedResponse<T> | T[]>(endpoint, query, controller.signal)
      .then((response) => {
        if (!controller.signal.aborted) {
          setData(normalizePaged(response, Number(query.page) || 1, Number(query.pageSize) || 10))
        }
      })
      .catch((reason: unknown) => {
        if (controller.signal.aborted || isAbortError(reason)) return
        if (!controller.signal.aborted) {
          setError(reason instanceof Error ? reason.message : 'No fue posible cargar los registros.')
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false)
      })
    return () => controller.abort()
    // serializedQuery gives stable comparison for the plain query object.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [endpoint, serializedQuery, reloadKey])

  return { data, loading, error, reload }
}
