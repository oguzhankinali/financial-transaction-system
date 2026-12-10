import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useSyncExternalStore } from 'react'
import { useSession } from '@/shared/session/useSession'
import { sendMoneyOperation } from '../api/transactionsApi'
import type { MoneyCommand } from '../model/moneyForm'
import {
  clearPending,
  mayHaveBeenApplied,
  readPending,
  savePending,
  subscribePending,
  type PendingOperation,
} from '../model/pendingOperation'

export function useMoneyOperation() {
  const queryClient = useQueryClient()
  const userName = useSession()?.userName ?? ''
  const stored = useSyncExternalStore(subscribePending, () => readPending(userName))
  const pending = stored ? (JSON.parse(stored) as PendingOperation) : null

  const mutation = useMutation({
    mutationFn: ({ command, idempotencyKey }: PendingOperation) => sendMoneyOperation(command, idempotencyKey),
    onSuccess: (_, sent) => clearPending(sent.userName, sent.idempotencyKey),
    onError: (error, sent) => {
      if (!mayHaveBeenApplied(error)) clearPending(sent.userName, sent.idempotencyKey)
    },
    // A money movement changes balances, history and reports, so every cached read is stale.
    onSettled: () => void queryClient.invalidateQueries(),
  })

  function send(command: MoneyCommand, onSuccess: () => void) {
    const operation = { userName, command, idempotencyKey: pending?.idempotencyKey ?? crypto.randomUUID() }
    // Saved before sending: a reload while the request is on its way must not lose the key.
    savePending(operation)
    mutation.mutate(operation, { onSuccess })
  }

  function discard() {
    clearPending(userName)
    mutation.reset()
  }

  return { ...mutation, pending, send, discard }
}
