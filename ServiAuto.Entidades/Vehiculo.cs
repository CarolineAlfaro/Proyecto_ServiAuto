using ServiAuto.Interfaces;

namespace ServiAuto.Entidades
{
    public class Vehiculo : IEntidad
    {
        public int Id { get; set; }
        public int IdCliente { get; set; }
        public string Placa { get; set; } = string.Empty;
        public string Marca { get; set; } = string.Empty;
        public string Modelo { get; set; } = string.Empty;
        public int Anio { get; set; }
        public int Kilometraje { get; set; }
        public string Color { get; set; } = string.Empty;

        public Vehiculo() { }

        public Vehiculo(string placa, string marca, string modelo, int anio, int kilometraje, int idCliente, string color = "")
        {
            Placa = placa != null ? placa.ToUpper() : string.Empty;
            Marca = marca ?? string.Empty;
            Modelo = modelo ?? string.Empty;
            Anio = anio;
            Kilometraje = kilometraje;
            IdCliente = idCliente;
            Color = color ?? string.Empty;
        }

        public string ObtenerDescripcion()
            => $"[{Id}] {Placa} - {Marca} {Modelo} {Anio} ({Color}) - {Kilometraje:N0} km (Cliente #{IdCliente})";

        public override string ToString() => ObtenerDescripcion();
    }
}