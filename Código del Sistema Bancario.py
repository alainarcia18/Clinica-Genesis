import tkinter as tk
from tkinter import messagebox, simpledialog
from collections import deque

class Transaccion:
    def __init__(self, tipo, monto, detalle):
        self.tipo = tipo
        self.monto = monto
        self.detalle = detalle

    def __str__(self):
        return f"{self.tipo}: ${self.monto} ({self.detalle})"

class CuentaBancaria:
    def __init__(self, numero_cuenta, nombre_titular, saldo_inicial):
        self.numero_cuenta = numero_cuenta
        self.nombre_titular = nombre_titular
        self.saldo = saldo_inicial
        # Pila (Stack) para el historial de transacciones (LIFO)
        self.historial = [] 
        self.registrar_transaccion("Apertura", saldo_inicial, "Creación de cuenta")

    def registrar_transaccion(self, tipo, monto, detalle):
        self.historial.append(Transaccion(tipo, monto, detalle))

    def depositar(self, monto):
        self.saldo += monto
        self.registrar_transaccion("Depósito", monto, "Depósito en efectivo/transferencia")

    def retirar(self, monto):
        if monto > self.saldo:
            return False
        self.saldo -= monto
        self.registrar_transaccion("Retiro", monto, "Retiro de fondos")
        return True

