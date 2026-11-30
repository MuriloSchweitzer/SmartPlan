import { useState } from 'react';
import { formatMinutes, formatTime, sameDay, startOfWeek } from '../lib/format.js';
import { calculateCapacity } from '../lib/capacity.js';
import CapacitySummary from '../components/CapacitySummary.jsx';

export default function Dashboard({ profile, onNavigate, onNewTask }) {
  const [now] = useState(() => new Date());
  const week = startOfWeek(now);
  const pending = profile.tasks.filter((task) => !['completed', 'cancelled'].includes(task.status)).length;
  const completed = profile.tasks.filter((task) => task.status === 'completed').length;
  const capacity = calculateCapacity(profile, week, now);
  const todayBlocks = profile.agenda.filter((block) => sameDay(block.start, now)).sort((first, second) => new Date(first.start) - new Date(second.start));
  const taskFor = (id) => profile.tasks.find((task) => task.id === id);

  return <div className="dashboard-page">
    <header className="dashboard-head"><div><h1>Olá, {profile.user.name.split(' ')[0]}!</h1><p>Veja como está seu planejamento.</p></div><div><button className="wpf-button" onClick={() => onNewTask(null)}>＋&nbsp; Nova tarefa</button><button className="wpf-button primary" onClick={() => onNavigate('agenda')}>▦&nbsp; Gerar agenda</button></div></header>
    <section className="stats-grid">
      <article className="card stat-card"><span>Tarefas pendentes</span><strong>{pending}</strong></article>
      <article className="card stat-card"><span>Tarefas concluídas</span><strong>{completed}</strong></article>
      <article className="card stat-card"><span>Horas disponíveis restantes</span><strong>{formatMinutes(capacity.availableMinutes)}</strong></article>
      <article className="card stat-card"><span>Horas de tarefas restantes</span><strong>{formatMinutes(capacity.requiredMinutes)}</strong></article>
    </section>
    <CapacitySummary capacity={capacity} />
    <section className="card workflow-strip"><span>PLANEJA</span><i /><span>PRIORIZA</span><i /><span>ALERTA</span><i /><span>ENTREGA</span></section>
    <h2 className="section-title">Plano de hoje</h2>
    <div className="wpf-table"><div className="wpf-table-head"><span>Horário</span><span>Tarefa</span><span>Estado</span></div>{todayBlocks.length ? todayBlocks.map((block) => <div className="wpf-table-row" key={block.id}><span>{formatTime(block.start)}–{formatTime(block.end)}</span><span>{taskFor(block.taskId)?.title || 'Tarefa'}</span><span>{block.manual ? 'Manual' : 'Planejado'}</span></div>) : <div className="table-empty">Nenhum bloco planejado para hoje.</div>}</div>
  </div>;
}
