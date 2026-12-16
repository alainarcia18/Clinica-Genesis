namespace ClinicaGenesis.Models;

public class Transaccion
{
    public string Tipo { get; set; } = "";
    public decimal Monto { get; set; }
    public string Detalle { get; set; } = "";
    public DateTime Fecha { get; set; } = DateTime.Now;

    public override string ToString() => $"{Tipo}: ${Monto:F2} ({Detalle})";
}

public class CuentaPaciente
{
    public int NumeroCuenta { get; set; }
    public string NombreTitular { get; set; } = "";
    public decimal Saldo { get; set; }

    // Pila (Stack - LIFO) para el historial de transacciones
    public Stack<Transaccion> Historial { get; set; } = new();

    public CuentaPaciente(int numeroCuenta, string nombreTitular, decimal saldoInicial)
    {
        NumeroCuenta = numeroCuenta;
        NombreTitular = nombreTitular;
        Saldo = saldoInicial;
        RegistrarTransaccion("Apertura", saldoInicial, "Creación de cuenta");
    }

    public void RegistrarTransaccion(string tipo, decimal monto, string detalle)
    {
        Historial.Push(new Transaccion { Tipo = tipo, Monto = monto, Detalle = detalle });
    }

    public void Depositar(decimal monto)
    {
        Saldo += monto;
        RegistrarTransaccion("Depósito", monto, "Depósito en efectivo/transferencia");
    }

    public bool Retirar(decimal monto)
    {
        if (monto > Saldo) return false;
        Saldo -= monto;
        RegistrarTransaccion("Retiro", monto, "Retiro / Pago en caja");
        return true;
    }
}

public record CrearCuentaReq(int NumeroCuenta, string NombreTitular, decimal SaldoInicial);
public record OperacionCajaReq(int NumeroCuenta, string Tipo, decimal Monto); // Tipo: "D" o "R"
public record TransferenciaReq(int Origen, int Destino, decimal Monto);