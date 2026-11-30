namespace SmartPlan.Models;

public class Disponibilidade
{
    public int Id { get; private set; }
    public int UsuarioId { get; private set; }
    public DateTime Inicio { get; private set; }
    public DateTime Fim { get; private set; }
    public Usuario? Usuario { get; private set; }
    public ICollection<BlocoAgenda> Blocos { get; private set; } = new List<BlocoAgenda>();

    private Disponibilidade() { }

    public Disponibilidade(int usuarioId, DateTime inicio, DateTime fim)
    {
        if (usuarioId <= 0) throw new ArgumentException("Usuário inválido.");
        UsuarioId = usuarioId;
        AlterarPeriodo(inicio, fim);
    }

    public int DuracaoMinutos => (int)(Fim - Inicio).TotalMinutes;
    public DayOfWeek DiaSemana => Inicio.DayOfWeek;
    public TimeSpan HoraInicio => Inicio.TimeOfDay;
    public TimeSpan HoraFim => Fim.TimeOfDay;

    public void AlterarPeriodo(DateTime inicio, DateTime fim)
    {
        if (fim <= inicio) throw new ArgumentException("O fim da disponibilidade deve ser posterior ao início.");
        Inicio = inicio;
        Fim = fim;
    }

    public void AlterarRotina(DayOfWeek diaSemana, TimeSpan horaInicio, TimeSpan horaFim)
    {
        if (horaInicio < TimeSpan.Zero || horaInicio >= TimeSpan.FromDays(1) ||
            horaFim <= TimeSpan.Zero || horaFim > TimeSpan.FromDays(1) || horaFim <= horaInicio)
            throw new ArgumentException("O horário final deve ser posterior ao horário inicial.");

        // Semana de referência: os dados continuam compatíveis com o banco já existente.
        var segundaReferencia = new DateTime(2000, 1, 3);
        var deslocamento = ((int)diaSemana - (int)DayOfWeek.Monday + 7) % 7;
        Inicio = segundaReferencia.AddDays(deslocamento).Add(horaInicio);
        Fim = segundaReferencia.AddDays(deslocamento).Add(horaFim);
    }

    public (DateTime Inicio, DateTime Fim) ObterPeriodoNaSemana(DateTime inicioSemana)
    {
        var segunda = inicioSemana.Date.AddDays(-((7 + (inicioSemana.DayOfWeek - DayOfWeek.Monday)) % 7));
        var deslocamento = ((int)DiaSemana - (int)DayOfWeek.Monday + 7) % 7;
        return (segunda.AddDays(deslocamento).Add(HoraInicio), segunda.AddDays(deslocamento).Add(HoraFim));
    }

    public bool Contem(DateTime inicio, DateTime fim) => inicio >= Inicio && fim <= Fim;
}
