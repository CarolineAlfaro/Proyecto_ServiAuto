using Dapper;
using ServiAuto.Interfaces;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace ServiAuto.AccesoDatos
{
    public interface IRepositorio<T> where T : class, IEntidad
    {
        List<T> Listar(string sql, object parametros = null, CommandType tipo = CommandType.Text);
        T ObtenerPorId(string sql, int id);
        int Ejecutar(string sql, object parametros, CommandType tipo = CommandType.Text);
    }

    public class RepositorioDapper<T> : IRepositorio<T> where T : class, IEntidad
    {
        protected ConexionBD conexion;

        public RepositorioDapper(ConexionBD conexion)
        {
            this.conexion = conexion;
        }

        public List<T> Listar(string sql, object parametros = null, CommandType tipo = CommandType.Text)
        {
            using (IDbConnection db = conexion.ObtenerConexion())
            {
                return db.Query<T>(sql, parametros, commandType: tipo).ToList();
            }
        }

        public T ObtenerPorId(string sql, int id)
        {
            using (IDbConnection db = conexion.ObtenerConexion())
            {
                return db.QueryFirstOrDefault<T>(sql, new { Id = id });
            }
        }

        public int Ejecutar(string sql, object parametros, CommandType tipo = CommandType.Text)
        {
            using (IDbConnection db = conexion.ObtenerConexion())
            {
                return db.Execute(sql, parametros, commandType: tipo);
            }
        }
    }
}