class GestorBancario:
    def __init__(self):
        # Tabla Hash para búsqueda O(1)
        self.cuentas_hash = {} 
        # Lista/Arreglo para ordenamiento y búsqueda binaria
        self.cuentas_lista = [] 
        # Cola (Queue) para procesar transacciones en orden
        self.cola_transacciones = deque() 

    def crear_cuenta(self, numero_cuenta, nombre, saldo):
        if numero_cuenta in self.cuentas_hash:
            return False
        nueva_cuenta = CuentaBancaria(numero_cuenta, nombre, saldo)
        self.cuentas_hash[numero_cuenta] = nueva_cuenta
        self.cuentas_lista.append(nueva_cuenta)
        # Mantener la lista ordenada por número de cuenta para la Búsqueda Binaria
        self.cuentas_lista.sort(key=lambda x: x.numero_cuenta)
        return True

    # Algoritmo: Búsqueda Binaria O(log n)
    def buscar_cuenta_binaria(self, numero_cuenta):
        inicio = 0
        fin = len(self.cuentas_lista) - 1
        while inicio <= fin:
            medio = (inicio + fin) // 2
            cuenta_medio = self.cuentas_lista[medio]
            if cuenta_medio.numero_cuenta == numero_cuenta:
                return cuenta_medio
            elif cuenta_medio.numero_cuenta < numero_cuenta:
                inicio = medio + 1
            else:
                fin = medio - 1
        return None

    def encolar_transferencia(self, origen, destino, monto):
        self.cola_transacciones.append((origen, destino, monto))

    def procesar_transacciones(self):
        exito = 0
        while self.cola_transacciones:
            origen, destino, monto = self.cola_transacciones.popleft()
            cta_origen = self.cuentas_hash.get(origen)
            cta_destino = self.cuentas_hash.get(destino)
            
            if cta_origen and cta_destino and cta_origen.retirar(monto):
                cta_destino.depositar(monto)
                exito += 1
        return exito

    # Algoritmo: QuickSort para ordenar cuentas por saldo O(n log n)
    def ordenar_por_saldo(self, lista):
        if len(lista) <= 1:
            return lista
        pivote = lista[len(lista) // 2].saldo
        izquierda = [x for x in lista if x.saldo > pivote]  # Mayor a menor
        medio = [x for x in lista if x.saldo == pivote]
        derecha = [x for x in lista if x.saldo < pivote]
        return self.ordenar_por_saldo(izquierda) + medio + self.ordenar_por_saldo(derecha)


# ==========================================
# INTERFAZ GRÁFICA (GUI) CON TKINTER
# ==========================================

class InterfazBanco:
    def __init__(self, root):
        self.banco = GestorBancario()
        self.root = root
        self.root.title("Sistema de Gestión Bancaria Avanzado")
        self.root.geometry("500x450")
        self.root.config(bg="#f0f4f8")

        # Estilos
        btn_style = {"font": ("Arial", 12, "bold"), "bg": "#005b96", "fg": "white", "width": 25, "pady": 5}

        # Título
        tk.Label(root, text="🏦 Banco Universitario", font=("Arial", 18, "bold"), bg="#f0f4f8", fg="#03396c").pack(pady=20)

        # Botones del Menú Principal
        tk.Button(root, text="1. Crear Cuenta Nueva", command=self.crear_cuenta, **btn_style).pack(pady=5)
        tk.Button(root, text="2. Consultar Saldo (Búsqueda Binaria)", command=self.consultar_saldo, **btn_style).pack(pady=5)
        tk.Button(root, text="3. Depositar / Retirar", command=self.operacion_caja, **btn_style).pack(pady=5)
        tk.Button(root, text="4. Transferir (Usa Cola/Queue)", command=self.transferir, **btn_style).pack(pady=5)
        tk.Button(root, text="5. Reporte de Cuentas (QuickSort)", command=self.reporte_cuentas, **btn_style).pack(pady=5)

    def crear_cuenta(self):
        try:
            num = int(simpledialog.askstring("Crear Cuenta", "Ingrese Número de Cuenta (Entero):", parent=self.root))
            nombre = simpledialog.askstring("Crear Cuenta", "Nombre del Titular:", parent=self.root)
            saldo = float(simpledialog.askstring("Crear Cuenta", "Saldo Inicial ($):", parent=self.root))
            
            if self.banco.crear_cuenta(num, nombre, saldo):
                messagebox.showinfo("Éxito", f"Cuenta {num} creada exitosamente.")
            else:
                messagebox.showerror("Error", "El número de cuenta ya existe.")
        except Exception as e:
            messagebox.showerror("Error de Entrada", "Datos inválidos. Intente de nuevo.")

    def consultar_saldo(self):
        try:
            num = int(simpledialog.askstring("Consultar", "Número de Cuenta:", parent=self.root))
            # Usando la búsqueda binaria implementada
            cuenta = self.banco.buscar_cuenta_binaria(num)
            
            if cuenta:
                historial_str = "\n".join([str(t) for t in reversed(cuenta.historial[-5:])]) # Muestra últimos 5 usando la pila
                info = f"Titular: {cuenta.nombre_titular}\nSaldo Actual: ${cuenta.saldo:.2f}\n\nÚltimos Movimientos (Pila LIFO):\n{historial_str}"
                messagebox.showinfo(f"Detalles de Cuenta {num}", info)
            else:
                messagebox.showwarning("No Encontrada", "La cuenta no existe.")
        except:
            messagebox.showerror("Error", "Entrada inválida.")

    def operacion_caja(self):
        try:
            num = int(simpledialog.askstring("Operación", "Número de Cuenta:", parent=self.root))
            # Usando Hash Table para búsqueda rápida O(1)
            cuenta = self.banco.cuentas_hash.get(num)
            
            if not cuenta:
                messagebox.showwarning("Error", "Cuenta no encontrada.")
                return

            opcion = simpledialog.askstring("Operación", "Escriba 'D' para Depósito o 'R' para Retiro:", parent=self.root).upper()
            monto = float(simpledialog.askstring("Operación", "Monto ($):", parent=self.root))

            if opcion == 'D':
                cuenta.depositar(monto)
                messagebox.showinfo("Éxito", f"Depósito realizado. Nuevo saldo: ${cuenta.saldo:.2f}")
            elif opcion == 'R':
                if cuenta.retirar(monto):
                    messagebox.showinfo("Éxito", f"Retiro realizado. Nuevo saldo: ${cuenta.saldo:.2f}")
                else:
                    messagebox.showerror("Error", "Fondos insuficientes.")
        except:
            messagebox.showerror("Error", "Entrada inválida.")

    def transferir(self):
        try:
            origen = int(simpledialog.askstring("Transferencia", "Cuenta de Origen:", parent=self.root))
            destino = int(simpledialog.askstring("Transferencia", "Cuenta de Destino:", parent=self.root))
            monto = float(simpledialog.askstring("Transferencia", "Monto a transferir ($):", parent=self.root))

            # Encolar transacción
            self.banco.encolar_transferencia(origen, destino, monto)
            
            # Procesar la cola (simulando procesamiento por lotes/hilos)
            procesadas = self.banco.procesar_transacciones()
            
            if procesadas > 0:
                messagebox.showinfo("Éxito", "Transferencia procesada correctamente desde la cola de transacciones.")
            else:
                messagebox.showerror("Error", "Fallo en la transferencia (verifique saldos y cuentas).")
        except:
             messagebox.showerror("Error", "Entrada inválida.")

    def reporte_cuentas(self):
        # Usando QuickSort para ordenar por saldo (mayor a menor)
        cuentas_ordenadas = self.banco.ordenar_por_saldo(self.banco.cuentas_lista)
        
        if not cuentas_ordenadas:
            messagebox.showinfo("Reporte", "No hay cuentas registradas.")
            return

        reporte = "REPORTE DE CUENTAS (Ordenadas por saldo - QuickSort)\n"
        reporte += "-"*50 + "\n"
        for c in cuentas_ordenadas:
            reporte += f"Cuenta: {c.numero_cuenta} | Titular: {c.nombre_titular} | Saldo: ${c.saldo:.2f}\n"

        # Mostrar en ventana emergente grande
        top = tk.Toplevel(self.root)
        top.title("Reporte de Saldos")
        txt = tk.Text(top, height=15, width=60)
        txt.pack(padx=10, pady=10)
        txt.insert(tk.END, reporte)
        txt.config(state=tk.DISABLED)

if __name__ == "__main__":
    root = tk.Tk()
    app = InterfazBanco(root)
    root.mainloop()