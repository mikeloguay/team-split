import { useState, useEffect } from 'react'
import { Trophy, Pencil, Check, X, RefreshCw, Shuffle, Trash2 } from 'lucide-react'
import {
  getMatches,
  updateMatchResult,
  updateMatchDate,
  updateMatchLevelUsage,
  deleteMatch,
  type Match,
} from '../api'

interface MatchesProps {
  onGoHome: () => void
}

function formatDate(iso: string): string {
  return new Intl.DateTimeFormat('es-ES', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
    year: 'numeric',
  }).format(new Date(`${iso}T12:00:00`))
}

function isFirstResult(match: Match): boolean {
  return match.team1Goals === null && match.team2Goals === null
}

/** null for blank, a non-negative integer for digits, undefined when invalid. */
function parseGoals(value: string): number | null | undefined {
  const trimmed = value.trim()
  if (!trimmed) return null
  if (!/^\d+$/.test(trimmed)) return undefined
  const goals = Number(trimmed)
  return Number.isSafeInteger(goals) && goals <= 2147483647 ? goals : undefined
}

export default function Matches({ onGoHome }: MatchesProps) {
  const [matches, setMatches] = useState<Match[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [editingId, setEditingId] = useState<number | null>(null)
  const [editGoals1, setEditGoals1] = useState('0')
  const [editGoals2, setEditGoals2] = useState('0')
  const [editBadInput, setEditBadInput] = useState(false)
  const [editError, setEditError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const [editingDateId, setEditingDateId] = useState<number | null>(null)
  const [editDate, setEditDate] = useState('')
  const [dateError, setDateError] = useState<string | null>(null)
  const [savingDate, setSavingDate] = useState(false)
  const [savingUsageId, setSavingUsageId] = useState<number | null>(null)
  const [usageError, setUsageError] = useState<{ id: number; message: string } | null>(null)

  async function load() {
    setLoading(true)
    try {
      setMatches(await getMatches())
      setError(null)
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error desconocido')
    } finally {
      setLoading(false)
    }
  }

  useEffect(() => {
    void load()
  }, [])

  function startEdit(match: Match) {
    setEditingId(match.id)
    setEditGoals1(match.team1Goals !== null ? String(match.team1Goals) : '0')
    setEditGoals2(match.team2Goals !== null ? String(match.team2Goals) : '0')
    setEditBadInput(false)
    setEditError(null)
    setError(null)
  }

  function cancelEdit() {
    setEditingId(null)
    setEditBadInput(false)
    setEditError(null)
  }

  function handleGoalsChange(setter: (value: string) => void, e: React.ChangeEvent<HTMLInputElement>) {
    if (e.target.validity.badInput) {
      setEditBadInput(true)
      return
    }
    setEditBadInput(false)
    setter(e.target.value)
  }

  async function saveResult(id: number) {
    if (editBadInput) {
      setEditError('Introduce números enteros mayores o iguales que 0.')
      return
    }
    const team1Goals = parseGoals(editGoals1)
    const team2Goals = parseGoals(editGoals2)
    if (team1Goals === undefined || team2Goals === undefined) {
      setEditError('Introduce números enteros mayores o iguales que 0.')
      return
    }
    if ((team1Goals === null) !== (team2Goals === null)) {
      setEditError('Introduce los goles de ambos equipos o deja las dos cajas vacías.')
      return
    }

    setSaving(true)
    setEditError(null)
    setError(null)
    try {
      const updated = await updateMatchResult(id, team1Goals, team2Goals)
      setMatches((prev) => prev.map((m) => (m.id === id ? updated : m)))
      cancelEdit()
    } catch (e) {
      setEditError(e instanceof Error ? e.message : 'Error desconocido')
    } finally {
      setSaving(false)
    }
  }

  function handleEditKeyDown(e: React.KeyboardEvent) {
    if (e.key === 'Enter' && editingId !== null) {
      e.preventDefault()
      void saveResult(editingId)
    }
    if (e.key === 'Escape') cancelEdit()
  }

  function startDateEdit(match: Match) {
    setEditingDateId(match.id)
    setEditDate(match.date)
    setDateError(null)
    setError(null)
  }

  function cancelDateEdit() {
    setEditingDateId(null)
    setDateError(null)
  }

  async function saveDate(id: number) {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(editDate)) {
      setDateError('Indica una fecha válida.')
      return
    }

    setSavingDate(true)
    setDateError(null)
    setError(null)
    try {
      const updated = await updateMatchDate(id, editDate)
      setMatches((prev) => prev
        .map((m) => (m.id === id ? updated : m))
        .sort((a, b) => b.date.localeCompare(a.date) || b.id - a.id))
      cancelDateEdit()
    } catch (e) {
      setDateError(e instanceof Error ? e.message : 'Error desconocido')
    } finally {
      setSavingDate(false)
    }
  }

  function handleDateKeyDown(e: React.KeyboardEvent) {
    if (e.key === 'Enter' && editingDateId !== null) {
      e.preventDefault()
      void saveDate(editingDateId)
    }
    if (e.key === 'Escape') cancelDateEdit()
  }

  async function handleLevelUsageChange(match: Match, usedForLevelCalculation: boolean) {
    setSavingUsageId(match.id)
    setUsageError(null)
    try {
      const updated = await updateMatchLevelUsage(match.id, usedForLevelCalculation)
      setMatches((prev) => prev.map((m) => (m.id === updated.id ? updated : m)))
    } catch (e) {
      setUsageError({ id: match.id, message: e instanceof Error ? e.message : 'Error desconocido' })
    } finally {
      setSavingUsageId(null)
    }
  }

  async function handleDelete(match: Match) {
    if (!window.confirm(`¿Borrar el partido del ${formatDate(match.date)}?`)) return
    setError(null)
    try {
      await deleteMatch(match.id)
      setMatches((prev) => prev.filter((m) => m.id !== match.id))
      if (editingId === match.id) cancelEdit()
      if (editingDateId === match.id) cancelDateEdit()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error desconocido')
    }
  }

  return (
    <section className="matches-section">
      <div className="section-head">
        <h2>Partidos</h2>
        <button type="button" className="link-btn" onClick={() => void load()} disabled={loading}>
          <RefreshCw size={15} />
          Actualizar
        </button>
      </div>
      <p className="matches-help">
        En <strong>Niveles</strong>, «Usado» marca los partidos que ya contaron para ajustar niveles y los excluye de futuros cálculos.
        Desmárcalo para que el partido pueda volver a contar la próxima vez que guardes un resultado. Cambiar esta casilla no modifica los niveles actuales.
      </p>

      {error && <p className="error">{error}</p>}

      {loading ? (
        <div className="loading-state">
          <div className="spinner" />
          Cargando partidos…
        </div>
      ) : matches.length === 0 ? (
        <div className="empty-state">
          <Trophy size={48} strokeWidth={1.5} />
          <h2>Todavía no hay partidos</h2>
          <p>Al hacer los equipos se guardará el partido aquí, a la espera del resultado.</p>
          <button className="split-btn" onClick={onGoHome}>
            <Shuffle size={18} />
            Ir a hacer equipos
          </button>
        </div>
      ) : (
        <div className="matches-list">
          <div className="matches-head" aria-hidden="true">
            <span>Fecha</span>
            <span className="team1-head">Equipo 1</span>
            <span className="team2-head">Equipo 2</span>
            <span>Resultado</span>
            <span>Niveles</span>
            <span />
          </div>
          <ul className="matches-items">
            {matches.map((match) => (
              <li key={match.id} className={`match-card${editingDateId === match.id ? ' date-editing' : ''}`}>
                {editingDateId === match.id ? (
                  <div className="date-edit-row">
                    <input
                      type="date"
                      value={editDate}
                      onChange={(e) => { setEditDate(e.target.value); setDateError(null) }}
                      onKeyDown={handleDateKeyDown}
                      aria-label="Fecha del partido"
                      autoFocus
                    />
                    <button
                      type="button"
                      className="link-btn"
                      onClick={() => void saveDate(match.id)}
                      disabled={savingDate}
                      aria-label="Guardar fecha"
                      title="Guardar fecha"
                    >
                      <Check size={16} />
                      Guardar
                    </button>
                    <button
                      type="button"
                      className="icon-btn"
                      onClick={cancelDateEdit}
                      aria-label="Cancelar"
                      title="Cancelar"
                    >
                      <X size={16} />
                    </button>
                    {dateError && <p className="result-edit-error">{dateError}</p>}
                  </div>
                ) : (
                  <div className="match-date">
                    <button
                      type="button"
                      className="date-display"
                      onClick={() => startDateEdit(match)}
                      title="Editar fecha"
                      aria-label={`Editar fecha: ${formatDate(match.date)}`}
                    >
                      <span>{formatDate(match.date)}</span>
                      <Pencil size={12} />
                    </button>
                  </div>
                )}
                <div className="match-team match-team-1">
                  <span className="match-field-label team1-head">Equipo 1</span>
                  <ul className="match-players">
                    {match.team1.map((name) => <li key={name}>{name}</li>)}
                  </ul>
                </div>
                <div className="match-team match-team-2">
                  <span className="match-field-label team2-head">Equipo 2</span>
                  <ul className="match-players">
                    {match.team2.map((name) => <li key={name}>{name}</li>)}
                  </ul>
                </div>
                <div className="match-result-cell">
                  <span className="match-field-label">Resultado</span>
                  {editingId === match.id ? (
                    <>
                      <span className="result-mode-label">
                        {isFirstResult(match) ? 'Introducir resultado' : 'Editar resultado'}
                      </span>
                      <div className="result-edit">
                        <div className="result-goals">
                          <input
                            type="number"
                            min="0"
                            step="1"
                            value={editGoals1}
                            onChange={(e) => handleGoalsChange(setEditGoals1, e)}
                            onKeyDown={handleEditKeyDown}
                            aria-label="Goles equipo 1"
                          />
                          <span className="result-dash">-</span>
                          <input
                            type="number"
                            min="0"
                            step="1"
                            value={editGoals2}
                            onChange={(e) => handleGoalsChange(setEditGoals2, e)}
                            onKeyDown={handleEditKeyDown}
                            aria-label="Goles equipo 2"
                          />
                        </div>
                        <button
                          type="button"
                          className="link-btn"
                          onClick={() => void saveResult(match.id)}
                          disabled={saving}
                          aria-label={isFirstResult(match) ? 'Guardar resultado' : 'Actualizar resultado'}
                          title={isFirstResult(match) ? 'Guardar resultado' : 'Actualizar resultado'}
                        >
                          <Check size={16} />
                          {isFirstResult(match) ? 'Guardar' : 'Actualizar'}
                        </button>
                        <button
                          type="button"
                          className="icon-btn"
                          onClick={cancelEdit}
                          aria-label="Cancelar"
                          title="Cancelar"
                        >
                          <X size={16} />
                        </button>
                      </div>
                      {editError && <p className="result-edit-error">{editError}</p>}
                    </>
                  ) : (
                    <div className="result-display">
                      {match.team1Goals !== null && match.team2Goals !== null
                        ? <strong className="result-value">{match.team1Goals} - {match.team2Goals}</strong>
                        : <span className="pending-badge">Pendiente</span>}
                      <button
                        type="button"
                        className="link-btn"
                        onClick={() => startEdit(match)}
                      >
                        <Pencil size={13} />
                        {isFirstResult(match) ? 'Introducir' : 'Editar'}
                      </button>
                    </div>
                  )}
                </div>
                <div className="match-level-usage">
                  <span className="match-field-label">Niveles</span>
                  <label
                    className="level-usage-label"
                    title="Marcado: el partido no se volverá a usar para ajustar niveles. Desmarcado: podrá contar la próxima vez que guardes un resultado."
                  >
                    <input
                      type="checkbox"
                      checked={match.usedForLevelCalculation}
                      disabled={savingUsageId === match.id}
                      onChange={(e) => void handleLevelUsageChange(match, e.target.checked)}
                      aria-label={`Usado para cálculo de niveles (${formatDate(match.date)})`}
                    />
                    <span>{match.usedForLevelCalculation ? 'Usado' : 'Sin usar'}</span>
                  </label>
                  {usageError?.id === match.id && <p className="result-edit-error">{usageError.message}</p>}
                </div>
                <div className="match-actions">
                  <button
                    type="button"
                    className="icon-btn danger"
                    onClick={() => void handleDelete(match)}
                    aria-label="Borrar partido"
                    title="Borrar partido"
                  >
                    <Trash2 size={15} />
                  </button>
                </div>
              </li>
            ))}
          </ul>
        </div>
      )}
    </section>
  )
}
