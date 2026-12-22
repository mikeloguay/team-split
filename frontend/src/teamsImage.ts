import type { SplitResult } from './api'

/**
 * Builds a WhatsApp-friendly PNG with both teams using a canvas, so the result
 * can be shared directly instead of taking a manual screenshot.
 */

const SCALE = 2
const WIDTH = 1080
const PADDING = 64
const COLUMN_GAP = 40
const COLUMN_WIDTH = (WIDTH - PADDING * 2 - COLUMN_GAP) / 2
const HEADER_HEIGHT = 88
const ROW_HEIGHT = 62
const CARD_RADIUS = 22
const CARD_BOTTOM_PADDING = 18
const FONT = 'system-ui, -apple-system, "Segoe UI", sans-serif'

interface TeamTheme {
  header: string
  headerText: string
  body: string
  border: string
}

const TEAM_THEMES: TeamTheme[] = [
  { header: '#d2d81d', headerText: '#3f3f0a', body: '#fefce8', border: '#e5e7eb' },
  { header: '#1c39b9', headerText: '#ffffff', body: '#eff6ff', border: '#e5e7eb' },
]

function roundRect(
  ctx: CanvasRenderingContext2D,
  x: number,
  y: number,
  width: number,
  height: number,
  radius: number,
) {
  const r = Math.min(radius, width / 2, height / 2)
  ctx.beginPath()
  ctx.moveTo(x + r, y)
  ctx.arcTo(x + width, y, x + width, y + height, r)
  ctx.arcTo(x + width, y + height, x, y + height, r)
  ctx.arcTo(x, y + height, x, y, r)
  ctx.arcTo(x, y, x + width, y, r)
  ctx.closePath()
}

/** Shortens a name until it fits the available width. */
function fitText(ctx: CanvasRenderingContext2D, text: string, maxWidth: number): string {
  if (ctx.measureText(text).width <= maxWidth) return text

  let shortened = text
  while (shortened.length > 1 && ctx.measureText(`${shortened}…`).width > maxWidth) {
    shortened = shortened.slice(0, -1)
  }
  return `${shortened}…`
}

function drawTeamCard(
  ctx: CanvasRenderingContext2D,
  x: number,
  y: number,
  width: number,
  height: number,
  label: string,
  players: string[],
  theme: TeamTheme,
) {
  ctx.save()
  roundRect(ctx, x, y, width, height, CARD_RADIUS)
  ctx.fillStyle = theme.body
  ctx.fill()
  ctx.clip()
  ctx.fillStyle = theme.header
  ctx.fillRect(x, y, width, HEADER_HEIGHT)
  ctx.restore()

  roundRect(ctx, x, y, width, height, CARD_RADIUS)
  ctx.strokeStyle = theme.border
  ctx.lineWidth = 2
  ctx.stroke()

  ctx.textBaseline = 'middle'
  ctx.textAlign = 'left'
  ctx.fillStyle = theme.headerText
  ctx.font = `700 30px ${FONT}`
  ctx.fillText(label, x + 26, y + HEADER_HEIGHT / 2 + 1)

  ctx.textAlign = 'right'
  ctx.font = `700 26px ${FONT}`
  ctx.fillText(String(players.length), x + width - 26, y + HEADER_HEIGHT / 2 + 1)

  ctx.textAlign = 'left'
  ctx.font = `500 30px ${FONT}`
  players.forEach((name, index) => {
    const rowTop = y + HEADER_HEIGHT + index * ROW_HEIGHT

    if (index > 0) {
      ctx.strokeStyle = 'rgba(17, 24, 39, 0.08)'
      ctx.lineWidth = 1
      ctx.beginPath()
      ctx.moveTo(x + 26, rowTop)
      ctx.lineTo(x + width - 26, rowTop)
      ctx.stroke()
    }

    ctx.fillStyle = '#111827'
    ctx.fillText(fitText(ctx, name, width - 52), x + 26, rowTop + ROW_HEIGHT / 2)
  })
}

