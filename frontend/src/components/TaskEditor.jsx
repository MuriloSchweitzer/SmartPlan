import { useState } from 'react';
import { addDays, toInputDate } from '../lib/format.js';
import Icon from './Icon.jsx';
import { PageHead } from './PageParts.jsx';

const datePart = (value) => toInputDate(value).slice(0, 10);
const timePart = (value) => toInputDate(value).slice(11, 16);

export default function TaskEditor({ task, categories, onClose, onSave, onComplete, onCancel, onDelete }) {
  const [mode, setMode] = useState(task?.mode || 'flexible');
  const [error, setError] = useState('');
  const [unit, setUnit] = useState(task?.duration && task.duration % 60 === 0 ? 'hours' : 'minutes');
  const [now] = useState(() => new Date());
  const deadline = task?.deadline || addDays(now, 1);
  const fixedStart = task?.fixedStart || now;
  const fixedEnd = task?.fixedEnd || new Date(now.getTime() + 3_600_000);

  async function submit(event) {
    event.preventDefault();
    const data = Object.fromEntries(new FormData(event.currentTarget));
    const deadlineValue = new Date(`${data.deadlineDate}T${data.deadlineTime}`);
    const start = mode === 'fixed' ? new Date(`${data.fixedDate}T${data.fixedStart}`) : null;
    const end = mode === 'fixed' ? new Date(`${data.fixedDate}T${data.fixedEnd}`) : null;
    const duration = mode === 'fixed' ? Math.round((end - start) / 60_000) : Number(data.duration) * (unit === 'hours' ? 60 : 1);
    if (duration <= 0) return setError('A duração precisa ser maior que zero.');
    if (mode === 'fixed' && end > deadlineValue) return setError('O horário fixo precisa terminar até o prazo.');
    try {
      await onSave(task?.id, {
        title: data.title.trim(), description: data.description.trim(), categoryId: data.categoryId,
        context: data.context, deadline: deadlineValue.toISOString(), mode, duration,
        criticality: Number(data.criticality), impact: Number(data.impact),
        fixedStart: start?.toISOString() || null, fixedEnd: end?.toISOString() || null,
      });
    } catch (exception) { setError(exception.message); }
  }

  async function finish(action) {
    try { if (await action(task) !== false) onClose(); } catch (exception) { setError(exception.message); }
  }

  return <div className="task-editor">
    <PageHead title={task ? 'Editar tarefa' : 'Nova tarefa'} description="Preencha os dados para que o SmartPlan organize sua agenda." />
    <form className="card task-form" onSubmit={submit}>
      <label className="form-field full"><span className="field-heading"><Icon name="check" />Título da tarefa *</span><input name="title" required maxLength="160" placeholder="Ex: Estudar para a prova" defaultValue={task?.title} /></label>
      <label className="form-field full"><span className="field-heading"><Icon name="menu" />Descrição</span><textarea name="description" rows="3" maxLength="1000" placeholder="Adicione mais detalhes sobre a tarefa..." defaultValue={task?.description} /></label>
      <div className="task-field-grid task-field-grid-three">
        <label className="form-field"><span className="field-heading"><Icon name="category" />Categoria</span><select name="categoryId" required defaultValue={task?.categoryId || categories[0]?.id}>{categories.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}</select></label>
        <label className="form-field"><span className="field-heading"><Icon name="calendar" />Prazo</span><input name="deadlineDate" type="date" required defaultValue={datePart(deadline)} /></label>
        <label className="form-field"><span className="field-heading"><Icon name="clock" />Horário</span><input name="deadlineTime" type="time" required defaultValue={timePart(deadline)} /></label>
      </div>
      <div className="task-field-grid task-field-grid-four">
        <label className="form-field"><span className="field-heading"><Icon name="clock" />Duração estimada</span><span className="field-pair"><input name="duration" type="number" min="1" required defaultValue={unit === 'hours' ? task?.duration / 60 || 1 : task?.duration || 60} /><select aria-label="Unidade da duração" value={unit} onChange={(event) => setUnit(event.target.value)}><option value="minutes">Minutos</option><option value="hours">Horas</option></select></span></label>
        <label className="form-field"><span className="field-heading"><Icon name="alert" />Criticidade</span><select name="criticality" defaultValue={task?.criticality || 3}>{[1, 2, 3, 4, 5].map((value) => <option key={value} value={value}>{value} - {value >= 3 ? 'Alta' : 'Baixa'}</option>)}</select></label>
        <label className="form-field"><span className="field-heading"><Icon name="layers" />Impacto</span><select name="impact" defaultValue={task?.impact || 3}>{[1, 2, 3, 4, 5].map((value) => <option key={value} value={value}>{value} - {value >= 3 ? 'Alto' : 'Baixo'}</option>)}</select></label>
        <label className="form-field"><span className="field-heading"><Icon name="target" />Contexto</span><select name="context" defaultValue={task?.context || 'Estudo'}><option>Estudo</option><option>Trabalho</option><option>Pessoal</option></select></label>
      </div>
      <label className="form-field task-mode-field"><span className="field-heading"><Icon name="category" />Tipo da tarefa</span><select name="mode" value={mode} onChange={(event) => setMode(event.target.value)}><option value="flexible">Flexível</option><option value="fixed">Fixa</option></select></label>
      {mode === 'fixed' ? <div className="fixed-fields"><strong>Horário fixo</strong><div className="task-field-grid task-field-grid-three"><label className="form-field">Data<input name="fixedDate" type="date" defaultValue={datePart(fixedStart)} required /></label><label className="form-field">Início<input name="fixedStart" type="time" defaultValue={timePart(fixedStart)} required /></label><label className="form-field">Fim<input name="fixedEnd" type="time" defaultValue={timePart(fixedEnd)} required /></label></div></div> : null}
      <div className="task-help"><span className="help-icon">i</span><span>Após preencher os campos, clique em <strong>Salvar tarefa</strong> para registrar as alterações.</span></div>
      <span className="form-error" role="alert">{error}</span>
      <footer className="task-form-actions">
        <div className="task-secondary-actions">{task ? <><button className="wpf-button danger soft" type="button" onClick={() => finish(onDelete)}><Icon name="trash" />Excluir tarefa</button><button className="text-action" type="button" onClick={() => finish(onCancel)}>Cancelar tarefa</button></> : <button className="wpf-button" type="button" onClick={onClose}>Voltar</button>}</div>
        <div className="task-primary-actions">{task && !['completed', 'cancelled'].includes(task.status) ? <button className="wpf-button" type="button" onClick={() => finish(onComplete)}><Icon name="check" />Concluir tarefa</button> : null}<button className="wpf-button primary" type="submit"><Icon name="save" />Salvar tarefa</button></div>
      </footer>
    </form>
  </div>;
}
