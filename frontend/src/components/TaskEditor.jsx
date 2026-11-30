import { useState } from 'react';
import { addDays, toInputDate } from '../lib/format.js';
import Icon from './Icon.jsx';
import { PageHead } from './PageParts.jsx';
import { ratingForSave, ratingValue, taskRatings } from '../lib/taskFields.js';

const datePart = (value) => toInputDate(value).slice(0, 10);
const timePart = (value) => toInputDate(value).slice(11, 16);

function RatingField({ name, label, icon, value, onChange }) {
  const rating = taskRatings.find((item) => item.value === value);
  return <label className="form-field"><span className="field-heading"><Icon name={icon} />{label}</span><span className={`select-with-dot task-rating rating-${rating.tone}`}><select name={name} value={value} onChange={(event) => onChange(Number(event.target.value))}>{taskRatings.map((item) => <option key={item.value} value={item.value}>{item.label}</option>)}</select></span></label>;
}

export default function TaskEditor({ task, categories, onClose, onSave, onComplete, onDelete }) {
  const [mode, setMode] = useState(task?.mode || 'flexible');
  const [error, setError] = useState('');
  const [unit, setUnit] = useState(task?.duration && task.duration % 60 === 0 ? 'hours' : 'minutes');
  const [criticality, setCriticality] = useState(() => ratingValue(task?.criticality));
  const [impact, setImpact] = useState(() => ratingValue(task?.impact));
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
        deadline: deadlineValue.toISOString(), mode, duration,
        criticality: ratingForSave(criticality, task?.criticality), impact: ratingForSave(impact, task?.impact),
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
      <label className="form-field full"><span className="field-heading"><Icon name="document" />Título da tarefa *</span><input name="title" required maxLength="160" placeholder="Ex: Estudar para a prova" defaultValue={task?.title} /></label>
      <label className="form-field full description-field"><span className="field-heading"><Icon name="list" />Descrição</span><textarea name="description" rows="3" maxLength="1000" placeholder="Adicione mais detalhes sobre a tarefa..." defaultValue={task?.description} /></label>
      <div className="task-field-grid task-field-grid-three">
        <label className="form-field"><span className="field-heading"><Icon name="category" />Categoria</span><select name="categoryId" required defaultValue={task?.categoryId || categories[0]?.id}>{categories.map((category) => <option key={category.id} value={category.id}>{category.name}</option>)}</select></label>
        <label className="form-field"><span className="field-heading"><Icon name="calendar" />Prazo</span><span className="input-with-icon"><input name="deadlineDate" type="date" required defaultValue={datePart(deadline)} /><Icon name="calendar" /></span></label>
        <label className="form-field"><span className="field-heading"><Icon name="clock" />Horário</span><span className="input-with-icon"><input name="deadlineTime" type="time" required defaultValue={timePart(deadline)} /><Icon name="clock" /></span></label>
      </div>
      <div className="task-field-grid task-details-grid">
        <label className="form-field"><span className="field-heading"><Icon name="clock" />Duração estimada</span><span className="field-pair"><input name="duration" type="number" min="1" required defaultValue={unit === 'hours' ? task?.duration / 60 || 1 : task?.duration || 60} /><select aria-label="Unidade da duração" value={unit} onChange={(event) => setUnit(event.target.value)}><option value="minutes">Minutos</option><option value="hours">Horas</option></select></span></label>
        <RatingField name="criticality" label="Criticidade" icon="alert" value={criticality} onChange={setCriticality} />
        <RatingField name="impact" label="Impacto" icon="layers" value={impact} onChange={setImpact} />
      </div>
      <label className="form-field task-mode-field"><span className="field-heading"><Icon name="task-type" />Tipo da tarefa</span><select name="mode" value={mode} onChange={(event) => setMode(event.target.value)}><option value="flexible">Flexível</option><option value="fixed">Fixa</option></select></label>
      {mode === 'fixed' ? <div className="fixed-fields"><strong>Horário fixo</strong><div className="task-field-grid task-field-grid-three"><label className="form-field">Data<input name="fixedDate" type="date" defaultValue={datePart(fixedStart)} required /></label><label className="form-field">Início<input name="fixedStart" type="time" defaultValue={timePart(fixedStart)} required /></label><label className="form-field">Fim<input name="fixedEnd" type="time" defaultValue={timePart(fixedEnd)} required /></label></div></div> : null}
      <div className="task-help"><span className="help-icon">i</span><span>Após preencher os campos, clique em <strong>Salvar tarefa</strong> para registrar as alterações.</span></div>
      {error ? <span className="form-error" role="alert">{error}</span> : null}
      <footer className="task-form-actions">
        <div className="task-secondary-actions">{task ? <button className="wpf-button danger soft" type="button" onClick={() => finish(onDelete)}><Icon name="trash" />Excluir tarefa</button> : <button className="wpf-button" type="button" onClick={onClose}>Voltar</button>}</div>
        <div className="task-primary-actions">{task && !['completed', 'cancelled'].includes(task.status) ? <button className="wpf-button" type="button" onClick={() => finish(onComplete)}><Icon name="tick" />Concluir tarefa</button> : null}<button className="wpf-button primary" type="submit"><Icon name="save" />Salvar tarefa</button></div>
      </footer>
    </form>
  </div>;
}
