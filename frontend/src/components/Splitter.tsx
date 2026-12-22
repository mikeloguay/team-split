import { useState, useEffect } from 'react'
import { Shuffle, Users, AlertTriangle, Check, ListChecks, Share2, Download } from 'lucide-react'
import { splitTeams, type Player, type SplitResult } from '../api'
import { shareTeamsImage, downloadTeamsImage, createTeamsImage } from '../teamsImage'

interface SplitterProps {
  players: Player[]
  onGoToPlayers: () => void
}

export default function Splitter({ players, onGoToPlayers }: SplitterProps) {
  const [selected, setSelected] = useState<Set<string>>(new Set())
  const [result, setResult] = useState<SplitResult | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)
  const [sharing, setSharing] = useState(false)
  const [shareNote, setShareNote] = useState<string | null>(null)
  const [preparedImage, setPreparedImage] = useState<Blob | null>(null)

  const allSelected = players.length > 0 && selected.size === players.length
  const oddSelection = selected.size > 1 && selected.size % 2 !== 0

  // Render the share image as soon as the teams appear so the share sheet can
  // be opened synchronously inside the tap (required by mobile Safari).
  useEffect(() => {
    if (!result) {
      setPreparedImage(null)
      return
    }

    let cancelled = false
    createTeamsImage(result)
      .then((blob) => {
        if (!cancelled) setPreparedImage(blob)
      })
      .catch(() => {
        if (!cancelled) setPreparedImage(null)
      })

    return () => {
      cancelled = true
    }
  }, [result])

  function toggle(name: string) {
    setResult(null)
    setError(null)
    setShareNote(null)
    setSelected((prev) => {
      const next = new Set(prev)
      if (next.has(name)) next.delete(name)
      else next.add(name)
      return next
    })
  }

  function toggleAll() {
    setResult(null)
    setError(null)
    setShareNote(null)
    setSelected(allSelected ? new Set() : new Set(players.map((p) => p.name)))
  }

  async function handleSplit() {
    setError(null)
    setShareNote(null)
    setLoading(true)
    try {
      const data = await splitTeams([...selected])
      setResult(data)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error desconocido')
    } finally {
      setLoading(false)
    }
  }

  async function handleShare() {
    if (!result) return
    setSharing(true)
    setShareNote(null)
    try {
      const outcome = await shareTeamsImage(result, preparedImage ?? undefined)
      if (outcome === 'copied') {
        setShareNote('Imagen copiada al portapapeles. Pégala en el chat de WhatsApp.')
      } else if (outcome === 'downloaded') {
        setShareNote('Imagen descargada. Adjúntala en WhatsApp.')
      }
    } catch (e) {
      setShareNote(e instanceof Error ? e.message : 'No se pudo generar la imagen')
    } finally {
      setSharing(false)
    }
  }

  async function handleDownload() {
    if (!result) return
    setSharing(true)
    setShareNote(null)
    try {
      await downloadTeamsImage(result, preparedImage ?? undefined)
      setShareNote('Imagen descargada. Adjúntala en WhatsApp.')
    } catch (e) {
      setShareNote(e instanceof Error ? e.message : 'No se pudo generar la imagen')
    } finally {
      setSharing(false)
    }
  }

  if (players.length === 0) {
    return (
      <section className="empty-state">
        <Users size={48} strokeWidth={1.5} />
        <h2>No hay jugadores definidos</h2>
        <p>Añade jugadores para poder hacer los equipos.</p>
        <button className="split-btn" onClick={onGoToPlayers}>
          Ir a Mis jugadores
        </button>
      </section>
    )
  }

  return (
    <section>
      <div className="section-head">
        <h2>Seleccionar jugadores</h2>
        <button type="button" className="link-btn" onClick={toggleAll}>
          <ListChecks size={16} />
          {allSelected ? 'Quitar selección' : 'Seleccionar todos'}
        </button>
      </div>

      <p className="selection-summary" aria-live="polite">
        {selected.size === 0
          ? 'Pulsa sobre los jugadores que quieras emparejar.'
          : `${selected.size} de ${players.length} seleccionados`}
      </p>

      {error && <p className="error">{error}</p>}

      <div className="player-grid">
        {players.map((p) => {
          const isSelected = selected.has(p.name)
          return (
            <button
              key={p.name}
              type="button"
              className={`player-card${isSelected ? ' selected' : ''}`}
              aria-pressed={isSelected}
              onClick={() => toggle(p.name)}
            >
              <span className="player-card-check" aria-hidden="true">
                {isSelected && <Check size={14} strokeWidth={3} />}
              </span>
              <span className="player-card-body">
                <span className="player-name">{p.name}</span>
                {p.labels.length > 0 && (
                  <span className="player-labels">
                    {p.labels.map((label) => (
                      <span key={label} className="label-chip">{label}</span>
                    ))}
                  </span>
                )}
              </span>
            </button>
          )
        })}
      </div>

      {oddSelection && (
        <p className="hint">
          Selecciona un número par de jugadores para repartirlos en dos equipos.
        </p>
      )}

      <button
        className="split-btn"
        onClick={handleSplit}
        disabled={selected.size < 2 || oddSelection || loading}
      >
        {loading ? <div className="spinner spinner-sm" /> : <Shuffle size={18} />}
        {loading
          ? 'Haciendo los equipos…'
          : `Hacer los equipos (${selected.size} ${selected.size === 1 ? 'jugador' : 'jugadores'})`}
      </button>

      {result && result.violatedLabels.length > 0 && (
        <p className="warning">
          <AlertTriangle size={18} />
          <span>
            No se pudieron respetar estas etiquetas: <strong>{result.violatedLabels.join(', ')}</strong>.
            Revisa cuántos jugadores comparten cada etiqueta: solo dos pueden repartirse entre los equipos.
          </span>
        </p>
      )}

      {result && (
        <div className="teams-toolbar">
          <button type="button" className="share-btn" onClick={handleShare} disabled={sharing}>
            {sharing ? <div className="spinner spinner-sm" /> : <Share2 size={18} />}
            {sharing ? 'Preparando imagen…' : 'Compartir imagen'}
          </button>
          <button
            type="button"
            className="icon-btn"
            onClick={handleDownload}
            disabled={sharing}
            aria-label="Descargar imagen"
            title="Descargar imagen"
          >
            <Download size={18} />
          </button>
        </div>
      )}

      {shareNote && <p className="share-note" role="status">{shareNote}</p>}

      {result && (
        <div className="teams">
          <div className="team team1">
            <div className="team-header">Equipo 1</div>
            <ul>
              {result.team1.players.map((name) => (
                <li key={name}>{name}</li>
              ))}
            </ul>
          </div>
          <div className="team team2">
            <div className="team-header">Equipo 2</div>
            <ul>
              {result.team2.players.map((name) => (
                <li key={name}>{name}</li>
              ))}
            </ul>
          </div>
        </div>
      )}
    </section>
  )
}
