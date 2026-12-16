using ClinicaGenesis.Models;

namespace ClinicaGenesis.Services;

public class GestorCaja
{
    private readonly MongoService _mongo;

    // 1. Tabla Hash (Dictionary): Acceso O(1) por número de cuenta
    private readonly Dictionary<int, CuentaPaciente> _cuentasHash = new();

    // 2. Lista ordenada: Para Búsqueda Binaria O(log n)
    private readonly List<CuentaPaciente> _cuentasLista = new();

    // 3. Cola (Queue / FIFO): Procesamiento de transferencias
    private readonly Queue<(int Origen, int Destino, decimal Monto)> _colaTransferencias = new();

    public GestorCaja(MongoService mongo)
    {
        _mongo = mongo;

        // Al iniciar el servidor, recarga las cuentas guardadas en MongoDB Atlas
        foreach (var cuenta in _mongo.CargarCuentas())
        {
            _cuentasHash[cuenta.NumeroCuenta] = cuenta;
            _cuentasLista.Add(cuenta);
        }

        // Garantiza que la cuenta institucional 9999 (Clínica Génesis) siempre exista
        if (!_cuentasHash.ContainsKey(9999))
        {
            CrearCuenta(9999, "Clínica Génesis", 0m);
        }
        else
        {
            _cuentasLista.Sort((a, b) => a.NumeroCuenta.CompareTo(b.NumeroCuenta));
        }
    }

    public bool CrearCuenta(int numeroCuenta, string nombreTitular, decimal saldoInicial)
    {
        if (_cuentasHash.ContainsKey(numeroCuenta))
            return false;

        var nuevaCuenta = new CuentaPaciente(numeroCuenta, nombreTitular, saldoInicial);
        _cuentasHash[numeroCuenta] = nuevaCuenta;
        _cuentasLista.Add(nuevaCuenta);
        _cuentasLista.Sort((a, b) => a.NumeroCuenta.CompareTo(b.NumeroCuenta));

        _mongo.GuardarOActualizarCuenta(nuevaCuenta);
        return true;
    }

    public CuentaPaciente? ObtenerPorHash(int numeroCuenta)
    {
        return _cuentasHash.TryGetValue(numeroCuenta, out var cuenta) ? cuenta : null;
    }

    public void GuardarCambio(CuentaPaciente cuenta)
    {
        _mongo.GuardarOActualizarCuenta(cuenta);
    }

    // Búsqueda Binaria O(log n)
    public CuentaPaciente? BuscarCuentaBinaria(int numeroCuenta)
    {
        int izq = 0;
        int der = _cuentasLista.Count - 1;

        while (izq <= der)
        {
            int mid = izq + (der - izq) / 2;
            int actual = _cuentasLista[mid].NumeroCuenta;

            if (actual == numeroCuenta) return _cuentasLista[mid];
            if (actual < numeroCuenta) izq = mid + 1;
            else der = mid - 1;
        }
        return null;
    }

    public void EncolarTransferencia(int origen, int destino, decimal monto)
    {
        _colaTransferencias.Enqueue((origen, destino, monto));
    }

    public int ProcesarTransacciones()
    {
        int procesadas = 0;

        while (_colaTransferencias.Count > 0)
        {
            var (origen, destino, monto) = _colaTransferencias.Dequeue();

            var ctaOrigen = ObtenerPorHash(origen);
            var ctaDestino = ObtenerPorHash(destino);

            if (ctaOrigen != null && ctaDestino != null && ctaOrigen.Retirar(monto))
            {
                ctaDestino.Depositar(monto);
                _mongo.GuardarOActualizarCuenta(ctaOrigen);
                _mongo.GuardarOActualizarCuenta(ctaDestino);
                procesadas++;
            }
        }

        return procesadas;
    }

    // QuickSort O(n log n) descendente por saldo
    public List<CuentaPaciente> ObtenerReporteOrdenado()
    {
        var copia = new List<CuentaPaciente>(_cuentasLista);
        QuickSortDesc(copia, 0, copia.Count - 1);
        return copia;
    }

    private static void QuickSortDesc(List<CuentaPaciente> lista, int izq, int der)
    {
        if (izq >= der) return;
        int pivote = Particionar(lista, izq, der);
        QuickSortDesc(lista, izq, pivote - 1);
        QuickSortDesc(lista, pivote + 1, der);
    }

    private static int Particionar(List<CuentaPaciente> lista, int izq, int der)
    {
        decimal pivoteSaldo = lista[der].Saldo;
        int i = izq - 1;

        for (int j = izq; j < der; j++)
        {
            if (lista[j].Saldo >= pivoteSaldo)
            {
                i++;
                (lista[i], lista[j]) = (lista[j], lista[i]);
            }
        }
        (lista[i + 1], lista[der]) = (lista[der], lista[i + 1]);
        return i + 1;
    }
}