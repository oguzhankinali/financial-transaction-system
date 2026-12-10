import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { sendMoneyOperation } from '../api/transactionsApi'
import { createIdempotencyKey, isRecordedFailure } from '../model/idempotencyKey'
import type { MoneyCommand } from '../model/moneyForm'

export function useMoneyOperation() {
  const queryClient = useQueryClient()
  const [idempotencyKey] = useState(createIdempotencyKey)

  const mutation = useMutation({
    mutationFn: (command: MoneyCommand) => sendMoneyOperation(command, idempotencyKey.current()),
    onSuccess: () => idempotencyKey.reset(),
    onError: (error) => {
      if (isRecordedFailure(error)) idempotencyKey.reset()
    },
    // A money movement changes balances, history and reports, so every cached read is stale.
    onSettled: () => void queryClient.invalidateQueries(),
  })

  function startNewAttempt() {
    idempotencyKey.reset()
    mutation.reset()
  }

  return { ...mutation, startNewAttempt }
}
