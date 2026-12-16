namespace ClinicaGenesis.Models;

public class Ticket
{
    public string Codigo { get; set; } = "";
    public string Paciente { get; set; } = "Anónimo";
    public string Servicio { get; set; } = "";
    public string DescripcionAccidente { get; set; } = "";
    public int Prioridad { get; set; } = 4; // 1: Crítico, 2: Urgente, 3: Moderado, 4: Normal
    public string NivelGravedad { get; set; } = "Normal";
    public string AreaAsignada { get; set; } = "";
    public string Doctor { get; set; } = "";
    public DateTime HoraLlegada { get; set; } = DateTime.Now;
}

public record SolicitudTicket(string Paciente, string Servicio, string? DescripcionAccidente);
public record SolicitudLlamado(string Doctor, string Area);