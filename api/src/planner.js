import { loadProfile } from './profile.js';
import { planWeek } from '../../shared/planning.js';
import { startOfWeek, addDays } from '../../shared/planningTime.js';

export async function recalculateAgenda(client, userId, weekStart, now = new Date()) {
  const start = startOfWeek(weekStart);
  const end = addDays(start, 7);
  const cutoff = new Date(Math.max(start.getTime(), now.getTime()));
  // Preserve manual, executed and already-started blocks.
  await client.query(`
    DELETE FROM agenda_blocks
    WHERE user_id=$1 AND manual=FALSE AND status='planned'
      AND starts_at >= $2 AND starts_at < $3
  `, [userId, cutoff, end]);
  const profile = await loadProfile(userId, client);
  const result = planWeek(profile, start, now);
  for (const block of result.generatedBlocks) {
    await client.query(`
      INSERT INTO agenda_blocks(user_id,task_id,starts_at,ends_at,status,manual)
      VALUES($1,$2,$3,$4,'planned',FALSE)
    `, [userId, block.taskId, block.start, block.end]);
  }
  return { unallocatedCount: result.unallocated.length, deficitMinutes: result.deficitMinutes };
}
