using System.Diagnostics;
using ClinicaGenesis.Models;
using ClinicaGenesis.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<MongoService>();
builder.Services.AddSingleton<ClinicaEstructuras>();
builder.Services.AddSingleton<GestorCaja>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// ==========================================
// 1. ENDPOINTS DE TURNOS (CLÍNICA GÉNESIS)
// ==========================================
app.MapPost("/api/tickets", (SolicitudTicket req, ClinicaEstructuras clinica) =>
    Results.Ok(clinica.AgregarTicket(req)));

app.MapPost("/api/llamar", (SolicitudLlamado req, ClinicaEstructuras clinica) =>
{
    var llamado = clinica.LlamarSiguiente(req.Doctor, req.Area);
    return llamado == null
        ? Results.NotFound(new { mensaje = "No hay pacientes en espera." })
        : Results.Ok(llamado);
});

app.MapGet("/api/estado", (ClinicaEstructuras clinica) =>
    Results.Ok(clinica.ObtenerEstado()));

// ==========================================
// 2. ENDPOINTS DE CAJA Y CUENTAS
// ==========================================
app.MapPost("/api/caja/cuentas", (CrearCuentaReq req, GestorCaja caja) =>
{
    if (!caja.CrearCuenta(req.NumeroCuenta, req.NombreTitular, req.SaldoInicial))
        return Results.BadRequest(new { mensaje = "El número de cuenta ya existe." });

    return Results.Ok(new { mensaje = $"✅ Cuenta {req.NumeroCuenta} creada exitosamente." });
});

app.MapGet("/api/caja/consultar/{numero:int}", (int numero, GestorCaja caja) =>
{
    var cuenta = caja.BuscarCuentaBinaria(numero);
    if (cuenta == null) return Results.NotFound(new { mensaje = "La cuenta no existe." });

    return Results.Ok(new
    {
        cuenta.NumeroCuenta,
        cuenta.NombreTitular,
        cuenta.Saldo,
        UltimosMovimientos = cuenta.Historial.Take(5).Select(t => t.ToString()).ToList()
    });
});

app.MapPost("/api/caja/operacion", (OperacionCajaReq req, GestorCaja caja) =>
{
    var cuenta = caja.ObtenerPorHash(req.NumeroCuenta);
    if (cuenta == null) return Results.NotFound(new { mensaje = "Cuenta no encontrada." });

    if (req.Tipo.ToUpper() == "D")
    {
        cuenta.Depositar(req.Monto);
        caja.GuardarCambio(cuenta);
        return Results.Ok(new { mensaje = $"✅ Depósito realizado. Nuevo saldo: ${cuenta.Saldo:F2}" });
    }
    if (req.Tipo.ToUpper() == "R")
    {
        if (!cuenta.Retirar(req.Monto))
            return Results.BadRequest(new { mensaje = "❌ Fondos insuficientes." });

        caja.GuardarCambio(cuenta);
        return Results.Ok(new { mensaje = $"✅ Retiro realizado. Nuevo saldo: ${cuenta.Saldo:F2}" });
    }

    return Results.BadRequest(new { mensaje = "Tipo de operación inválido." });
});

app.MapPost("/api/caja/transferir", (TransferenciaReq req, GestorCaja caja) =>
{
    caja.EncolarTransferencia(req.Origen, req.Destino, req.Monto);
    int procesadas = caja.ProcesarTransacciones();

    return procesadas > 0
        ? Results.Ok(new { mensaje = "✅ Transferencia procesada correctamente desde la Cola (FIFO)." })
        : Results.BadRequest(new { mensaje = "❌ Fallo en la transferencia (verifique saldos y cuentas)." });
});

app.MapGet("/api/caja/reporte", (GestorCaja caja) =>
{
    var ordenadas = caja.ObtenerReporteOrdenado().Select(c => new
    {
        c.NumeroCuenta,
        c.NombreTitular,
        c.Saldo
    });
    return Results.Ok(ordenadas);
});

// ==========================================
// 3. LANZADOR DE BANCO UNIVERSITARIO (PYTHON INTACTO)
// ==========================================
app.MapPost("/api/abrir-banco", () =>
{
    var rutaScript = Path.Combine(Directory.GetCurrentDirectory(), "Código del Sistema Bancario.py");

    if (!File.Exists(rutaScript))
        return Results.NotFound(new { mensaje = "No se encontró 'Código del Sistema Bancario.py' en la raíz del proyecto." });

    Process.Start(new ProcessStartInfo
    {
        FileName = "python",
        Arguments = $"\"{rutaScript}\"",
        UseShellExecute = true
    });

    return Results.Ok(new { mensaje = "🏦 Terminal externa de Banco Universitario iniciada." });
});

app.Run();