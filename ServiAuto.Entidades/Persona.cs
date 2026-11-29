using ServiAuto.Interfaces;

namespace ServiAuto.Entidades
{
    public abstract class Persona : IEntidad
    {
        public int Id { get; set; }
        public string Identificacion { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;

        protected Persona() { }

        protected Persona(string identificacion, string nombre)
        {
            Identificacion = identificacion ?? string.Empty;
            Nombre = nombre ?? string.Empty;
        }

        protected Persona(string identificacion, string nombre, string correo, string telefono)
            : this(identificacion, nombre)
        {
            Correo = correo ?? string.Empty;
            Telefono = telefono ?? string.Empty;
        }

        public abstract string ObtenerDescripcion();

        public override string ToString() => ObtenerDescripcion();
    }
}