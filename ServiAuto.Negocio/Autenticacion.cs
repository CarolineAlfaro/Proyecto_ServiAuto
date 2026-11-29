using ServiAuto.Entidades;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ServiAuto.Negocio
{
    public static class Autenticacion
    {
        public static Usuario Validar(List<Usuario> usuarios, string nombre, string clave)
        {
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(clave)) return null;
            return usuarios.FirstOrDefault(u =>
                u.NombreUsuario.Equals(nombre.Trim(), StringComparison.OrdinalIgnoreCase) && u.Clave == clave);
        }

        public static Usuario ValidarDesdeBD(Almacen almacen, string nombre, string clave)
        {
            var usuarios = almacen.ObtenerUsuarios();
            return Validar(usuarios, nombre, clave);
        }
    }
}