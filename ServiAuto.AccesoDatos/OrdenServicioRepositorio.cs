using Dapper;
using Microsoft.Data.SqlClient;
using ServiAuto.Entidades;
using System.Collections.Generic;
using System.Data;

namespace ServiAuto.AccesoDatos
{
    public class DetalleRepuestoItem
    {
        public int IdRepuesto { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
    }

    public class OrdenServicioRepositorio : RepositorioDapper<OrdenServicio>
    {
        private const string ColumnasOrden = "IdOrden AS Id, IdVehiculo, IdMecanico, IdTipoServicio, Fecha, Observaciones, Estado";

        public OrdenServicioRepositorio(ConexionBD conexion) : base(conexion) { }

        public List<OrdenServicio> ListarOrdenes()
        {
            using IDbConnection db = conexion.ObtenerConexion();
            return db.Query<OrdenServicio, string, OrdenServicio>(
                $"SELECT {ColumnasOrden} FROM dbo.OrdenesServicio", MapearEstado, splitOn: "Estado").ToList();
        }

        private static OrdenServicio MapearEstado(OrdenServicio orden, string estado)
        {
            orden.Estado = LeerEstado(estado);
            return orden;
        }

        public (OrdenServicio Orden, List<DetalleRepuestoItem> Repuestos) ObtenerParaEditar(int id)
            => EnTransaccion((db, tx) => CargarOrdenAbierta(db, tx, id));

        public void EditarOrden(OrdenServicio original, List<DetalleRepuestoItem> detalleOriginal,
            OrdenServicio cambios, List<DetalleRepuestoItem> repuestos)
        {
            EnTransaccion((db, tx) =>
            {
                var (actual, detalleActual) = CargarOrdenAbierta(db, tx, original.Id);
                if ((actual.IdVehiculo, actual.IdMecanico, actual.IdTipoServicio, actual.Observaciones, actual.Estado)
                    != (original.IdVehiculo, original.IdMecanico, original.IdTipoServicio, original.Observaciones, original.Estado)
                    || !detalleActual.Select(DatosDetalle).SequenceEqual(detalleOriginal.OrderBy(r => r.IdRepuesto).Select(DatosDetalle)))
                {
                    throw new InvalidOperationException($"La orden #{original.Id} cambió. Volvé a abrirla antes de guardar.");
                }

                AjustarInventario(db, tx, detalleActual, repuestos);
                db.Execute("""
                    UPDATE dbo.OrdenesServicio
                    SET IdVehiculo = @IdVehiculo, IdMecanico = @IdMecanico, IdTipoServicio = @IdTipoServicio,
                        Observaciones = @Observaciones, Descuento = @Descuento, Impuesto = @Impuesto, Total = @Total
                    WHERE IdOrden = @Id
                    """, new
                {
                    original.Id, cambios.IdVehiculo, cambios.IdMecanico, cambios.IdTipoServicio,
                    cambios.Observaciones, cambios.Descuento, cambios.Impuesto, cambios.Total
                }, tx);
                db.Execute("DELETE FROM dbo.DetalleOrden WHERE IdOrden = @Id", new { original.Id }, tx);
                InsertarDetalles(db, tx, original.Id, repuestos);
                return original.Id;
            });
        }

        public void EliminarOrden(int id)
        {
            try
            {
                EnTransaccion((db, tx) =>
                {
                    var (_, detalle) = CargarOrdenAbierta(db, tx, id);
                    AjustarInventario(db, tx, detalle, []);
                    db.Execute("DELETE FROM dbo.DetalleOrden WHERE IdOrden = @id", new { id }, tx);
                    return db.Execute("DELETE FROM dbo.OrdenesServicio WHERE IdOrden = @id", new { id }, tx);
                });
            }
            catch (SqlException ex) when (ex.Number == 547)
            {
                throw new InvalidOperationException(
                    $"SQL Server impide eliminar la orden #{id} por una restricción de integridad o por registros relacionados.", ex);
            }
        }

        private static (int Id, int Cantidad, decimal Precio) DatosDetalle(DetalleRepuestoItem item)
            => (item.IdRepuesto, item.Cantidad, item.PrecioUnitario);

        private static (OrdenServicio Orden, List<DetalleRepuestoItem> Repuestos) CargarOrdenAbierta(
            IDbConnection db, IDbTransaction tx, int id)
        {
            var orden = db.Query<OrdenServicio, string, OrdenServicio>(
                $"SELECT {ColumnasOrden} FROM dbo.OrdenesServicio WITH (UPDLOCK, HOLDLOCK) WHERE IdOrden = @id",
                MapearEstado, new { id }, tx, splitOn: "Estado").SingleOrDefault()
                ?? throw new InvalidOperationException($"La orden #{id} ya no existe.");
            if (!orden.EstaAbierta)
                throw new InvalidOperationException($"La orden #{id} está {TextoEstado(orden.Estado)}. Solo se pueden modificar órdenes abiertas.");

            var repuestos = db.Query<DetalleRepuestoItem>("""
                SELECT IdRepuesto, Cantidad, PrecioUnitario FROM dbo.DetalleOrden WITH (UPDLOCK, HOLDLOCK)
                WHERE IdOrden = @id ORDER BY IdRepuesto
                """, new { id }, tx).ToList();
            return (orden, repuestos);
        }

        public int ActualizarEstado(int id, EstadoOrden estado)
        {
            return Ejecutar("UPDATE dbo.OrdenesServicio SET Estado = @Estado WHERE IdOrden = @Id",
                new { Id = id, Estado = TextoEstado(estado) });
        }

