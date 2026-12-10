import { ApiError, NETWORK_ERROR } from './ApiError'

export function errorMessage(error: unknown): string {
  if (!(error instanceof ApiError)) {
    return 'Beklenmeyen bir hata oluştu.'
  }

  if (error.code === NETWORK_ERROR) {
    return 'Sunucuya ulaşılamadı. Bağlantınızı kontrol edin.'
  }

  return error.retryAfterSeconds
    ? `${error.message} (${error.retryAfterSeconds} saniye sonra)`
    : error.message
}
