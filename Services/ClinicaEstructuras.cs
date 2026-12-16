using System.Globalization;
using System.Text;
using ClinicaGenesis.Models;

namespace ClinicaGenesis.Services;

public class ClinicaEstructuras
{
    private readonly MongoService _mongo;

    // 1. Cola de Prioridad (Min-Heap): 1 = Crítico, 2 = Urgente, 3 = Moderado, 4 = Leve
    private readonly PriorityQueue<Ticket, int> _colaPrioridad = new();

    // 2. Cola Simple (FIFO): Servicios regulares por orden de llegada
    private readonly Queue<Ticket> _colaRegular = new();

    // 3. Pila (LIFO): Historial de turnos ya llamados (últimos 4 en el TV)
    private readonly Stack<Ticket> _historialLlamados = new();

    private Ticket? _ticketActual;
    private int _contadorUrgencias = 1;
    private int _contadorRegular = 1;

    public ClinicaEstructuras(MongoService mongo)
    {
        _mongo = mongo;
    }

    public Ticket AgregarTicket(SolicitudTicket req)
    {
        var ticket = new Ticket
        {
            Paciente = string.IsNullOrWhiteSpace(req.Paciente) ? "Anónimo" : req.Paciente.Trim(),
            Servicio = req.Servicio,
            DescripcionAccidente = req.DescripcionAccidente ?? "",
            HoraLlegada = DateTime.Now
        };

        if (req.Servicio.Contains("Prioritaria", StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(req.DescripcionAccidente))
        {
            var (nivel, textoNivel, area) = ClasificarTriageAutonomo(ticket.DescripcionAccidente);
            ticket.Codigo = $"URG-{_contadorUrgencias++:D3}";
            ticket.Prioridad = nivel;
            ticket.NivelGravedad = textoNivel;
            ticket.AreaAsignada = area;

            _colaPrioridad.Enqueue(ticket, nivel);
        }
        else
        {
            string prefijo = req.Servicio switch
            {
                "Cita Programada" => "CIT",
                "Consulta General" => "CON",
                "Laboratorio Clínico" => "LAB",
                "Toma de Muestras" => "MUE",
                "Caja" => "CAJ",
                _ => "GEN"
            };

            ticket.Codigo = $"{prefijo}-{_contadorRegular++:D3}";
            ticket.Prioridad = 5;
            ticket.NivelGravedad = "Normal";
            ticket.AreaAsignada = req.Servicio;

            _colaRegular.Enqueue(ticket);
        }

        _mongo.GuardarTicket(ticket);

        return ticket;
    }

    public Ticket? LlamarSiguiente(string doctor, string area)
    {
        Ticket? siguiente = null;

        if (_colaPrioridad.Count > 0)
        {
            siguiente = _colaPrioridad.Dequeue();
        }
        else if (_colaRegular.Count > 0)
        {
            siguiente = _colaRegular.Dequeue();
        }

        if (siguiente == null) return null;

        siguiente.Doctor = string.IsNullOrWhiteSpace(doctor) ? "Dra. Génesis" : doctor;
        if (!string.IsNullOrWhiteSpace(area) && siguiente.Prioridad == 5)
        {
            siguiente.AreaAsignada = area;
        }

        _ticketActual = siguiente;
        _historialLlamados.Push(siguiente);

        return siguiente;
    }

    public object ObtenerEstado()
    {
        var historial = _historialLlamados.Take(4).ToList();
        return new
        {
            TicketActual = _ticketActual,
            Actual = _ticketActual,
            EnEsperaUrgencias = _colaPrioridad.Count,
            EnEsperaPrioridad = _colaPrioridad.Count,
            EnEsperaRegular = _colaRegular.Count,
            EnEsperaNormal = _colaRegular.Count,
            Historial = historial,
            UltimosLlamados = historial
        };
    }

    // =========================================================================
    // MOTOR DE TRIAGE AUTÓNOMO (CLASIFICACIÓN CONTEXTUAL)
    // =========================================================================
    private (int Nivel, string Texto, string Area) ClasificarTriageAutonomo(string descripcion)
    {
        string texto = NormalizarTexto(descripcion);

        if (string.IsNullOrWhiteSpace(texto))
            return (4, "Leve", "Consulta General");

        string[] criticos =
        {
            "punalada", "apunalado", "apunalamiento", "cuchillo", "arma blanca", "navaja", "machete",
            "disparo", "bala", "baleado", "arma de fuego", "tiro",
            "infarto", "paro cardiaco", "paro respiratorio", "no respira", "ahogando", "asfixia", "dolor de pecho", "opresion en el pecho",
            "inconsciente", "no despierta", "desmayado sin reaccion", "convulsion", "convulsiones", "derrame", "acv",
            "hemorragia", "desangrando", "mucha sangre", "sangrado abundante", "sangre sin parar",
            "atropellado", "accidente de transito", "choque", "colision", "trauma craneal", "golpe en la cabeza",
            "amputacion", "electrocutado", "envenenamiento", "intoxicacion", "sobredosis", "anafilaxia", "no puede tragar", "quemadura grave"
        };

        string[] urgentes =
        {
            "fractura", "hueso roto", "se quebro", "quebradura", "dislocacion", "luxacion", "caida fuerte", "caida de altura",
            "herida profunda", "cortada profunda", "corte profundo", "necesita puntos", "sutura", "sangrando", "sangrado",
            "dificultad para respirar", "falta de aire", "crisis de asma", "asma",
            "fiebre alta", "fiebre muy alta", "40 grados", "39 grados", "vomito con sangre",
            "dolor abdominal intenso", "apendicitis", "colico renal", "desmayo", "presion muy alta", "hipertension",
            "embarazada con sangrado", "contracciones", "labor de parto", "quemadura", "mordedura", "picadura de alacran", "serpiente"
        };

        string[] moderados =
        {
            "esguince", "torcedura", "golpe", "contusion", "cortada", "herida", "raspon profundo",
            "fiebre", "vomito", "vomitos", "diarrea", "deshidratacion", "infeccion",
            "dolor fuerte", "migrana", "dolor de oido", "dolor de muela", "alergia", "sarpullido", "picadura", "mareo", "vertigo"
        };

        string[] agravantes =
        {
            "abundante", "intenso", "intensa", "severo", "severa", "grave", "extremo", "extrema",
            "sin parar", "no para", "mucho dolor", "insoportable", "profunda", "profundo",
            "bebe", "recien nacido", "nino", "nina", "embarazada", "anciano", "adulto mayor"
        };

        int nivel = 4;

        if (ContieneAlguno(texto, criticos)) nivel = 1;
        else if (ContieneAlguno(texto, urgentes)) nivel = 2;
        else if (ContieneAlguno(texto, moderados)) nivel = 3;

        if (nivel > 1 && ContieneAlguno(texto, agravantes))
            nivel--;

        return nivel switch
        {
            1 => (1, "Crítico (Prioridad Máxima)", "Sala de Trauma / Shock"),
            2 => (2, "Urgente (Prioridad Alta)", "Urgencias / Traumatología"),
            3 => (3, "Moderado (Prioridad Media)", "Observación / Urgencias Menores"),
            _ => (4, "Leve", "Consulta General")
        };
    }

    private static bool ContieneAlguno(string texto, string[] palabrasClave)
    {
        foreach (var palabra in palabrasClave)
        {
            if (texto.Contains(palabra, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static string NormalizarTexto(string input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        string normalized = input.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}