// When running under Aspire the AppHost injects the API endpoint as VITE_API_URL.
// Fall back to the conventional local/prod URLs for standalone dev and deployments.
const BASE_URL =
  (import.meta.env.VITE_API_URL as string | undefined)?.replace(/\/$/, '') ||
  (window.location.hostname === 'localhost'
    ? 'http://localhost:8080'
    : 'https://teamsplit-api.onrender.com')

const TOKEN_STORAGE_KEY = 'teamsplit.token'

function readStoredToken(): string | null {
  try {
    return localStorage.getItem(TOKEN_STORAGE_KEY)
  } catch {
    return null
  }
}

let authToken: string | null = readStoredToken()

export function getAuthToken(): string | null {
  return authToken
}

export function setAuthToken(token: string | null) {
  authToken = token
  try {
    if (token) localStorage.setItem(TOKEN_STORAGE_KEY, token)
    else localStorage.removeItem(TOKEN_STORAGE_KEY)
  } catch {
    // Storage can be unavailable (private mode); the session then lasts for this tab only.
  }
}

export interface AuthClaims {
  name?: string
  email?: string
  picture?: string
  /** Expiry as a Unix timestamp in seconds. */
  exp?: number
}

const EMAIL_HINT_COOKIE = 'teamsplit.email_hint'
const EMAIL_HINT_MAX_AGE_SECONDS = 60 * 60 * 24 * 30

/** Remembers which Google account to suggest (does not contain credentials). */
export function getEmailHint(): string | null {
  const cookie = document.cookie
    .split('; ')
    .find((entry) => entry.startsWith(`${EMAIL_HINT_COOKIE}=`))
  if (!cookie) return null
  try {
    return decodeURIComponent(cookie.slice(EMAIL_HINT_COOKIE.length + 1)) || null
  } catch {
    return null
  }
}

export function setEmailHint(email: string | undefined) {
  if (!email) return
  const secure = window.location.protocol === 'https:' ? '; Secure' : ''
  document.cookie = `${EMAIL_HINT_COOKIE}=${encodeURIComponent(email)}; Path=/; Max-Age=${EMAIL_HINT_MAX_AGE_SECONDS}; SameSite=Lax${secure}`
}

export function clearEmailHint() {
  document.cookie = `${EMAIL_HINT_COOKIE}=; Path=/; Max-Age=0; SameSite=Lax`
}

export function parseJwt(token: string): AuthClaims {
  const payload = token.split('.')[1]
  const bytes = Uint8Array.from(
    atob(payload.replace(/-/g, '+').replace(/_/g, '/')),
    (c) => c.charCodeAt(0),
  )
  return JSON.parse(new TextDecoder().decode(bytes)) as AuthClaims
}

/** Trades a Google ID token for the API's long-lived session token. */
export async function exchangeGoogleCredential(credential: string): Promise<string> {
  const res = await fetch(`${BASE_URL}/auth/google`, {
    method: 'POST',
    headers: { Authorization: `Bearer ${credential}` },
  })

  if (!res.ok) throw new Error('No se pudo iniciar sesión')
  return ((await res.json()) as { token: string }).token
}

async function request<T>(path: string, options: RequestInit = {}): Promise<T> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' }
  if (authToken) headers['Authorization'] = `Bearer ${authToken}`

  const res = await fetch(`${BASE_URL}${path}`, { headers, ...options })

  if (res.status === 401) throw new Error('UNAUTHORIZED')
  if (!res.ok) {
    const body = await res.json().catch(() => ({}))
    throw new Error((body as { title?: string }).title || `Error ${res.status}`)
  }
  if (res.status === 204) return null as unknown as T
  return res.json() as Promise<T>
}

export interface Player {
  name: string
  /** Effective level used for splitting: baseLevel + levelAdjust. */
  level: number
  /** Original level set manually by the user. */
  baseLevel: number
  /** Cumulative adjustment from automatic recalculations (0 = unaffected). */
  levelAdjust: number
  /** Exclusion labels: players sharing a label are kept in different teams. */
  labels: string[]
}

/** Formats a cumulative level adjustment as e.g. "+5" or "-5". */
export function formatLevelAdjust(adjust: number): string {
  return adjust > 0 ? `+${adjust}` : String(adjust)
}

export interface SplitResult {
  /** Id of the match automatically saved when the teams were created. */
  matchId: number
  team1: { players: string[] }
  team2: { players: string[] }
  /** Labels that could not be honoured (only when no valid split exists). */
  violatedLabels: string[]
}

export interface Match {
  id: number
  /** ISO date (yyyy-MM-dd). */
  date: string
  team1: string[]
  team2: string[]
  /** Both null until the result is entered. */
  team1Goals: number | null
  team2Goals: number | null
  /** True when already consumed by (or manually excluded from) level adjustments; unused matches are considered next time a result is saved. */
  usedForLevelCalculation: boolean
}

export function todayLocalDate(): string {
  const now = new Date()
  const day = String(now.getDate()).padStart(2, '0')
  const month = String(now.getMonth() + 1).padStart(2, '0')
  return `${now.getFullYear()}-${month}-${day}`
}

export const getMatches = () => request<Match[]>('/matches')
export const updateMatchResult = (id: number, team1Goals: number | null, team2Goals: number | null) =>
  request<Match>(`/matches/${id}/result`, {
    method: 'PUT',
    body: JSON.stringify({ team1Goals, team2Goals }),
  })
export const updateMatchDate = (id: number, date: string) =>
  request<Match>(`/matches/${id}/date`, {
    method: 'PUT',
    body: JSON.stringify({ date }),
  })
export const updateMatchLevelUsage = (id: number, usedForLevelCalculation: boolean) =>
  request<Match>(`/matches/${id}/level-usage`, {
    method: 'PUT',
    body: JSON.stringify({ usedForLevelCalculation }),
  })
export const deleteMatch = (id: number) =>
  request<null>(`/matches/${id}`, { method: 'DELETE' })

export const getPlayers = () => request<Player[]>('/players')
export const createPlayer = (name: string, level: number, labels: string[]) =>
  request<Player>('/players', {
    method: 'POST',
    body: JSON.stringify({ name, level, labels }),
  })
export const updatePlayer = (name: string, level: number, labels: string[]) =>
  request<Player>(`/players/${encodeURIComponent(name)}`, {
    method: 'PUT',
    body: JSON.stringify({ level, labels }),
  })
export const deletePlayer = (name: string) =>
  request<null>(`/players/${encodeURIComponent(name)}`, { method: 'DELETE' })
export const splitTeams = (players: string[], date = todayLocalDate()) =>
  request<SplitResult>('/players/split', {
    method: 'POST',
    body: JSON.stringify({ players, date }),
  })
