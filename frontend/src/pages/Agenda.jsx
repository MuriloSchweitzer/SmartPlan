import { useEffect, useRef, useState } from 'react';
import Icon from '../components/Icon.jsx';
import { addDays, formatDate, formatMinutes, formatTime, sameDay, toInputDate } from '../lib/format.js';

const hourHeight = 60;
const hours = Array.from({ length: 24 }, (_, index) => index);

export default function Agenda({ profile, week, onWeek, onSelectWeek, onMove, onRecalculate, onEditTask }) {
  const [selectedId, setSelectedId] = useState(null);
  const [activeTab, setActiveTab] = useState('details');
  const [draft, setDraft] = useState({ date: '', time: '' });
  const [panelError, setPanelError] = useState('');
  const dragging = useRef(false);
  const weekDays = Array.from({ length: 7 }, (_, index) => addDays(week, index));
  const taskFor = (id) => profile.tasks.find((task) => task.id === id);
  const selectedBlock = profile.agenda.find((block) => block.id === selectedId);
  const selectedTask = selectedBlock ? taskFor(selectedBlock.taskId) : null;
  const selectedCategory = selectedTask ? profile.categories.find((category) => category.id === selectedTask.categoryId) : null;

  useEffect(() => {
    if (!selectedId) return undefined;
    const handleEscape = (event) => { if (event.key === 'Escape') setSelectedId(null); };
    window.addEventListener('keydown', handleEscape);
    return () => window.removeEventListener('keydown', handleEscape);
  }, [selectedId]);

  function openBlock(block) {
    if (dragging.current) return;
    const local = toInputDate(block.start);
    setDraft({ date: local.slice(0, 10), time: local.slice(11, 16) });
    setPanelError('');
    setActiveTab('details');
    setSelectedId(block.id);
  }

  async function saveSchedule(event) {
    event.preventDefault();
    if (!selectedBlock) return;
    const start = new Date(`${draft.date}T${draft.time}`);
    if (Number.isNaN(start.getTime())) return setPanelError('Informe uma data e um horário válidos.');
    try {
      await onMove(selectedBlock, start);
      setPanelError('');
    } catch (error) { setPanelError(error.message); }
  }
  const available = profile.availability.reduce((sum, item) => {
    const [startHour, startMinute] = item.start.split(':').map(Number);
    const [endHour, endMinute] = item.end.split(':').map(Number);
    return sum + endHour * 60 + endMinute - startHour * 60 - startMinute;
  }, 0);
  const planned = profile.agenda.filter((block) => weekDays.some((day) => sameDay(block.start, day)))
    .reduce((sum, block) => sum + (new Date(block.end) - new Date(block.start)) / 60_000, 0);

  function topFor(value) {
    const date = new Date(value);
    return (date.getHours() * 60 + date.getMinutes()) / 60 * hourHeight;
  }

  async function drop(event, day) {
    event.preventDefault();
    const block = profile.agenda.find((item) => item.id === event.dataTransfer.getData('text/plain'));
    if (!block) return;
    const rect = event.currentTarget.getBoundingClientRect();
    const minutes = Math.max(0, Math.min(23 * 60 + 45, Math.round(((event.clientY - rect.top) / hourHeight * 60) / 15) * 15));
    const start = new Date(day);
    start.setHours(Math.floor(minutes / 60), minutes % 60, 0, 0);
    await onMove(block, start);
  }

  return <div className="agenda-page">
    <header className="agenda-head"><div><h1>Agenda semanal</h1><p>Semana de {formatDate(week, { day: '2-digit', month: '2-digit' })} a {formatDate(addDays(week, 6), { day: '2-digit', month: '2-digit', year: 'numeric' })}</p><span>Arraste uma tarefa para outro dia ou horário. Os blocos movidos manualmente serão preservados ao recalcular.</span></div><div className="agenda-controls"><button className="wpf-button small" onClick={() => onWeek(-1)}>‹</button><input type="date" value={toInputDate(week).slice(0, 10)} onChange={(event) => onSelectWeek(new Date(`${event.target.value}T12:00:00`))} /><button className="wpf-button small" onClick={() => onWeek(1)}>›</button><button className="wpf-button primary" onClick={onRecalculate}>Recalcular agenda</button></div></header>
    <div className="agenda-summary"><span>{formatMinutes(available)} disponíveis</span><span>{formatMinutes(planned)} planejadas</span><span className={planned > available ? 'overload' : ''}>{planned > available ? `${formatMinutes(planned - available)} acima da capacidade` : 'Tudo encaixado'}</span></div>
    <section className="card calendar-card">
      <div className="calendar-header"><span />{weekDays.map((day) => <div key={day.toISOString()}><strong>{formatDate(day, { weekday: 'long' })}</strong><span>{formatDate(day, { day: '2-digit', month: '2-digit' })}</span></div>)}</div>
      <div className="calendar-scroll"><div className="calendar-body">
        <div className="time-labels">{hours.map((hour) => <span style={{ top: hour * hourHeight + 11 }} key={hour}>{String(hour).padStart(2, '0')}:00</span>)}</div>
        <div className="calendar-days">{weekDays.map((day, index) => {
          const windows = profile.availability.filter((item) => item.day === index + 1);
          const blocks = profile.agenda.filter((block) => sameDay(block.start, day));
          return <div className="calendar-day" key={day.toISOString()} onDragOver={(event) => event.preventDefault()} onDrop={(event) => drop(event, day)}>
            {windows.map((window) => { const [startHour, startMinute] = window.start.split(':').map(Number); const [endHour, endMinute] = window.end.split(':').map(Number); const start = startHour * 60 + startMinute; const end = endHour * 60 + endMinute; return <div className="availability-zone" key={window.id} style={{ top: start / 60 * hourHeight, height: (end - start) / 60 * hourHeight }} />; })}
            {blocks.map((block) => { const task = taskFor(block.taskId); if (!task) return null; const height = Math.max(28, (new Date(block.end) - new Date(block.start)) / 3_600_000 * hourHeight); return <article className="calendar-block" role="button" tabIndex={0} aria-label={`Abrir tarefa ${task.title}, ${formatTime(block.start)} a ${formatTime(block.end)}`} draggable onDragStart={(event) => { dragging.current = true; event.dataTransfer.setData('text/plain', block.id); }} onDragEnd={() => setTimeout(() => { dragging.current = false; }, 0)} onClick={() => openBlock(block)} onKeyDown={(event) => { if (event.key === 'Enter' || event.key === ' ') { event.preventDefault(); openBlock(block); } }} style={{ top: topFor(block.start), height }} key={block.id}><strong>{task.title}</strong><span>{formatTime(block.start)}–{formatTime(block.end)}{block.manual ? ' · manual' : ''}</span></article>; })}
          </div>;
        })}</div>
      </div></div>
    </section>
    {selectedTask && selectedBlock ? <div className="task-drawer-layer">
      <button className="task-drawer-scrim" type="button" aria-label="Fechar detalhes da tarefa" onClick={() => setSelectedId(null)} />
      <aside className="task-drawer" role="dialog" aria-modal="true" aria-labelledby="drawer-title">
        <header className="task-drawer-header"><div><span>Detalhes da tarefa</span><h2 id="drawer-title">{selectedTask.title}</h2></div><button className="icon-button" type="button" aria-label="Fechar" onClick={() => setSelectedId(null)}><Icon name="close" /></button></header>
        <div className="task-drawer-tabs" role="tablist" aria-label="Detalhes da tarefa"><button type="button" role="tab" aria-selected={activeTab === 'details'} className={activeTab === 'details' ? 'active' : ''} onClick={() => setActiveTab('details')}>Detalhes</button><button type="button" role="tab" aria-selected={activeTab === 'schedule'} className={activeTab === 'schedule' ? 'active' : ''} onClick={() => setActiveTab('schedule')}>Horário</button></div>
        {activeTab === 'details' ? <div className="task-drawer-content">
          <div className="drawer-status"><span className="status-dot" style={{ background: selectedCategory?.color || '#3159c8' }} />{selectedCategory?.name || 'Sem categoria'}<span className="drawer-state">{selectedTask.status === 'completed' ? 'Concluída' : 'Planejada'}</span></div>
          {selectedTask.description ? <section><h3>Descrição</h3><p>{selectedTask.description}</p></section> : null}
          <section className="drawer-details-grid"><div><small>Início</small><strong>{formatDate(selectedBlock.start, { day: '2-digit', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit' })}</strong></div><div><small>Fim</small><strong>{formatDate(selectedBlock.end, { day: '2-digit', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit' })}</strong></div><div><small>Duração do bloco</small><strong>{formatMinutes((new Date(selectedBlock.end) - new Date(selectedBlock.start)) / 60_000)}</strong></div><div><small>Prazo da tarefa</small><strong>{formatDate(selectedTask.deadline, { day: '2-digit', month: 'long', year: 'numeric' })}</strong></div></section>
          <div className="drawer-note"><Icon name="clock" />Para alterar o horário deste bloco, abra a aba Horário. Você também pode arrastar o bloco no calendário.</div>
        </div> : <form className="task-drawer-content drawer-schedule" onSubmit={saveSchedule}>
          <p>Escolha um horário dentro da sua disponibilidade. A duração deste bloco será mantida.</p>
          <label>Data<input type="date" required value={draft.date} onChange={(event) => setDraft({ ...draft, date: event.target.value })} /></label>
          <label>Horário de início<input type="time" required value={draft.time} onChange={(event) => setDraft({ ...draft, time: event.target.value })} /></label>
          <span className="form-error" role="alert">{panelError}</span>
          <button className="wpf-button primary" type="submit"><Icon name="save" />Salvar horário</button>
        </form>}
        <footer className="task-drawer-footer"><button className="wpf-button" type="button" onClick={() => { setSelectedId(null); onEditTask(selectedTask); }}><Icon name="edit" />Editar tarefa completa</button></footer>
      </aside>
    </div> : null}
  </div>;
}
