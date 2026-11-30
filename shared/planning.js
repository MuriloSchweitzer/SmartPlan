import { addDays, priority, startOfWeek } from './planningTime.js';

const MINUTE = 60_000;
const active = (task) => !['completed', 'cancelled'].includes(task.status);
const duration = (intervals) => intervals.reduce((sum, [start, end]) => sum + (end - start) / MINUTE, 0);

// Merge intervals so overlapping availability or blocks never count twice.
function merge(intervals) {
  const result = [];
  for (const [start, end] of intervals.filter(([from, to]) => to > from).sort((a, b) => a[0] - b[0])) {
    const previous = result.at(-1);
    if (previous && start <= previous[1]) previous[1] = Math.max(previous[1], end);
    else result.push([start, end]);
  }
  return result;
}

// Reserve only free time, splitting windows at the reservation boundaries.
function reserve(windows, from, to, limit = Infinity) {
  let reserved = 0;
  const free = [];
  const intervals = [];
  for (const [start, end] of windows) {
    const left = Math.max(start, from);
    const right = Math.min(end, to, left + (limit - reserved) * MINUTE);
    if (right > left) {
      reserved += (right - left) / MINUTE;
      intervals.push([left, right]);
      if (start < left) free.push([start, left]);
      if (right < end) free.push([right, end]);
    } else free.push([start, end]);
  }
  return { free, reserved, intervals };
}

/**
 * Capacity estimate for the selected week, based on the current profile.
 * Includes unfinished tasks due by week end, fixed tasks in the week, and
 * time already assigned in this week to tasks with later deadlines.
 * Respects deadlines and fixed times; never changes the saved calendar.
 */
export function planWeek(profile, week, now = new Date()) {
  const weekStart = startOfWeek(week);
  const weekEnd = addDays(weekStart, 7).getTime();
  const from = Math.min(weekEnd, Math.max(weekStart.getTime(), Math.ceil(now.getTime() / MINUTE) * MINUTE));
  const tasks = profile.tasks.filter(active);
  const executed = new Map();
  for (const entry of profile.history) executed.set(entry.taskId, (executed.get(entry.taskId) || 0) + Number(entry.duration || 0));

  const windows = [];
  for (const window of profile.availability) {
    const day = addDays(weekStart, Number(window.day) - 1);
    const [startHour, startMinute] = window.start.split(':').map(Number);
    const [endHour, endMinute] = window.end.split(':').map(Number);
    const start = new Date(day.getTime() + (startHour * 60 + startMinute) * MINUTE);
    const end = new Date(day.getTime() + (endHour * 60 + endMinute) * MINUTE);
    windows.push([Math.max(from, start.getTime()), Math.min(weekEnd, end.getTime())]);
  }
  let free = merge(windows);
  const availableMinutes = duration(free);
  const demand = [];
  const generatedBlocks = [];
  const record = (item, allocation) => {
    for (const [start, end] of allocation.intervals) generatedBlocks.push({ taskId: item.task.id, start: new Date(start), end: new Date(end) });
  };
  for (const task of tasks) {
    const remaining = Math.max(0, Number(task.duration) - (executed.get(task.id) || 0));
    if (!remaining) continue;
    const deadline = new Date(task.deadline).getTime();
    const blocks = merge(profile.agenda
      .filter((block) => block.taskId === task.id && !['cancelled', 'missed', 'executed'].includes(block.status))
      .map((block) => [Math.max(from, new Date(block.start).getTime()), Math.min(weekEnd, deadline, new Date(block.end).getTime())]));
    const fixedStart = new Date(task.fixedStart).getTime();
    const fixedEnd = new Date(task.fixedEnd).getTime();
    const fixedInWeek = task.mode === 'fixed' && fixedStart < weekEnd && fixedEnd > from;
    const required = deadline < weekEnd || fixedInWeek ? remaining : Math.min(remaining, duration(blocks));
    if (required <= 0) continue;
    demand.push({ task, deadline, required, blocks, allocated: 0, planned: 0, fixedStart, fixedEnd });
  }

  // Fixed appointments reserve their original times before flexible tasks.
  for (const item of demand.filter((entry) => entry.task.mode === 'fixed').sort((a, b) => a.fixedStart - b.fixedStart)) {
    for (const [start, end] of item.blocks) {
      const kept = reserve(free, Math.max(start, item.fixedStart), Math.min(end, item.fixedEnd), item.required - item.allocated);
      free = kept.free;
      item.allocated += kept.reserved;
    }
    item.planned = item.allocated;
    const allocation = reserve(free, Math.max(from, item.fixedStart), Math.min(weekEnd, item.deadline, item.fixedEnd), item.required - item.allocated);
    free = allocation.free;
    item.allocated += allocation.reserved;
    record(item, allocation);
  }
  const flexible = demand.filter((entry) => entry.task.mode !== 'fixed')
    .sort((a, b) => priority(b.task, now) - priority(a.task, now) || a.deadline - b.deadline);

  // Preserve valid calendar reservations, including manual blocks.
  for (const item of flexible) {
    for (const [start, end] of item.blocks) {
      const allocation = reserve(free, start, end, item.required - item.allocated);
      free = allocation.free;
      item.allocated += allocation.reserved;
    }
    item.planned = item.allocated;
  }
  const plannedMinutes = demand.reduce((sum, item) => sum + item.planned, 0);
  for (const item of flexible) {
    const allocation = reserve(free, from, Math.min(weekEnd, item.deadline), item.required - item.allocated);
    free = allocation.free;
    item.allocated += allocation.reserved;
    record(item, allocation);
  }
  const requiredMinutes = demand.reduce((sum, item) => sum + item.required, 0);
  const unallocated = demand
    .map((item) => ({
      task: item.task,
      missingMinutes: Math.max(0, Math.ceil(item.required - item.allocated)),
      overdue: item.deadline <= now.getTime(),
    }))
    .filter((item) => item.missingMinutes > 0);
  return {
    availableMinutes: Math.floor(availableMinutes),
    requiredMinutes: Math.ceil(requiredMinutes),
    plannedMinutes: Math.floor(plannedMinutes),
    deficitMinutes: unallocated.reduce((sum, item) => sum + item.missingMinutes, 0),
    unplannedMinutes: Math.max(0, Math.ceil(requiredMinutes - plannedMinutes)),
    unallocated,
    weekEnded: weekEnd <= now.getTime(),
    generatedBlocks,
  };
}
