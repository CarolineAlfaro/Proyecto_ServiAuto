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

            int abiertas = _almacen.ObtenerOrdenes().Count(o =>
                o.EstaAbierta && o.IdMecanico == mecanico.Id && o.Id != orden.Id);
            if (abiertas >= MaxOrdenesAbiertas)
                throw new InvalidOperationException(
                    $"{mecanico.Nombre} no está disponible: ya tiene {MaxOrdenesAbiertas} órdenes abiertas.");

            orden.Mecanicos.Add(mecanico);
            orden.IdMecanico = mecanico.Id;
            orden.Registrar($"Mecánico asignado: {mecanico.Nombre}");
        }

        public OrdenServicio AbrirOrden(Vehiculo vehiculo, Cliente cliente, TipoServicio tipo,
                                        string diagnostico, Mecanico mecanico, List<DetalleRepuestoItem>? repuestos = null)
        {
            var (orden, detalle) = PrepararOrden(null, [], vehiculo, cliente, tipo, diagnostico, mecanico, repuestos ?? []);
            orden.Id = _almacen.Ordenes.GuardarOrdenConRepuestos(orden, detalle);
            return orden;
        }

        public void EditarOrden(OrdenServicio original, List<DetalleRepuestoItem> detalleOriginal,
            Vehiculo vehiculo, Cliente cliente, TipoServicio tipo, string diagnostico, Mecanico mecanico,
            List<DetalleRepuestoItem> repuestos)
        {
            var (orden, detalle) = PrepararOrden(original, detalleOriginal, vehiculo, cliente, tipo, diagnostico, mecanico, repuestos);
            _almacen.Ordenes.EditarOrden(original, detalleOriginal, orden, detalle);
        }

        private (OrdenServicio Orden, List<DetalleRepuestoItem> Detalle) PrepararOrden(
            OrdenServicio? original, List<DetalleRepuestoItem> detalleOriginal, Vehiculo vehiculo, Cliente cliente,
            TipoServicio tipo, string diagnostico, Mecanico mecanico, List<DetalleRepuestoItem> repuestos)
        {
            var orden = new OrdenServicio(vehiculo, cliente, tipo, diagnostico)
            {
                Id = original?.Id ?? 0,
                Estado = original?.Estado ?? EstadoOrden.Recibida,
                Observaciones = diagnostico
            };
            if (!orden.EstaAbierta)
                throw new InvalidOperationException("Solo se pueden editar órdenes abiertas.");
            AsignarMecanico(orden, mecanico);

            var detalle = new List<DetalleRepuestoItem>();
            if (repuestos.Count == 0)
                return (orden, detalle);
            var inventario = _almacen.ObtenerRepuestos().ToDictionary(r => r.Id);
            var precios = detalleOriginal.ToDictionary(r => r.IdRepuesto, r => r.PrecioUnitario);
            foreach (var item in repuestos)
            {
                if (item.Cantidad <= 0)
                    throw new ArgumentException("La cantidad de repuestos debe ser mayor que cero.");
                if (!inventario.TryGetValue(item.IdRepuesto, out var repuesto))
                    throw new InvalidOperationException($"Ya no existe el repuesto #{item.IdRepuesto}.");
                decimal precio = precios.GetValueOrDefault(item.IdRepuesto, repuesto.PrecioVenta);
                detalle.Add(new DetalleRepuestoItem { IdRepuesto = repuesto.Id, Cantidad = item.Cantidad, PrecioUnitario = precio });
                orden.Repuestos.Add(new DetalleRepuesto(repuesto, item.Cantidad) { PrecioUnitario = precio });
            }
            return (orden, detalle);
        }
    }
}
