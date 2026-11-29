using ServiAuto.Interfaces;

namespace ServiAuto.Entidades
{
    public class TipoServicio : IEntidad
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public decimal TarifaManoObra { get; set; }

        public TipoServicio() { }

        public TipoServicio(string nombre, decimal tarifa)
        {
            Nombre = nombre ?? string.Empty;
            TarifaManoObra = tarifa;
        }

        public string ObtenerDescripcion() => $"[{Id}] {Nombre} - Mano de obra ₡{TarifaManoObra:N2}";

        public override string ToString() => ObtenerDescripcion();
    }
}