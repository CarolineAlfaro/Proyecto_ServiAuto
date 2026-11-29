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

                        int idOrdenNueva = db.QuerySingle<int>(sqlOrden, orden, transaction: transaccion);

                        foreach (DetalleRepuestoItem item in repuestos)
                        {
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