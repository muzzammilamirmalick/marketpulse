// A small wrapper around fetch that sends the login cookie and turns
// error responses into readable messages.

export class ApiError extends Error {
  status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

export async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const response = await fetch(path, {
    credentials: 'include',
    ...options,
    headers: { 'Content-Type': 'application/json', ...options.headers },
  })

  if (!response.ok) {
    throw new ApiError(response.status, await readError(response))
  }

  const text = await response.text()
  return (text ? JSON.parse(text) : undefined) as T
}

async function readError(response: Response): Promise<string> {
  if (response.status === 429) {
    return 'Too many requests. Please wait a minute and try again.'
  }

  try {
    const body = await response.json()
    // ASP.NET validation errors come back as { errors: { Field: ["message"] } }.
    if (body.errors) {
      return Object.values(body.errors).flat().join(' ')
    }
    return body.detail ?? body.title ?? `Request failed (${response.status}).`
  } catch {
    return `Request failed (${response.status}).`
  }
}
