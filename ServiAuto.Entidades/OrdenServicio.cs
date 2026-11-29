using System.Collections;
using System.Text;
using ServiAuto.Interfaces;

namespace ServiAuto.Entidades
{
    public class DetalleRepuesto
    {
        public Repuesto Repuesto { get; set; } = null!;
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal Subtotal => Cantidad * PrecioUnitario;

        public DetalleRepuesto() { }

        public DetalleRepuesto(Repuesto repuesto, int cantidad)
        {
            Repuesto = repuesto;
            Cantidad = cantidad;
            PrecioUnitario = repuesto.PrecioVenta;
        }
    }

    public class OrdenServicio : IEntidad
    {
        public const decimal TasaImpuesto = 0.13m;

        public int Id { get; set; }
        public int IdVehiculo { get; set; }
        public int IdMecanico { get; set; }
        public int IdTipoServicio { get; set; }
        public DateTime Fecha { get; set; } = DateTime.Now;
        public Vehiculo Vehiculo { get; set; } = null!;
        public Cliente Cliente { get; set; } = null!;
        public TipoServicio TipoServicio { get; set; } = null!;
        public string Diagnostico { get; set; } = string.Empty;
        public string Observaciones { get; set; } = string.Empty;
        public EstadoOrden Estado { get; set; } = EstadoOrden.Recibida;

        public List<Mecanico> Mecanicos { get; } = new List<Mecanico>();
        public List<DetalleRepuesto> Repuestos { get; } = new List<DetalleRepuesto>();
        public ArrayList Historial { get; } = new ArrayList();

        public bool EstaAbierta => Estado != EstadoOrden.Terminada && Estado != EstadoOrden.Entregada;

        public OrdenServicio() { }

        public OrdenServicio(Vehiculo vehiculo, Cliente cliente, TipoServicio tipo, string diagnostico)
        {
            Vehiculo = vehiculo ?? throw new ArgumentNullException(nameof(vehiculo));
            Cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
            TipoServicio = tipo ?? throw new ArgumentNullException(nameof(tipo));
            IdVehiculo = vehiculo.Id;
            IdTipoServicio = tipo.Id;
            Diagnostico = diagnostico ?? string.Empty;
            Registrar("Orden recibida");
        }

        public void Registrar(string evento) => Historial.Add($"{DateTime.Now:dd/MM/yyyy HH:mm} - {evento}");

        public ArrayList BuscarHistorial(string criterio)
        {
            var resultados = new ArrayList();
            foreach (var item in Historial)
            {
                if (item != null && item.ToString()!.Contains(criterio, StringComparison.OrdinalIgnoreCase))
                    resultados.Add(item);
            }
            return resultados;
        }

        public void ModificarHistorial(int indice, string nuevoEvento)
        {
            if (indice < 0 || indice >= Historial.Count)
                throw new ArgumentOutOfRangeException(nameof(indice), "Índice de historial inválido");
            Historial[indice] = $"{DateTime.Now:dd/MM/yyyy HH:mm} - {nuevoEvento} (Editado)";
        }

        public void EliminarHistorial(int indice)
        {
            if (indice < 0 || indice >= Historial.Count)
                throw new ArgumentOutOfRangeException(nameof(indice), "Índice de historial inválido");
            Historial.RemoveAt(indice);
        }

        public List<string> ListarHistorial()
        {
            var lista = new List<string>();
            foreach (var item in Historial)
                if (item != null) lista.Add(item.ToString()!);
            return lista;
        }

        public void AgregarRepuesto(Repuesto repuesto, int cantidad)
        {
            if (!EstaAbierta) throw new InvalidOperationException("La orden ya está cerrada");
            repuesto.Rebajar(cantidad);
            var linea = Repuestos.FirstOrDefault(d => d.Repuesto.Id == repuesto.Id);
            if (linea != null) linea.Cantidad += cantidad;
            else Repuestos.Add(new DetalleRepuesto(repuesto, cantidad));
            Registrar($"Repuesto despachado: {repuesto.Nombre} x{cantidad}");
        }

        public void CambiarEstado(EstadoOrden nuevo)
        {
            if (Estado == EstadoOrden.Entregada) throw new InvalidOperationException("La orden ya fue entregada");
            if (nuevo == EstadoOrden.Entregada && Estado != EstadoOrden.Terminada)
                throw new InvalidOperationException("Solo se puede entregar una orden que esté terminada");
            if (nuevo == EstadoOrden.Terminada && Mecanicos.Count == 0)
                throw new InvalidOperationException("No se puede terminar una orden sin mecánico asignado");
            Estado = nuevo;
            Registrar($"Estado cambiado a {nuevo}");
        }

        public decimal ManoObra => TipoServicio?.TarifaManoObra ?? 0m;
        public decimal TotalRepuestos => Repuestos.Sum(r => r.Subtotal);
        public decimal Subtotal => ManoObra + TotalRepuestos;
        public decimal Descuento => Subtotal * (Cliente?.PorcentajeDescuento ?? 0m) / 100m;
        public decimal Impuesto => (Subtotal - Descuento) * TasaImpuesto;
        public decimal Total => Subtotal - Descuento + Impuesto;

        public string GenerarFactura()
        {
            // sb para ir armando el texto de la factura línea por línea en memoria sin estar creando cadenas nuevas cada vez que se concatena
            var sb = new StringBuilder();
            sb.AppendLine("================ FACTURA SERVIAUTO ================");
            sb.AppendLine($"Orden #{Id}   Fecha: {Fecha:dd/MM/yyyy}   Estado: {Estado}");
            sb.AppendLine($"Cliente : {Cliente.Nombre} ({Cliente.TipoCliente})");
            sb.AppendLine($"Vehículo: {Vehiculo.Placa} {Vehiculo.Marca} {Vehiculo.Modelo}");
            sb.AppendLine($"Mecánicos: {(Mecanicos.Count == 0 ? "(sin asignar)" : string.Join(", ", Mecanicos.Select(m => m.Nombre)))}");
            sb.AppendLine($"Diagnóstico: {Diagnostico}");
            sb.AppendLine("---------------------------------------------------");
            sb.AppendLine($"Mano de obra ({TipoServicio.Nombre}): ₡{ManoObra:N2}");
            foreach (var d in Repuestos)
                sb.AppendLine($"  {d.Repuesto.Nombre} x{d.Cantidad} @ ₡{d.PrecioUnitario:N2} = ₡{d.Subtotal:N2}");
            sb.AppendLine("---------------------------------------------------");
            sb.AppendLine($"Subtotal           : ₡{Subtotal:N2}");
            sb.AppendLine($"Descuento ({Cliente.PorcentajeDescuento}%)   : -₡{Descuento:N2}");
            sb.AppendLine($"Impuesto ventas 13%: ₡{Impuesto:N2}");
            sb.AppendLine($"TOTAL              : ₡{Total:N2}");
            sb.AppendLine("===================================================");
            return sb.ToString();
        }

        public string ObtenerDescripcion()
            => $"[{Id}] {Fecha:dd/MM/yyyy} | {Vehiculo.Placa} | {Cliente.Nombre} | {TipoServicio.Nombre} | {Estado} | Total ₡{Total:N2}";

        public override string ToString() => ObtenerDescripcion();
    }
}