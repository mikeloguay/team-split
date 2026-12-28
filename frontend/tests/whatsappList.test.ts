import { test } from 'node:test'
import assert from 'node:assert/strict'
import { parseWhatsAppList, nameSimilarity, matchPlayers, hungarian } from '../src/whatsappList.ts'
import type { Player } from '../src/api.ts'

const sample = `Martes 21:00

1. Canca
2. Roberto 
3. Jose
4. Ale
5. Dani
6. Antonio 
7. Juani
8. Tito
9. Sergio
10. Miki

Reservas
1. Pablo
2. Iván 3.  
4.
5.
6. `

test('parseWhatsAppList takes entries 1-10 and ignores Reservas', () => {
  assert.deepEqual(parseWhatsAppList(sample), [
    'Canca', 'Roberto', 'Jose', 'Ale', 'Dani',
    'Antonio', 'Juani', 'Tito', 'Sergio', 'Miki',
  ])
})

test('parseWhatsAppList ignores entries after 10 even without a section header', () => {
  const text = Array.from({ length: 14 }, (_, i) => `${i + 1}. P${i + 1}`).join('\n')
  assert.equal(parseWhatsAppList(text).length, 10)
  assert.equal(parseWhatsAppList(text)[9], 'P10')
})

test('parseWhatsAppList handles WhatsApp formatting, CRLF and blank slots', () => {
  const text = '*Martes 21:00*\r\n\r\n*1.* Canca\r\n2.\r\n3. _Iván_\r\n'
  assert.deepEqual(parseWhatsAppList(text), ['Canca', 'Iván'])
})

test('nameSimilarity matches spaces, accents and typos', () => {
  assert.equal(nameSimilarity('Jose M', 'JoseM'), 1)
  assert.equal(nameSimilarity('Iván', 'Ivan'), 1)
  assert.ok(nameSimilarity('Jose M', 'Jose Maria') > 0.85)
  assert.ok(nameSimilarity('Roberto', 'Rober') > 0.9)
  assert.ok(nameSimilarity('Pablo', 'Pabla') > 0.75)
  assert.ok(nameSimilarity('Miki', 'Sergio') < 0.7)
})

test('matchPlayers assigns each pasted name to a distinct player', () => {
  const players: Player[] = [
    { name: 'JoseM', level: 50, labels: [] },
    { name: 'JoseMaria', level: 60, labels: [] },
    { name: 'Canca', level: 70, labels: [] },
  ]
  const result = matchPlayers(['Canca', 'Jose', 'Jose M'], players)
  assert.deepEqual(result.selected, ['Canca', 'JoseMaria', 'JoseM'])
  assert.deepEqual(result.unmatched, [])
})

test('matchPlayers leaves uncertain names unmatched with suggestions', () => {
  const players: Player[] = [
    { name: 'Miguel', level: 50, labels: [] },
    { name: 'Canca', level: 70, labels: [] },
  ]
  const result = matchPlayers(['Canca', 'Miki'], players)
  assert.deepEqual(result.selected, ['Canca'])
  assert.deepEqual(result.unmatched, ['Miki'])
  assert.equal(result.matches[1].suggestions[0].player.name, 'Miguel')
})

test('hungarian finds the minimum-cost assignment', () => {
  // Fourth column is a dummy with cost 0, so one row stays unassigned.
  const cost = [
    [4, 1, 3, 0],
    [2, 0, 5, 0],
    [3, 2, 2, 0],
    [1, 4, 0, 0],
  ]
  const assignment = hungarian(cost)
  const total = assignment.reduce((sum, col, row) => sum + (col === -1 ? 0 : cost[row][col]), 0)
  assert.equal(new Set(assignment.filter((c) => c >= 0 && c < 3)).size, assignment.filter((c) => c >= 0 && c < 3).length)

  let best = Infinity
  const used = new Set<number>()
  const search = (row: number, acc: number) => {
    if (row === cost.length) { best = Math.min(best, acc); return }
    for (let col = 0; col < cost.length; col++) {
      if (used.has(col)) continue
      used.add(col)
      search(row + 1, acc + cost[row][col])
      used.delete(col)
    }
  }
  search(0, 0)
  assert.equal(total, best)
})
