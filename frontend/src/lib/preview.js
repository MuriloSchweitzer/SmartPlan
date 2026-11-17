import { addDays, startOfWeek } from './format.js';

const id = (number) => `00000000-0000-4000-8000-${String(number).padStart(12, '0')}`;
const week = startOfWeek(new Date());
const at = (day, hour, minute = 0) => {
  const date = addDays(week, day);
  date.setHours(hour, minute, 0, 0);
  return date.toISOString();
};
const categories = [
  { id: id(1), name: 'Estudo', color: '#6558e8' },
  { id: id(2), name: 'Trabalho', color: '#168e9b' },
  { id: id(3), name: 'Pessoal', color: '#f1715b' },
];
const tasks = [
  { id: id(11), categoryId: id(1), title: 'Estudar para a prova', description: 'Revisar os assuntos principais e resolver exercícios.', context: 'Estudo', deadline: at(4, 18), mode: 'flexible', duration: 120, criticality: 3, impact: 3, fixedStart: null, fixedEnd: null, status: 'pending', createdAt: at(0, 8), completedAt: null },
  { id: id(12), categoryId: id(2), title: 'Preparar apresentação', description: 'Organizar conteúdo e conferir os slides.', context: 'Trabalho', deadline: at(3, 17), mode: 'flexible', duration: 90, criticality: 4, impact: 4, fixedStart: null, fixedEnd: null, status: 'pending', createdAt: at(0, 8), completedAt: null },
  { id: id(13), categoryId: id(3), title: 'Planejar a semana', description: '', context: 'Pessoal', deadline: at(5, 12), mode: 'flexible', duration: 60, criticality: 2, impact: 2, fixedStart: null, fixedEnd: null, status: 'completed', createdAt: at(0, 8), completedAt: at(0, 10) },
];

export const previewProfile = {
  user: { id: id(100), name: 'Usuário de exemplo', email: 'exemplo@smartplan.local', createdAt: at(0, 8) },
  categories,
  tasks,
  availability: [1, 2, 3, 4, 5].map((day) => ({ id: id(20 + day), day, start: '08:00', end: '18:00' })),
  agenda: [
    { id: id(31), taskId: id(11), start: at(0, 9), end: at(0, 10), status: 'planned', manual: false },
    { id: id(32), taskId: id(11), start: at(1, 9), end: at(1, 10), status: 'planned', manual: false },
    { id: id(33), taskId: id(12), start: at(0, 11), end: at(0, 12, 30), status: 'planned', manual: false },
  ],
  history: [],
  updatedAt: new Date().toISOString(),
};

function invalid(message) { throw new Error(message); }

export function previewMutation(profile, path, options = {}) {
  const body = options.body ? JSON.parse(options.body) : {};
  const next = structuredClone(profile);
  const parts = path.split('/').filter(Boolean);
  const method = options.method || 'GET';
  if (path === '/profile/agenda/recalculate') return { profile: next, unallocatedCount: 0 };
  if (parts[1] === 'agenda' && parts[3] === 'move') {
    const block = next.agenda.find((item) => item.id === parts[2]);
    if (!block) invalid('Bloco não encontrado.');
    const start = new Date(body.start);
    const end = new Date(start.getTime() + new Date(block.end).getTime() - new Date(block.start).getTime());
    const task = next.tasks.find((item) => item.id === block.taskId);
    const localDay = (start.getDay() + 6) % 7 + 1;
    const localStart = start.getHours() * 60 + start.getMinutes();
    const localEnd = end.getHours() * 60 + end.getMinutes();
    const allowed = next.availability.some((item) => {
      const [fromHour, fromMinute] = item.start.split(':').map(Number);
      const [toHour, toMinute] = item.end.split(':').map(Number);
      return item.day === localDay && localStart >= fromHour * 60 + fromMinute && localEnd <= toHour * 60 + toMinute;
    });
    if (!allowed || start.toDateString() !== end.toDateString()) invalid('Escolha um horário dentro da disponibilidade.');
    if (end > new Date(task.deadline)) invalid('O novo horário ultrapassa o prazo da tarefa.');
    if (next.agenda.some((item) => item.id !== block.id && start < new Date(item.end) && new Date(item.start) < end)) invalid('Este horário já está ocupado.');
    block.start = start.toISOString(); block.end = end.toISOString(); block.manual = true;
    if (task.mode === 'fixed') { task.fixedStart = block.start; task.fixedEnd = block.end; }
  } else if (parts[1] === 'tasks') {
    const task = next.tasks.find((item) => item.id === parts[2]);
    if (method === 'POST' && parts[3] === 'complete' && task) task.status = 'completed';
    else if (method === 'POST' && parts[3] === 'cancel' && task) task.status = 'cancelled';
    else if (method === 'DELETE' && task) { next.tasks = next.tasks.filter((item) => item.id !== task.id); next.agenda = next.agenda.filter((item) => item.taskId !== task.id); }
    else if (method === 'PUT' && task) Object.assign(task, body);
    else if (method === 'POST') next.tasks.unshift({ ...body, id: crypto.randomUUID(), status: 'pending', createdAt: new Date().toISOString(), completedAt: null });
    else invalid('Tarefa não encontrada.');
  } else if (parts[1] === 'categories') {
    if (method === 'POST') next.categories.push({ ...body, id: crypto.randomUUID() });
    else if (method === 'PUT') Object.assign(next.categories.find((item) => item.id === parts[2]), body);
    else if (method === 'DELETE') next.categories = next.categories.filter((item) => item.id !== parts[2]);
  } else if (parts[1] === 'availability') {
    if (method === 'POST') for (const day of body.days) next.availability.push({ id: crypto.randomUUID(), day, start: body.start, end: body.end });
    else if (method === 'DELETE') next.availability = next.availability.filter((item) => item.id !== parts[2]);
  } else if (parts[1] === 'history' && method === 'POST') {
    next.history.unshift({ id: crypto.randomUUID(), taskId: body.taskId, start: body.start, end: body.end, duration: Math.ceil((new Date(body.end) - new Date(body.start)) / 60_000) });
    const task = next.tasks.find((item) => item.id === body.taskId);
    if (task) task.status = body.complete ? 'completed' : 'ongoing';
  } else if (path === '/profile' && method === 'PUT') {
    next.user.name = body.name;
  } else invalid('Operação indisponível na prévia local.');
  next.updatedAt = new Date().toISOString();
  return { profile: next };
}
