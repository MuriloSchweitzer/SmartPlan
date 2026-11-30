import { formatMinutes } from '../lib/format.js';
import Icon from './Icon.jsx';

export default function CapacitySummary({ capacity }) {
  const { availableMinutes, requiredMinutes, deficitMinutes, unplannedMinutes, unallocated, weekEnded } = capacity;
  const overloaded = deficitMinutes > 0;
  const title = weekEnded ? 'Semana encerrada'
    : overloaded ? 'Seu planejamento está sobrecarregado'
      : unplannedMinutes > 0 ? 'Há tempo disponível para planejar'
        : 'Seu planejamento está equilibrado';
  return <section className={`card capacity-status${overloaded ? ' capacity-overloaded' : ''}`} aria-label="Capacidade da semana" aria-live="polite">
    <div className="capacity-status-heading">
      <Icon name={overloaded ? 'alert' : 'clock'} />
      <div><h2>{title}</h2><p>{formatMinutes(requiredMinutes)} de tarefas restantes para {formatMinutes(availableMinutes)} disponíveis.</p></div>
      <strong>{overloaded ? `${formatMinutes(deficitMinutes)} não cabem` : unplannedMinutes > 0 ? `${formatMinutes(unplannedMinutes)} a planejar` : 'Tudo encaixado'}</strong>
    </div>
    <p className="capacity-explanation">Considera tarefas com prazo até o fim da semana, horários fixos da semana e blocos já planejados. Desconta o tempo executado e os horários que já passaram.</p>
    {overloaded ? <div className="capacity-shortages"><h3>Tarefas que não cabem integralmente</h3><ul>{unallocated.map(({ task, missingMinutes, overdue }) => <li key={task.id}><span>{task.title}{overdue ? <small>Prazo vencido</small> : null}</span><strong>Faltam {formatMinutes(missingMinutes)}</strong></li>)}</ul><p>Amplie a disponibilidade ou revise a duração, o prazo e os horários das tarefas.</p></div> : unplannedMinutes > 0 ? <p className="capacity-next-step">Recalcule a agenda para distribuir as tarefas nos horários livres.</p> : null}
  </section>;
}
