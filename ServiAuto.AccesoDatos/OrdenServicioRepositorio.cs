using Dapper;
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
        public OrdenServicioRepositorio(ConexionBD conexion) : base(conexion) { }

        public List<OrdenServicio> ListarOrdenes()
        {
            const string sql = @"SELECT IdOrden AS Id, IdVehiculo, IdMecanico, IdTipoServicio, Fecha, Observaciones, Estado
                                 FROM dbo.OrdenesServicio";
            using IDbConnection db = conexion.ObtenerConexion();
            return db.Query<OrdenServicio, string, OrdenServicio>(sql, (orden, estado) =>
            {
                orden.Estado = LeerEstado(estado);
                return orden;
            }, splitOn: "Estado").ToList();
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

                        foreach (DetalleRepuestoItem item in repuestos.OrderBy(item => item.IdRepuesto))
                        {
                            int? stock = db.QuerySingleOrDefault<int?>(
                                "SELECT Stock FROM Repuestos WITH (UPDLOCK, HOLDLOCK) WHERE IdRepuesto = @IdRepuesto",
                                new { item.IdRepuesto }, transaction: transaccion);
                            if (item.Cantidad <= 0 || stock is null || stock.Value < item.Cantidad)
                                throw new InvalidOperationException($"Existencias insuficientes para el repuesto #{item.IdRepuesto}.");

                            string sqlDetalle = @"INSERT INTO DetalleOrden (IdOrden, IdRepuesto, Cantidad, PrecioUnitario)
                                                  VALUES (@IdOrden, @IdRepuesto, @Cantidad, @PrecioUnitario);";

                            db.Execute(sqlDetalle, new
                            {
                                IdOrden = idOrdenNueva,
                                IdRepuesto = item.IdRepuesto,
                                Cantidad = item.Cantidad,
                                PrecioUnitario = item.PrecioUnitario
                            }, transaction: transaccion);

                            db.Execute("sp_RebajarStock",
                                new { IdRepuesto = item.IdRepuesto, CantidadUsada = item.Cantidad },
                                transaction: transaccion,
                                commandType: CommandType.StoredProcedure);
                        }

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
    }
}
