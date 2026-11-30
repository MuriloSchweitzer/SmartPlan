// Product timezone matches manual movement validation and the classroom demo.
export function startOfWeek(value) {
  const parts = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Sao_Paulo', year: 'numeric', month: '2-digit', day: '2-digit' }).formatToParts(new Date(value));
  const get = (type) => Number(parts.find((part) => part.type === type).value);
  const localDate = new Date(Date.UTC(get('year'), get('month') - 1, get('day')));
  const weekday = (localDate.getUTCDay() + 6) % 7;
  return new Date(localDate.getTime() - weekday * 86400000 + 3 * 3600000);
}
export function addDays(value, days) { return new Date(new Date(value).getTime() + days * 86400000); }
export function priority(task, now = new Date()) {
  const hours = (new Date(task.deadline) - now) / 3600000;
  const urgency = hours <= 24 ? 5 : hours <= 72 ? 4 : hours <= 168 ? 3 : hours <= 336 ? 2 : 1;
  return Math.round((0.4 * Number(task.criticality) + 0.4 * urgency + 0.2 * Number(task.impact)) * 10) / 10;
}