        public static string TextoEstado(EstadoOrden estado) => estado switch
        {
            EstadoOrden.Recibida => "Abierta",
            EstadoOrden.EnProceso => "En Proceso",
            EstadoOrden.EnEsperaRepuesto => "En Espera de Repuesto",
            EstadoOrden.Terminada => "Finalizada",
            EstadoOrden.Entregada => "Entregada",
            _ => throw new ArgumentOutOfRangeException(nameof(estado), estado, "Estado de orden no válido.")
        };

        private static EstadoOrden LeerEstado(string texto)
        {
            return texto.Trim().ToUpperInvariant() switch
            {
                "ABIERTA" => EstadoOrden.Recibida,
                "EN PROCESO" => EstadoOrden.EnProceso,
                "EN ESPERA DE REPUESTO" => EstadoOrden.EnEsperaRepuesto,
                "FINALIZADA" => EstadoOrden.Terminada,
                // Las versiones anteriores podían guardar el nombre del enum o su valor numérico.
                _ when Enum.TryParse(texto, ignoreCase: true, out EstadoOrden estado) && Enum.IsDefined(estado) => estado,
                _ => throw new DataException($"Estado de orden desconocido: '{texto}'.")
            };
        }

        public int GuardarOrdenConRepuestos(OrdenServicio orden, List<DetalleRepuestoItem> repuestos)
        {
            using (IDbConnection db = conexion.ObtenerConexion())
            {
                db.Open();
                using (IDbTransaction transaccion = db.BeginTransaction())
                {
                    try
                    {
                        string sqlOrden = @"INSERT INTO OrdenesServicio (IdVehiculo, IdMecanico, IdTipoServicio, Fecha, Estado, Observaciones, Descuento, Impuesto, Total)
                                            VALUES (@IdVehiculo, @IdMecanico, @IdTipoServicio, GETDATE(), @Estado, @Observaciones, @Descuento, @Impuesto, @Total);
                                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                        int idOrdenNueva = db.QuerySingle<int>(sqlOrden, new
                        {
                            orden.IdVehiculo,
                            orden.IdMecanico,
                            orden.IdTipoServicio,
                            Estado = TextoEstado(orden.Estado),
                            orden.Observaciones,
                            orden.Descuento,
                            orden.Impuesto,
                            orden.Total
                        }, transaction: transaccion);

                        AjustarInventario(db, transaccion, [], repuestos);
                        InsertarDetalles(db, transaccion, idOrdenNueva, repuestos);

                        transaccion.Commit();
                        return idOrdenNueva;
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
        }
        private static void AjustarInventario(IDbConnection db, IDbTransaction tx,
            List<DetalleRepuestoItem> anteriores, List<DetalleRepuestoItem> nuevos)
        {
            if (nuevos.Any(r => r.Cantidad <= 0))
                throw new ArgumentException("La cantidad de repuestos debe ser mayor que cero.");
            if (nuevos.Select(r => r.IdRepuesto).Distinct().Count() != nuevos.Count)
                throw new ArgumentException("Solo puede haber un renglón por repuesto.");

            var antes = anteriores.ToDictionary(r => r.IdRepuesto, r => r.Cantidad);
            var despues = nuevos.ToDictionary(r => r.IdRepuesto, r => r.Cantidad);
            foreach (int id in antes.Keys.Union(despues.Keys).OrderBy(id => id))
            {
                long ajuste = (long)antes.GetValueOrDefault(id) - despues.GetValueOrDefault(id);
                if (ajuste == 0)
                    continue;
                int? stock = db.QuerySingleOrDefault<int?>(
                    "SELECT Stock FROM dbo.Repuestos WITH (UPDLOCK, HOLDLOCK) WHERE IdRepuesto = @id", new { id }, tx);
                if (stock is null)
                    throw new InvalidOperationException($"Ya no existe el repuesto #{id}.");
                long saldo = stock.Value + ajuste;
                if (saldo < 0)
                    throw new InvalidOperationException($"Existencias insuficientes para el repuesto #{id}.");
                if (saldo > int.MaxValue || ajuste > int.MaxValue || ajuste < -int.MaxValue)
                    throw new InvalidOperationException($"El ajuste supera el límite de existencias del repuesto #{id}.");

                if (ajuste < 0)
                    db.Execute("dbo.sp_RebajarStock", new { IdRepuesto = id, CantidadUsada = (int)-ajuste }, tx,
                        commandType: CommandType.StoredProcedure);
                else
                    db.Execute("dbo.sp_AumentarStock", new { IdRepuesto = id, CantidadNueva = (int)ajuste }, tx,
                        commandType: CommandType.StoredProcedure);
            }
        }

        private static void InsertarDetalles(IDbConnection db, IDbTransaction tx, int id, List<DetalleRepuestoItem> repuestos)
        {
            if (repuestos.Count == 0)
                return;
            db.Execute("""
                INSERT INTO dbo.DetalleOrden (IdOrden, IdRepuesto, Cantidad, PrecioUnitario)
                VALUES (@IdOrden, @IdRepuesto, @Cantidad, @PrecioUnitario)
                """, repuestos.Select(r => new { IdOrden = id, r.IdRepuesto, r.Cantidad, r.PrecioUnitario }), tx);
        }

        private T EnTransaccion<T>(Func<IDbConnection, IDbTransaction, T> operacion)
        {
            using IDbConnection db = conexion.ObtenerConexion();
            db.Open();
            using IDbTransaction tx = db.BeginTransaction();
            T resultado = operacion(db, tx);
            tx.Commit();
            return resultado;
        }
    }
}
