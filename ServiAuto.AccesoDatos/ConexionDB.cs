using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;

namespace ServiAuto.AccesoDatos
{
    public class ConexionBD
    {
        private string cadenaConexion;

        public ConexionBD()
        {
            ConfigurationBuilder builder = new ConfigurationBuilder();
            builder.SetBasePath(AppDomain.CurrentDomain.BaseDirectory);
            builder.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

            IConfigurationRoot config = builder.Build();
            cadenaConexion = config.GetConnectionString("ServiAutoDB");
        }

        public IDbConnection ObtenerConexion()
        {
            return new SqlConnection(cadenaConexion);
        }
    }
}