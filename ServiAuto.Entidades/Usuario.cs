using ServiAuto.Interfaces;

namespace ServiAuto.Entidades
{
    public class Usuario : IEntidad
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;
        public Rol Rol { get; set; }
        public string NombreCompleto { get; set; } = string.Empty;

        public Usuario() { }

        public Usuario(string nombreUsuario, string clave, Rol rol, string nombreCompleto)
        {
            NombreUsuario = nombreUsuario;
            Clave = clave;
            Rol = rol;
            NombreCompleto = nombreCompleto;
        }

        public string ObtenerDescripcion()
        {
            return $"[{Id}] {NombreCompleto} ({NombreUsuario}) - {Rol}";
        }

        public override string ToString()
        {
            return ObtenerDescripcion();
        }
    }
}