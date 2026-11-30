import assert from 'node:assert/strict';
import test from 'node:test';
import { calculateCapacity } from '../src/lib/capacity.js';

process.env.TZ = 'America/Sao_Paulo';
const week = new Date('2030-01-07T00:00:00-03:00');
const at = (day, time) => `2030-01-${String(7 + day).padStart(2, '0')}T${time}:00-03:00`;
const task = (overrides = {}) => ({
  id: 'task', title: 'Atividade de teste', duration: 600, status: 'pending',
  mode: 'flexible', criticality: 3, impact: 3, deadline: at(6, '18:00'), ...overrides,
});
const window = (start = '08:00', end = '12:00') => ({ day: 1, start, end });
const block = (overrides = {}) => ({ taskId: 'task', start: at(0, '08:00'), end: at(0, '12:00'), status: 'planned', ...overrides });
const profile = (overrides = {}) => ({ tasks: [task()], availability: [window()], agenda: [block()], history: [], ...overrides });
const calculate = (data, now = week) => calculateCapacity(data, week, now);

test('10h de demanda e 4h disponíveis identificam 6h faltantes e a tarefa afetada', () => {
  const result = calculate(profile());
  assert.equal(result.availableMinutes, 240);
  assert.equal(result.requiredMinutes, 600);
  assert.equal(result.plannedMinutes, 240);
  assert.equal(result.deficitMinutes, 360);
  assert.equal(result.unallocated[0].task.id, 'task');
  assert.equal(result.unallocated[0].missingMinutes, 360);
});
test('demanda que cabe e já está planejada não gera sobrecarga', () => {
  const result = calculate(profile({ tasks: [task({ duration: 240 })] }));
  assert.equal(result.deficitMinutes, 0);
  assert.equal(result.unplannedMinutes, 0);
});
test('tempo livre sem blocos significa a planejar, sem inventar sobrecarga', () => {
  const result = calculate(profile({ tasks: [task({ duration: 120 })], agenda: [] }));
  assert.equal(result.deficitMinutes, 0);
  assert.equal(result.unplannedMinutes, 120);
});
test('histórico reduz a duração restante, concluídas e canceladas não consomem tempo', () => {
  const result = calculate(profile({
    tasks: [task(), task({ id: 'done', status: 'completed' }), task({ id: 'cancel', status: 'cancelled' })],
    history: [{ taskId: 'task', duration: 360 }],
  }));
  assert.equal(result.requiredMinutes, 240);
  assert.equal(result.deficitMinutes, 0);
});
test('intervalos de disponibilidade e blocos sobrepostos são contados uma vez', () => {
  const result = calculate(profile({
    availability: [window(), window('10:00', '14:00')],
    agenda: [block(), block()],
  }));
  assert.equal(result.availableMinutes, 360);
  assert.equal(result.plannedMinutes, 240);
  assert.equal(result.deficitMinutes, 240);
});
test('capacidade depois do prazo não resolve a falta de tempo anterior ao prazo', () => {
  const result = calculate(profile({ tasks: [task({ duration: 240, deadline: at(0, '10:00') })], agenda: [] }));
  assert.equal(result.availableMinutes, 240);
  assert.equal(result.deficitMinutes, 120);
});
test('horários que já passaram não são considerados disponíveis', () => {
  const result = calculate(profile({ tasks: [task({ duration: 240 })], agenda: [] }), new Date(at(0, '10:00')));
  assert.equal(result.availableMinutes, 120);
  assert.equal(result.deficitMinutes, 120);
});
test('tarefas com prazo futuro entram apenas pelo tempo reservado na semana', () => {
  assert.equal(calculate(profile({ tasks: [task({ deadline: '2030-01-20T18:00:00-03:00' })], agenda: [] })).requiredMinutes, 0);
  const result = calculate(profile({ tasks: [task({ deadline: '2030-01-20T18:00:00-03:00' })] }));
  assert.equal(result.requiredMinutes, 240);
  assert.equal(result.deficitMinutes, 0);
});
test('tarefas fixas fora da disponibilidade aparecem como não encaixadas', () => {
  const result = calculate(profile({ tasks: [task({ duration: 60, mode: 'fixed', fixedStart: at(0, '13:00'), fixedEnd: at(0, '14:00') })], agenda: [] }));
  assert.equal(result.deficitMinutes, 60);
});
test('sem disponibilidade todo o tempo restante é identificado como déficit', () => {
  const result = calculate(profile({ availability: [], agenda: [] }));
  assert.equal(result.availableMinutes, 0);
  assert.equal(result.deficitMinutes, 600);
});
test('reservas de semanas diferentes não são descontadas ou contadas duas vezes', () => {
  const result = calculate(profile({ agenda: [block({ start: '2030-01-14T08:00:00-03:00', end: '2030-01-14T12:00:00-03:00' })] }));
  assert.equal(result.plannedMinutes, 0);
  assert.equal(result.deficitMinutes, 360);
});
