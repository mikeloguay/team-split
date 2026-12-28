import type { Player } from './api'

/** Maximum number of players taken from a WhatsApp list (1 to 10). */
export const MAX_LIST_PLAYERS = 10
/** Minimum similarity for an automatic match. Lower scores are offered as suggestions. */
export const MATCH_THRESHOLD = 0.7
const SUGGESTION_THRESHOLD = 0.3

/**
 * Extracts the names from entries 1–10 of the first numbered list in a pasted
 * WhatsApp message. Headers (e.g. "Martes 21:00"), the "Reservas" section and
 * anything after entry 10 are ignored.
 */
export function parseWhatsAppList(text: string): string[] {
  const entries: string[] = Array(MAX_LIST_PLAYERS).fill('')
  let started = false

  for (const rawLine of text.split(/\r?\n/)) {
    const line = rawLine
      .replace(/[\u200e\u200f\u202a-\u202e\ufeff]/g, '')
      .replace(/[*_~`]/g, '')
      .replace(/\u00a0/g, ' ')
      .trim()

    const match = /^(\d+)\s*[.)]\s*(.*)$/.exec(line)
    if (!match) {
      // A non-numbered line after the list started is a section header
      // such as "Reservas", so the main list is over.
      if (started) break
      continue
    }

    const number = Number(match[1])
    if (!started) {
      if (number !== 1) continue
      started = true
    }
    if (number > MAX_LIST_PLAYERS) break
    if (number < 1) continue

    let name = match[2].trim()
    // WhatsApp sometimes joins two consecutive entries on the same line: "2. Iván 3."
    if (number < MAX_LIST_PLAYERS) {
      name = name.replace(new RegExp(`\\s+${number + 1}\\s*[.)]\\s*$`), '').trim()
    }
    entries[number - 1] = name.replace(/\s+/g, ' ')
  }

  return entries.filter(Boolean)
}

export function normalizeName(value: string): string {
  return value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]/g, '')
}

function bigrams(value: string): string[] {
  if (value.length < 2) return [value]
  const result: string[] = []
  for (let i = 0; i < value.length - 1; i++) result.push(value.slice(i, i + 2))
  return result
}

function diceCoefficient(a: string, b: string): number {
  const left = bigrams(a)
  const right = bigrams(b)
  if (left.length === 0 || right.length === 0) return 0

  const counts = new Map<string, number>()
  for (const gram of left) counts.set(gram, (counts.get(gram) ?? 0) + 1)

  let overlap = 0
  for (const gram of right) {
    const remaining = counts.get(gram) ?? 0
    if (remaining > 0) {
      overlap++
      counts.set(gram, remaining - 1)
    }
  }
  return (2 * overlap) / (left.length + right.length)
}

function levenshtein(a: string, b: string): number {
  let previous = Array.from({ length: b.length + 1 }, (_, i) => i)
  for (let i = 1; i <= a.length; i++) {
    const current = [i]
    for (let j = 1; j <= b.length; j++) {
      const cost = a[i - 1] === b[j - 1] ? 0 : 1
      current[j] = Math.min(previous[j] + 1, current[j - 1] + 1, previous[j - 1] + cost)
    }
    previous = current
  }
  return previous[b.length]
}

/** Similarity in [0, 1] between two names, tolerant to accents, spaces and typos. */
export function nameSimilarity(a: string, b: string): number {
  const left = normalizeName(a)
  const right = normalizeName(b)
  if (!left || !right) return 0
  if (left === right) return 1

  const shorter = Math.min(left.length, right.length) / Math.max(left.length, right.length)
  const base = Math.min(left.length, right.length) >= 3 ? 0.8 : 0.65
  let substring = 0
  if (left.startsWith(right) || right.startsWith(left)) {
    substring = base + (1 - base) * shorter
  } else if (left.includes(right) || right.includes(left)) {
    substring = base - 0.06 + (1 - base) * shorter
  }

  const dice = diceCoefficient(left, right)
  const edit = 1 - levenshtein(left, right) / Math.max(left.length, right.length)
  return Math.max(substring, dice, edit)
}

/**
 * Solves the rectangular assignment problem (min cost) with the Hungarian
 * algorithm. Returns the column assigned to each row, or -1 if unassigned.
 */
export function hungarian(cost: number[][]): number[] {
  const rows = cost.length
  const cols = cost[0].length
  // Pad to a square matrix so every row can always reach an unassigned column.
  const size = Math.max(rows, cols)
  const matrix = Array.from({ length: size }, (_, i) =>
    Array.from({ length: size }, (_, j) => (i < rows && j < cols ? cost[i][j] : 0)),
  )
  const u = new Array(size + 1).fill(0)
  const v = new Array(size + 1).fill(0)
  const p = new Array(size + 1).fill(0)
  const way = new Array(size + 1).fill(0)

  for (let i = 1; i <= size; i++) {
    p[0] = i
    let j0 = 0
    const minv = new Array(size + 1).fill(Infinity)
    const used = new Array(size + 1).fill(false)

    do {
      used[j0] = true
      const i0 = p[j0]
      let delta = Infinity
      let j1 = 0
      for (let j = 1; j <= size; j++) {
        if (used[j]) continue
        const cur = matrix[i0 - 1][j - 1] - u[i0] - v[j]
        if (cur < minv[j]) {
          minv[j] = cur
          way[j] = j0
        }
        if (minv[j] < delta) {
          delta = minv[j]
          j1 = j
        }
      }
      for (let j = 0; j <= size; j++) {
        if (used[j]) {
          u[p[j]] += delta
          v[j] -= delta
        } else {
          minv[j] -= delta
        }
      }
      j0 = j1
    } while (p[j0] !== 0)

    do {
      const j1 = way[j0]
      p[j0] = p[j1]
      j0 = j1
    } while (j0)
  }

  const assignment = new Array(rows).fill(-1)
  for (let j = 1; j <= size; j++) {
    if (p[j] > 0 && p[j] <= rows && j <= cols) assignment[p[j] - 1] = j - 1
  }
  return assignment
}

export interface NameMatch {
  input: string
  player: Player | null
  score: number
  /** Closest registered players for entries that could not be matched automatically. */
  suggestions: { player: Player; score: number }[]
}

export interface ImportResult {
  matches: NameMatch[]
  selected: string[]
  unmatched: string[]
}

/**
 * Finds the best one-to-one fuzzy match for every name in the pasted list.
 * Global assignment prevents two list entries from grabbing the same player.
 */
export function matchPlayers(
  names: string[],
  players: Player[],
  threshold = MATCH_THRESHOLD,
): ImportResult {
  const entries = names.map((name) => name.trim()).filter(Boolean)
  const matches: NameMatch[] = entries.map((input) => ({ input, player: null, score: 0, suggestions: [] }))
  if (entries.length === 0 || players.length === 0) {
    return { matches, selected: [], unmatched: entries }
  }

  // Pad the square matrix with dummy columns (leave a name unmatched) and dummy
  // rows (unused players). A dummy column costs 1 - threshold, so a real player
  // is only chosen when its similarity exceeds the threshold.
  const n = entries.length
  const m = players.length
  const size = n + m
  const dummyCost = 1 - threshold
  const cost: number[][] = Array.from({ length: size }, () => Array(size).fill(0))

  for (let i = 0; i < n; i++) {
    for (let j = 0; j < m; j++) {
      cost[i][j] = 1 - nameSimilarity(entries[i], players[j].name)
    }
    for (let j = m; j < size; j++) cost[i][j] = dummyCost
  }

  const assignment = hungarian(cost)
  for (let i = 0; i < n; i++) {
    const col = assignment[i]
    if (col >= 0 && col < m) {
      matches[i].player = players[col]
      matches[i].score = nameSimilarity(entries[i], players[col].name)
    }
  }

  for (const match of matches) {
    if (match.player) continue
    match.suggestions = players
      .map((player) => ({ player, score: nameSimilarity(match.input, player.name) }))
      .filter((candidate) => candidate.score >= SUGGESTION_THRESHOLD)
      .sort((a, b) => b.score - a.score)
      .slice(0, 3)
  }

  return {
    matches,
    selected: matches.flatMap((match) => (match.player ? [match.player.name] : [])),
    unmatched: matches.flatMap((match) => (match.player ? [] : [match.input])),
  }
}
