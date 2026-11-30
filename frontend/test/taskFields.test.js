import test from 'node:test';
import assert from 'node:assert/strict';
import { ratingForSave, ratingValue, taskRatings } from '../src/lib/taskFields.js';

test('três níveis preservam os extremos e o ponto médio da prioridade existente', () => {
  assert.deepEqual(taskRatings.map((item) => [item.value, item.label]), [[1, 'Baixo'], [3, 'Médio'], [5, 'Alto']]);
  assert.deepEqual([1, 2, 3, 4, 5].map(ratingValue), [1, 1, 3, 5, 5]);
});
test('editar outros campos preserva os valores antigos 2 e 4', () => {
  assert.equal(ratingForSave(1, 2), 2);
  assert.equal(ratingForSave(5, 4), 4);
  assert.equal(ratingForSave(3, 4), 3);
  assert.equal(ratingForSave(5), 5);
});
