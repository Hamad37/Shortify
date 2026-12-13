import { useCallback, useEffect, useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { request } from '../api/links'

export type Account = { email: string }

export function useSession() {
  const client = useQueryClient()
  const [expired, setExpired] = useState(false)
  const session = useQuery({
    queryKey: ['account'],
    queryFn: async ({ signal }) => {
      const account = await request<Account | null>('auth/me', 'GET', undefined, signal)
      const previous = client.getQueryData<Account | null>(['account'])
      if (!signal.aborted && previous?.email !== account?.email) {
        client.removeQueries({ queryKey: ['links'] })
        setExpired(!!previous && !account)
      }
      return account
    },
    staleTime: 0,
  })

  const change = useCallback((account: Account | null, timedOut = false) => {
    void client.cancelQueries({ queryKey: ['account'] })
    client.removeQueries({ queryKey: ['links'] })
    client.setQueryData(['account'], account)
    setExpired(timedOut)
  }, [client])

  useEffect(() => {
    const expire = () => change(null, true)
    const channel = new BroadcastChannel('shortify-session')
    channel.onmessage = () => {
      change(null)
      void client.invalidateQueries({ queryKey: ['account'] })
    }
    window.addEventListener('session-expired', expire)
    return () => {
      channel.close()
      window.removeEventListener('session-expired', expire)
    }
  }, [change, client])

  function update(account: Account | null) {
    change(account)
    const channel = new BroadcastChannel('shortify-session')
    channel.postMessage('changed')
    channel.close()
  }

  return { session, expired, update }
}
