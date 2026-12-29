import { useState } from 'react'
import { Plus, Pencil, Trash2, Check, X, Shuffle } from 'lucide-react'
import { createPlayer, updatePlayer, deletePlayer, formatLevelAdjust, type Player } from '../api'

interface PlayersProps {
  players: Player[]
  onRefresh: () => Promise<void>
  onGoHome: () => void
}

function parseLabels(value: string): string[] {
  const seen = new Set<string>()
  const labels: string[] = []

  for (const raw of value.split(',')) {
    const label = raw.trim()
    if (!label) continue

    const key = label.toLowerCase()
    if (seen.has(key)) continue

    seen.add(key)
    labels.push(label)
  }

  return labels
}

export default function Players({ players, onRefresh, onGoHome }: PlayersProps) {
  const [name, setName] = useState('')
  const [level, setLevel] = useState('')
  const [labels, setLabels] = useState('')
  const [editing, setEditing] = useState<Player | null>(null)
  const [editLevel, setEditLevel] = useState('')
  const [editLabels, setEditLabels] = useState('')
  const [error, setError] = useState<string | null>(null)

  async function handleAdd(e: React.FormEvent) {
    e.preventDefault()
    try {
      await createPlayer(name.trim(), Number(level), parseLabels(labels))
      setName('')
      setLevel('')
      setLabels('')
      setError(null)
      await onRefresh()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error desconocido')
    }
  }

  function startEdit(player: Player) {
    setEditing(player)
    setEditLevel(String(player.level))
    setEditLabels(player.labels.join(', '))
  }

  async function handleUpdate() {
    if (!editing) return
    try {
      await updatePlayer(editing.name, Number(editLevel), parseLabels(editLabels))
      setEditing(null)
      setError(null)
      await onRefresh()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error desconocido')
    }
  }

  function handleEditKeyDown(e: React.KeyboardEvent) {
    if (e.key === 'Enter') {
      e.preventDefault()
      void handleUpdate()
    }
    if (e.key === 'Escape') setEditing(null)
  }

  async function handleDelete(playerName: string) {
    try {
      await deletePlayer(playerName)
      setError(null)
      await onRefresh()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Error desconocido')
    }
  }

  return (
    <section>
      <h2>Jugadores</h2>
      <p className="level-help">
        El nivel efectivo es el nivel original más el ajuste acumulado por rachas de victorias o derrotas.
      </p>

      {error && <p className="error">{error}</p>}

      <form onSubmit={handleAdd} className="add-form">
        <input
          placeholder="Nombre"
          value={name}
          onChange={(e) => setName(e.target.value)}
          required
        />
        <input
          type="number"
          placeholder="Nivel (1–100)"
          min={1}
          max={100}
          value={level}
          onChange={(e) => setLevel(e.target.value)}
          required
        />
        <input
          className="labels-input"
          placeholder="Etiquetas (p. ej. portero, defensa)"
          value={labels}
          onChange={(e) => setLabels(e.target.value)}
        />
        <button type="submit" className="icon-btn" aria-label="Añadir">
          <Plus size={18} />
        </button>
      </form>

      <table>
        <thead>
          <tr>
            <th>Nombre</th>
            <th>Nivel</th>
            <th>Ajuste</th>
            <th>Etiquetas</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {players.map((p) =>
            editing?.name === p.name ? (
              <tr key={p.name}>
                <td>{p.name}</td>
                <td>
                  <input
                    type="number"
                    className="inline-number"
                    min={1}
                    max={100}
                    value={editLevel}
                    onChange={(e) => setEditLevel(e.target.value)}
                    onKeyDown={handleEditKeyDown}
                    required
                    autoFocus
                  />
                </td>
                <td className="level-adjust-cell">
                  {editing.levelAdjust !== 0 ? (
                    <span
                      className={`level-adjust-chip ${editing.levelAdjust > 0 ? 'positive' : 'negative'}`}
                      title={`Nivel original: ${editing.baseLevel}`}
                    >
                      {formatLevelAdjust(editing.levelAdjust)}
                    </span>
                  ) : (
                    <span className="muted">—</span>
                  )}
                </td>
                <td>
                  <input
                    className="inline-labels"
                    placeholder="Etiquetas separadas por comas"
                    value={editLabels}
                    onChange={(e) => setEditLabels(e.target.value)}
                    onKeyDown={handleEditKeyDown}
                  />
                </td>
                <td className="row-actions">
                  <button type="button" className="icon-btn" aria-label="Guardar" onClick={handleUpdate}>
                    <Check size={16} />
                  </button>
                  <button type="button" className="icon-btn" aria-label="Cancelar" onClick={() => setEditing(null)}>
                    <X size={16} />
                  </button>
                </td>
              </tr>
            ) : (
              <tr key={p.name}>
                <td>{p.name}</td>
                <td className="level-cell">
                  <strong>{p.level}</strong>
                  {p.levelAdjust !== 0 && (
                    <span className="level-base muted">base {p.baseLevel}</span>
                  )}
                </td>
                <td className="level-adjust-cell">
                  {p.levelAdjust !== 0 ? (
                    <span
                      className={`level-adjust-chip ${p.levelAdjust > 0 ? 'positive' : 'negative'}`}
                      title={`Nivel original ${p.baseLevel}, ajuste ${formatLevelAdjust(p.levelAdjust)} → nivel efectivo ${p.level}`}
                    >
                      {formatLevelAdjust(p.levelAdjust)}
                    </span>
                  ) : (
                    <span className="muted">—</span>
                  )}
                </td>
                <td>
                  <div className="labels-cell">
                    {p.labels.length === 0 ? (
                      <span className="muted">—</span>
                    ) : (
                      p.labels.map((label) => (
                        <span key={label} className="label-chip">
                          {label}
                        </span>
                      ))
                    )}
                  </div>
                </td>
                <td className="row-actions">
                  <button className="icon-btn" aria-label="Editar" onClick={() => startEdit(p)}>
                    <Pencil size={16} />
                  </button>
                  <button className="icon-btn danger" aria-label="Eliminar" onClick={() => handleDelete(p.name)}>
                    <Trash2 size={16} />
                  </button>
                </td>
              </tr>
            ),
          )}
        </tbody>
      </table>

      <button
        className="split-btn go-home-btn"
        onClick={onGoHome}
        disabled={players.length < 4}
      >
        <Shuffle size={18} />
        Ir a hacer equipos
      </button>
    </section>
  )
}