function renderTeamsImage(result: SplitResult): HTMLCanvasElement {
  const team1 = result.team1.players
  const team2 = result.team2.players
  const maxRows = Math.max(team1.length, team2.length, 1)
  const cardHeight = HEADER_HEIGHT + maxRows * ROW_HEIGHT + CARD_BOTTOM_PADDING

  const titleTop = PADDING + 12
  const cardsTop = titleTop + 140
  const footerY = cardsTop + cardHeight + 56
  const height = footerY + PADDING

  const canvas = document.createElement('canvas')
  canvas.width = WIDTH * SCALE
  canvas.height = height * SCALE

  const ctx = canvas.getContext('2d')
  if (!ctx) throw new Error('No se pudo preparar la imagen')

  ctx.scale(SCALE, SCALE)

  ctx.fillStyle = '#ffffff'
  ctx.fillRect(0, 0, WIDTH, height)

  const accent = ctx.createLinearGradient(0, 0, WIDTH, 0)
  accent.addColorStop(0, '#16a34a')
  accent.addColorStop(1, '#4ade80')
  ctx.fillStyle = accent
  ctx.fillRect(0, 0, WIDTH, 10)

  ctx.textAlign = 'left'
  ctx.textBaseline = 'top'
  ctx.fillStyle = '#14532d'
  ctx.font = `800 58px ${FONT}`
  ctx.fillText('Equipos', PADDING, titleTop)

  const total = team1.length + team2.length
  ctx.fillStyle = '#6b7280'
  ctx.font = `400 28px ${FONT}`
  ctx.fillText(
    `${team1.length} vs ${team2.length} · ${total} ${total === 1 ? 'jugador' : 'jugadores'}`,
    PADDING,
    titleTop + 74,
  )

  const teams = [
    { label: 'EQUIPO 1', players: team1, theme: TEAM_THEMES[0] },
    { label: 'EQUIPO 2', players: team2, theme: TEAM_THEMES[1] },
  ]

  teams.forEach((team, index) => {
    const x = PADDING + index * (COLUMN_WIDTH + COLUMN_GAP)
    drawTeamCard(ctx, x, cardsTop, COLUMN_WIDTH, cardHeight, team.label, team.players, team.theme)
  })

  ctx.textAlign = 'center'
  ctx.textBaseline = 'middle'
  ctx.fillStyle = '#9ca3af'
  ctx.font = `400 24px ${FONT}`
  ctx.fillText('Generado con Team Split', WIDTH / 2, footerY)

  return canvas
}

function canvasToBlob(canvas: HTMLCanvasElement): Promise<Blob> {
  return new Promise((resolve, reject) => {
    canvas.toBlob((blob) => {
      if (blob) resolve(blob)
      else reject(new Error('No se pudo generar la imagen'))
    }, 'image/png')
  })
}

export async function createTeamsImage(result: SplitResult): Promise<Blob> {
  return canvasToBlob(renderTeamsImage(result))
}

function fileName(): string {
  return `equipos-${new Date().toISOString().slice(0, 10)}.png`
}

function downloadBlob(blob: Blob) {
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = fileName()
  document.body.appendChild(link)
  link.click()
  link.remove()
  window.setTimeout(() => URL.revokeObjectURL(url), 1000)
}

export async function downloadTeamsImage(result: SplitResult, blob?: Blob): Promise<void> {
  downloadBlob(blob ?? (await createTeamsImage(result)))
}

export function teamsCaption(result: SplitResult): string {
  return [
    `Equipo 1: ${result.team1.players.join(', ')}`,
    `Equipo 2: ${result.team2.players.join(', ')}`,
  ].join('\n')
}

export type ShareOutcome = 'shared' | 'copied' | 'downloaded' | 'cancelled'

/**
 * Shares the generated image using the best mechanism the browser supports:
 * native share sheet (mobile, lets you pick WhatsApp), clipboard image
 * (desktop, paste into WhatsApp Web) or a regular download.
 */
export async function shareTeamsImage(result: SplitResult, blob?: Blob): Promise<ShareOutcome> {
  const image = blob ?? (await createTeamsImage(result))
  const file = new File([image], fileName(), { type: 'image/png' })

  if (
    typeof navigator.share === 'function' &&
    typeof navigator.canShare === 'function' &&
    navigator.canShare({ files: [file] })
  ) {
    try {
      await navigator.share({ files: [file], title: 'Equipos', text: teamsCaption(result) })
      return 'shared'
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') return 'cancelled'
      // Any other failure falls through to the clipboard/download fallbacks.
    }
  }

  if (typeof ClipboardItem !== 'undefined' && navigator.clipboard?.write) {
    try {
      await navigator.clipboard.write([new ClipboardItem({ 'image/png': image })])
      return 'copied'
    } catch {
      // Clipboard images are not supported everywhere (e.g. Firefox).
    }
  }

  downloadBlob(image)
  return 'downloaded'
}
