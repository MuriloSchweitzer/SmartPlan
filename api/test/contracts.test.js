import assert from 'node:assert/strict';
import test from 'node:test';
process.env.DATABASE_URL ||= 'postgresql://smartplan:smartplan_local@localhost:5432/smartplan';
process.env.JWT_SECRET ||= 'smartplan-test-secret-with-at-least-32-characters';
const { hashPassword, signToken, verifyToken } = await import('../src/security.js');
const { profileSchema, passwordSchema, taskSchema } = await import('../src/validation.js');

test('troca da senha invalida sessão anterior e permite sessão renovada', () => {
  const user = '00000000-0000-4000-8000-000000000100';
  const oldHash = hashPassword('senha-anterior');
  const newHash = hashPassword('senha-nova');
  const oldToken = signToken(user, oldHash);
  assert.equal(verifyToken(oldToken, oldHash), user);
  assert.equal(verifyToken(oldToken, newHash), null);
  assert.equal(verifyToken(signToken(user, newHash), newHash), user);
  assert.equal(verifyToken(oldToken + 'alterado', oldHash), null);
});
test('perfil não oferece caminho alternativo de alteração de senha', () => {
  assert.equal(profileSchema.safeParse({ name: 'Estudante', newPassword: 'outra-senha' }).success, false);
  assert.equal(passwordSchema.safeParse({ newPassword: 'outra-senha' }).success, false);
  assert.equal(passwordSchema.safeParse({ currentPassword: 'anterior', newPassword: 'outra-senha' }).success, true);
});
test('contrato de tarefa aceita apenas categoria, sem exigir contexto', () => {
  const parsed = taskSchema.parse({ title: 'Estudar', categoryId: '00000000-0000-4000-8000-000000000001', deadline: '2030-01-07T18:00:00-03:00', mode: 'flexible', duration: 10, criticality: 3, impact: 5 });
  assert.equal(parsed.context, undefined);
  assert.equal(parsed.duration, 10);
});
