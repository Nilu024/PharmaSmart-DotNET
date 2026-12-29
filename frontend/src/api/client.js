export const TOKEN_KEY = 'pharmasmart_token'

export async function api(path, { body, ...options } = {}) {
  const token = localStorage.getItem(TOKEN_KEY)
  const isFormData = body instanceof FormData
  const res = await fetch(`/api${path}`, {
    ...options,
    headers: {
      ...(!isFormData && { 'Content-Type': 'application/json' }),
      ...(token && { Authorization: `Bearer ${token}` })
    },
    body: body && (isFormData ? body : JSON.stringify(body))
  })
  const data = await res.json().catch(() => null)
  if (!res.ok) {
    const validation = data?.errors && Object.values(data.errors).flat().join(' ')
    const fallback = res.status === 429
      ? 'Too many attempts. Wait a minute and try again.'
      : 'The request failed. Check that the API is running.'
    const error = new Error(data?.message || validation || fallback)
    error.status = res.status
    throw error
  }
  return data
}
