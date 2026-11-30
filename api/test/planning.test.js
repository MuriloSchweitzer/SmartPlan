import assert from 'node:assert/strict';
import test from 'node:test';
import { planWeek } from '../../shared/planning.js';

const week = new Date('2030-01-07T00:00:00-03:00');
const at = (time) => `2030-01-07T${time}:00-03:00`;
const task = (changes = {}) => ({ id: 'task', title: 'Teste', duration: 60, status: 'pending', mode: 'flexible', criticality: 3, impact: 3, deadline: at('18:00'), ...changes });
const profile = (changes = {}) => ({ tasks: [task()], availability: [{ day: 1, start: '08:00', end: '12:00' }], agenda: [], history: [], ...changes });
const minutes = (blocks) => blocks.reduce((sum, block) => sum + (new Date(block.end) - new Date(block.start)) / 60000, 0);
const manual = { taskId: 'task', start: at('08:00'), end: at('09:00'), status: 'manual', manual: true };

for (const mode of ['flexible', 'fixed']) {
  test(`${mode}: reserva manual completa não é duplicada`, () => {
    const result = planWeek(profile({ tasks: [task({ mode, fixedStart: at('08:00'), fixedEnd: at('09:00') })], agenda: [manual] }), week, week);
    assert.equal(result.generatedBlocks.length, 0);
    assert.equal(result.plannedMinutes, 60);
    assert.equal(result.deficitMinutes, 0);
  });
}
test('reserva manual parcial recebe somente o tempo restante, sem sobreposição', () => {
  const result = planWeek(profile({ tasks: [task({ duration: 90 })], agenda: [manual] }), week, week);
  assert.equal(minutes(result.generatedBlocks), 30);
  assert.ok(result.generatedBlocks.every((block) => block.start >= new Date(manual.end)));
});
test('janela é aproveitada parcialmente até o prazo', () => {
  const result = planWeek(profile({ tasks: [task({ duration: 240, deadline: at('10:00') })] }), week, week);
  assert.equal(minutes(result.generatedBlocks), 120);
  assert.equal(result.deficitMinutes, 120);
  assert.ok(result.generatedBlocks.every((block) => block.end <= new Date(at('10:00'))));
});
for (const duration of [1, 10]) {
  test(`duração de ${duration} minuto(s) é agendada`, () => {
    const result = planWeek(profile({ tasks: [task({ duration })] }), week, week);
    assert.equal(minutes(result.generatedBlocks), duration);
    assert.equal(result.deficitMinutes, 0);
  });
}
test('não cria blocos no passado nem sobrepõe tarefas de prioridades diferentes', () => {
  const now = new Date(at('09:43'));
  const result = planWeek(profile({ tasks: [task({ duration: 90 }), task({ id: 'other', duration: 90, criticality: 5 })] }), week, now);
  assert.equal(minutes(result.generatedBlocks), 137);
  assert.equal(result.deficitMinutes, 43);
  for (const block of result.generatedBlocks) assert.ok(block.start >= now);
  const sorted = result.generatedBlocks.toSorted((a, b) => a.start - b.start);
  for (let i = 1; i < sorted.length; i++) assert.ok(sorted[i].start >= sorted[i - 1].end);
});
test('resultado independe do fuso horário do servidor', () => {
  const previous = process.env.TZ;
  process.env.TZ = 'UTC';
  const utc = planWeek(profile(), week, week);
  process.env.TZ = 'America/Sao_Paulo';
  const brazil = planWeek(profile(), week, week);
  if (previous === undefined) delete process.env.TZ; else process.env.TZ = previous;
  assert.deepEqual(utc, brazil);
  assert.equal(utc.generatedBlocks[0].start.toISOString(), '2030-01-07T11:00:00.000Z');
});
