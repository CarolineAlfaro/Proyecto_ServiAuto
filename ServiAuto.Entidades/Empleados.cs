namespace ServiAuto.Entidades
{
    public class Empleado : Persona
    {
        public string Sucursal { get; set; } = "Central";
        public DateTime FechaIngreso { get; set; } = DateTime.Today;
        public string Puesto { get; set; } = string.Empty;
        public decimal Salario { get; set; }
        public bool Disponible { get; set; } = true;

        public Empleado() { }

        public Empleado(string identificacion, string nombre) : base(identificacion, nombre) { }

        public Empleado(string identificacion, string nombre, string correo, string telefono, string sucursal)
            : base(identificacion, nombre, correo, telefono)
        {
            Sucursal = sucursal ?? "Central";
        }

        public override string ObtenerDescripcion()
            => $"[{Id}] {Nombre} ({Identificacion}) - Empleado, sucursal {Sucursal}";
    }

    public class Mecanico : Empleado
    {
        public string Especialidad { get; set; } = "Mecánica general";

        public Mecanico() { }

        public Mecanico(string identificacion, string nombre) : base(identificacion, nombre) { }

        public Mecanico(string identificacion, string nombre, string correo, string telefono,
                        string sucursal, string especialidad)
            : base(identificacion, nombre, correo, telefono, sucursal)
        {
            Especialidad = especialidad ?? "Mecánica general";
        }

        public override string ObtenerDescripcion()
            => $"[{Id}] Mecánico {Nombre} ({Identificacion}) - {Especialidad} - {Sucursal}";
    }

    public class AsesorServicio : Empleado
    {
        public AsesorServicio() { }

        public AsesorServicio(string identificacion, string nombre, string correo, string telefono, string sucursal)
            : base(identificacion, nombre, correo, telefono, sucursal) { }

        public override string ObtenerDescripcion()
            => $"[{Id}] Asesor {Nombre} ({Identificacion}) - {Sucursal}";
    }

    public class Administrador : Empleado
    {
        public Administrador() { }

        public Administrador(string identificacion, string nombre, string correo, string telefono, string sucursal)
            : base(identificacion, nombre, correo, telefono, sucursal) { }

        public override string ObtenerDescripcion()
            => $"[{Id}] Administrador {Nombre} ({Identificacion}) - {Sucursal}";
    }
}