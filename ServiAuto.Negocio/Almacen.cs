using ServiAuto.AccesoDatos;
using ServiAuto.Entidades;
using System.Collections.Generic;
using System.Data;

namespace ServiAuto.Negocio
{
    public class Almacen
    {
        private ConexionBD conexion;
        public RepositorioDapper<Cliente> Clientes { get; set; }
        public RepositorioDapper<Vehiculo> Vehiculos { get; set; }
        public RepositorioDapper<Empleado> Empleados { get; set; }
        public RepositorioDapper<Mecanico> Mecanicos { get; set; }
        public RepositorioDapper<Repuesto> Repuestos { get; set; }
        public RepositorioDapper<TipoServicio> Servicios { get; set; }
        public OrdenServicioRepositorio Ordenes { get; set; }

        public Almacen()
        {
            conexion = new ConexionBD();
            Clientes = new RepositorioDapper<Cliente>(conexion);
            Vehiculos = new RepositorioDapper<Vehiculo>(conexion);
            Empleados = new RepositorioDapper<Empleado>(conexion);
            Mecanicos = new RepositorioDapper<Mecanico>(conexion);
            Repuestos = new RepositorioDapper<Repuesto>(conexion);
            Servicios = new RepositorioDapper<TipoServicio>(conexion);
            Ordenes = new OrdenServicioRepositorio(conexion);
        }

        // read
        public List<Cliente> ObtenerClientes()
            => Clientes.Listar("SELECT IdCliente AS Id, Cedula AS Identificacion, Nombre, Telefono, Correo, TipoCliente, Direccion, ContactoEmpresa FROM Clientes");

        public List<Vehiculo> ObtenerVehiculos()
            => Vehiculos.Listar("SELECT IdVehiculo AS Id, IdCliente, Placa, Marca, Modelo, Anio, Color FROM Vehiculos");

        public List<Mecanico> ObtenerMecanicos()
            => Mecanicos.Listar("SELECT IdEmpleado AS Id, Cedula AS Identificacion, Nombre, Telefono, Correo, Puesto, Salario, Disponible FROM Empleados WHERE Puesto = 'Mecanico'");

        public List<Repuesto> ObtenerRepuestos()
            => Repuestos.Listar("SELECT IdRepuesto AS Id, Codigo, Nombre, Precio AS PrecioVenta, Stock AS Existencia FROM Repuestos");

        public List<TipoServicio> ObtenerServicios()
            => Servicios.Listar("SELECT IdTipoServicio AS Id, Nombre, PrecioManoObra AS TarifaManoObra FROM TiposServicio");

        public List<OrdenServicio> ObtenerOrdenes()
            => Ordenes.ListarOrdenes();

        public List<Usuario> ObtenerUsuarios()
        {
            var repoUsuarios = new RepositorioDapper<Usuario>(conexion);
            return repoUsuarios.Listar("SELECT IdUsuario AS Id, Usuario AS NombreUsuario, Clave, Rol FROM Usuarios");
        }

        // create, update y delete
        public int InsertarCliente(Cliente c, string tipoCliente, string? direccion = null, string? contacto = null)
        {
            return Clientes.Ejecutar("sp_InsertarCliente", new
            {
                Cedula = c.Identificacion,
                Nombre = c.Nombre,
                Telefono = c.Telefono,
                Correo = c.Correo,
                TipoCliente = tipoCliente,
                Direccion = direccion,
                ContactoEmpresa = contacto
            }, CommandType.StoredProcedure);
        }

        public int ActualizarCliente(Cliente c, string? direccion = null, string? contacto = null)
        {
            return Clientes.Ejecutar("sp_ActualizarCliente", new
            {
                IdCliente = c.Id,
                Nombre = c.Nombre,
                Telefono = c.Telefono,
                Correo = c.Correo,
                Direccion = direccion,
                ContactoEmpresa = contacto
            }, CommandType.StoredProcedure);
        }

        public int EliminarCliente(int idCliente)
        {
            return Clientes.Ejecutar("sp_EliminarCliente", new { IdCliente = idCliente }, CommandType.StoredProcedure);
        }

        public int InsertarVehiculo(Vehiculo v)
        {
            return Vehiculos.Ejecutar("sp_InsertarVehiculo", new
            {
                IdCliente = v.IdCliente,
                Placa = v.Placa,
                Marca = v.Marca,
                Modelo = v.Modelo,
                Anio = v.Anio,
                Color = v.Color
            }, CommandType.StoredProcedure);
        }

        public int ActualizarVehiculo(Vehiculo v)
        {
            return Vehiculos.Ejecutar("sp_ActualizarVehiculo", new
            {
                IdVehiculo = v.Id,
                Placa = v.Placa,
                Marca = v.Marca,
                Modelo = v.Modelo,
                Anio = v.Anio,
                Color = v.Color
            }, CommandType.StoredProcedure);
        }

        public int InsertarRepuesto(Repuesto r)
        {
            return Repuestos.Ejecutar("sp_InsertarRepuesto", new
            {
                Codigo = r.Codigo,
                Nombre = r.Nombre,
                Precio = r.PrecioVenta,
                Stock = r.Existencia
            }, CommandType.StoredProcedure);
        }

        public int ActualizarRepuesto(Repuesto r)
        {
            return Repuestos.Ejecutar("sp_ActualizarRepuesto", new
            {
                IdRepuesto = r.Id,
                Codigo = r.Codigo,
                Nombre = r.Nombre,
                Precio = r.PrecioVenta,
                Stock = r.Existencia
            }, CommandType.StoredProcedure);
        }

        /// <summary>Elimina el vehículo identificado, si las relaciones de SQL Server lo permiten.</summary>
        public int EliminarVehiculo(int idVehiculo)
            => Vehiculos.Ejecutar("dbo.sp_ServiAuto_EliminarVehiculo", new { IdVehiculo = idVehiculo }, CommandType.StoredProcedure);

        /// <summary>Actualiza los datos comerciales del repuesto y devuelve las filas afectadas.</summary>
        public int ActualizarFichaRepuesto(Repuesto repuesto)
            => Repuestos.Ejecutar("dbo.sp_ServiAuto_ActualizarFichaRepuesto", new
            {
                IdRepuesto = repuesto.Id,
                repuesto.Codigo,
                repuesto.Nombre,
                Precio = repuesto.PrecioVenta
            }, CommandType.StoredProcedure);

        public int EliminarRepuesto(int idRepuesto)
        {
            return Repuestos.Ejecutar("sp_EliminarRepuesto", new { IdRepuesto = idRepuesto }, CommandType.StoredProcedure);
        }
    }
}
