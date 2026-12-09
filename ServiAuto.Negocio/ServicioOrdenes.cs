using ServiAuto.AccesoDatos;
using ServiAuto.Entidades;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ServiAuto.Negocio
{
    public class ServicioOrdenes
    {
        public const int MaxOrdenesAbiertas = 3;
        private readonly Almacen _almacen;

        public ServicioOrdenes(Almacen almacen)
        {
            _almacen = almacen;
        }

        public int OrdenesAbiertasDe(Mecanico mecanico)
        {
            var todas = _almacen.ObtenerOrdenes();
            return todas.Count(o => o.EstaAbierta && o.IdMecanico == mecanico.Id);
        }

        public void AsignarMecanico(OrdenServicio orden, Mecanico mecanico)
        {
            if (orden.Mecanicos.Any(m => m.Id == mecanico.Id))
                throw new InvalidOperationException("Ese mecánico ya está asignado a la orden.");

            if (OrdenesAbiertasDe(mecanico) >= MaxOrdenesAbiertas)
                throw new InvalidOperationException(
                    $"{mecanico.Nombre} no está disponible: ya tiene {MaxOrdenesAbiertas} órdenes abiertas.");

            orden.Mecanicos.Add(mecanico);
            orden.IdMecanico = mecanico.Id;
            orden.Registrar($"Mecánico asignado: {mecanico.Nombre}");
        }

        public OrdenServicio AbrirOrden(Vehiculo vehiculo, Cliente cliente, TipoServicio tipo,
                                        string diagnostico, Mecanico mecanico, List<DetalleRepuestoItem>? repuestos = null)
        {
            var orden = new OrdenServicio(vehiculo, cliente, tipo, diagnostico)
            {
                Observaciones = diagnostico
            };
            AsignarMecanico(orden, mecanico);

            if (repuestos == null)
            {
                repuestos = new List<DetalleRepuestoItem>();
            }

            if (repuestos.Count > 0)
            {
                var inventario = _almacen.ObtenerRepuestos().ToDictionary(repuesto => repuesto.Id);
                foreach (var item in repuestos)
                {
                    if (!inventario.TryGetValue(item.IdRepuesto, out var repuesto))
                        throw new InvalidOperationException("El repuesto ya no está disponible.");
                    orden.AgregarRepuesto(repuesto, item.Cantidad);
                    item.PrecioUnitario = repuesto.PrecioVenta;
                }
            }

            orden.Id = _almacen.Ordenes.GuardarOrdenConRepuestos(orden, repuestos);
            return orden;
        }
    }
}