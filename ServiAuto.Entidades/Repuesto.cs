using ServiAuto.Interfaces;

namespace ServiAuto.Entidades
{
    public class Repuesto : IEntidad
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public decimal Costo { get; set; }
        public decimal PrecioVenta { get; set; }
        public int ExistenciaMinima { get; set; }
        public int Existencia { get; set; }

        public bool BajoMinimo => Existencia <= ExistenciaMinima;

        public Repuesto() { }

        public Repuesto(string codigo, string nombre, int existencia, int existenciaMinima, decimal costo, decimal precioVenta)
        {
            Codigo = codigo != null ? codigo.ToUpper() : string.Empty;
            Nombre = nombre ?? string.Empty;
            Existencia = existencia;
            ExistenciaMinima = existenciaMinima;
            Costo = costo;
            PrecioVenta = precioVenta;
        }

        public void Ingresar(int cantidad)
        {
            if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser mayor que cero.");
            Existencia += cantidad;
        }

        public void Rebajar(int cantidad)
        {
            if (cantidad <= 0) throw new ArgumentException("La cantidad debe ser mayor que cero.");
            if (cantidad > Existencia)
                throw new InvalidOperationException(
                    $"Existencias insuficientes de '{Nombre}': solicitado {cantidad}, disponible {Existencia}.");
            Existencia -= cantidad;
        }

        public string ObtenerDescripcion()
            => $"[{Id}] {Codigo} - {Nombre} | Exist: {Existencia} (mín {ExistenciaMinima}) | Precio ₡{PrecioVenta:N2}"
               + (BajoMinimo ? "  ⚠ REORDEN" : "");

        public override string ToString() => ObtenerDescripcion();
    }
}