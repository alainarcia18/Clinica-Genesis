using System.Security.Authentication;
using ClinicaGenesis.Models;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace ClinicaGenesis.Services;

public class MongoService
{
    private readonly IMongoCollection<TicketDoc>? _tickets;
    private readonly IMongoCollection<CuentaDoc>? _cuentas;

    public MongoService(IConfiguration config)
    {
        try
        {
            var connStr = config["MongoDB:ConnectionString"];
            var dbName = config["MongoDB:DatabaseName"] ?? "ClinicaGenesisDB";

            var settings = MongoClientSettings.FromConnectionString(connStr);
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(10);

            // Solución al error Win32Exception (0x80090304) en Windows 11 + .NET 8
            settings.SslSettings = new SslSettings
            {
                EnabledSslProtocols = SslProtocols.Tls12,
                CheckCertificateRevocation = false
            };

            var client = new MongoClient(settings);
            var db = client.GetDatabase(dbName);

            _tickets = db.GetCollection<TicketDoc>("tickets");
            _cuentas = db.GetCollection<CuentaDoc>("cuentas_bancarias");
            Console.WriteLine("✅ MongoService conectado a MongoDB Atlas (TLS 1.2).");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error al configurar MongoDB: {ex.Message}");
        }
    }

    public void GuardarTicket(Ticket t)
    {
        if (_tickets == null) return;

        _ = Task.Run(async () =>
        {
            try
            {
                var doc = new TicketDoc
                {
                    Codigo = t.Codigo,
                    Paciente = t.Paciente,
                    Servicio = t.Servicio,
                    DescripcionAccidente = t.DescripcionAccidente,
                    Prioridad = t.Prioridad,
                    NivelGravedad = t.NivelGravedad,
                    AreaAsignada = t.AreaAsignada,
                    Doctor = t.Doctor,
                    HoraLlegada = t.HoraLlegada
                };
                await _tickets.InsertOneAsync(doc);
                Console.WriteLine($"✅ Ticket {t.Codigo} guardado en MongoDB Atlas.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error MongoDB al guardar ticket: {ex.Message}");
            }
        });
    }

    public void GuardarOActualizarCuenta(CuentaPaciente c)
    {
        if (_cuentas == null) return;

        var doc = new CuentaDoc
        {
            NumeroCuenta = c.NumeroCuenta,
            NombreTitular = c.NombreTitular,
            Saldo = c.Saldo,
            Historial = c.Historial.Reverse().Select(h => new TransaccionDoc
            {
                Tipo = h.Tipo,
                Monto = h.Monto,
                Detalle = h.Detalle,
                Fecha = h.Fecha
            }).ToList()
        };

        _ = Task.Run(async () =>
        {
            try
            {
                var filtro = Builders<CuentaDoc>.Filter.Eq(x => x.NumeroCuenta, doc.NumeroCuenta);
                await _cuentas.ReplaceOneAsync(filtro, doc, new ReplaceOptions { IsUpsert = true });
                Console.WriteLine($"✅ Cuenta {doc.NumeroCuenta} sincronizada en MongoDB Atlas.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error MongoDB al guardar cuenta: {ex.Message}");
            }
        });
    }

    public List<CuentaPaciente> CargarCuentas()
    {
        var resultado = new List<CuentaPaciente>();
        if (_cuentas == null) return resultado;

        try
        {
            var docs = _cuentas.Find(_ => true).ToList();
            foreach (var d in docs)
            {
                var cuenta = new CuentaPaciente(d.NumeroCuenta, d.NombreTitular, d.Saldo);
                cuenta.Historial.Clear();
                foreach (var h in d.Historial)
                {
                    cuenta.Historial.Push(new Transaccion
                    {
                        Tipo = h.Tipo,
                        Monto = h.Monto,
                        Detalle = h.Detalle,
                        Fecha = h.Fecha
                    });
                }
                resultado.Add(cuenta);
            }
            Console.WriteLine($"✅ Se cargaron {resultado.Count} cuentas desde MongoDB Atlas.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error MongoDB al cargar cuentas: {ex.Message}");
        }

        return resultado;
    }
}

[BsonIgnoreExtraElements]
public class TicketDoc
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Paciente { get; set; } = "";
    public string Servicio { get; set; } = "";
    public string DescripcionAccidente { get; set; } = "";
    public int Prioridad { get; set; }
    public string NivelGravedad { get; set; } = "";
    public string AreaAsignada { get; set; } = "";
    public string Doctor { get; set; } = "";
    public DateTime HoraLlegada { get; set; }
}

[BsonIgnoreExtraElements]
public class CuentaDoc
{
    [BsonId]
    public int NumeroCuenta { get; set; }
    public string NombreTitular { get; set; } = "";
    public decimal Saldo { get; set; }
    public List<TransaccionDoc> Historial { get; set; } = new();
}

public class TransaccionDoc
{
    public string Tipo { get; set; } = "";
    public decimal Monto { get; set; }
    public string Detalle { get; set; } = "";
    public DateTime Fecha { get; set; }
}