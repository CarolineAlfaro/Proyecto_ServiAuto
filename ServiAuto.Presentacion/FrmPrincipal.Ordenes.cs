using ServiAuto.AccesoDatos;
using ServiAuto.Entidades;
using ServiAuto.Negocio;
using ServiAuto.Utilidades;

namespace ServiAuto.Presentacion;

internal sealed partial class FrmPrincipal
{
    private TablaModulo<OrdenServicio> TablaOrdenes(Func<List<OrdenServicio>> cargar)
    {
        var vehiculos = almacen.ObtenerVehiculos().ToDictionary(v => v.Id);
        var clientes = almacen.ObtenerClientes().ToDictionary(c => c.Id, c => c.Nombre);
        var mecanicos = almacen.ObtenerMecanicos().ToDictionary(m => m.Id, m => m.Nombre);

        string Placa(OrdenServicio orden) => vehiculos.GetValueOrDefault(orden.IdVehiculo)?.Placa ?? "";
        string ClienteDe(OrdenServicio orden) => vehiculos.TryGetValue(orden.IdVehiculo, out var vehiculo)
            ? clientes.GetValueOrDefault(vehiculo.IdCliente, "") : "";
        string MecanicoDe(OrdenServicio orden) => mecanicos.GetValueOrDefault(orden.IdMecanico, "");
        string EstadoDe(OrdenServicio orden) => OrdenServicioRepositorio.TextoEstado(orden.Estado);

        var tabla = new TablaModulo<OrdenServicio>(cargar,
            ("Orden", o => o.Id), ("Fecha", o => o.Fecha.ToString("dd/MM/yyyy")),
            ("Placa", Placa), ("Cliente", ClienteDe), ("Mecánico", MecanicoDe),
            ("Estado", EstadoDe), ("Observaciones", o => o.Observaciones));
        tabla.Filtro("Placa", Placa);
        tabla.Filtro("Cliente", ClienteDe);
        tabla.Filtro("Mecánico", MecanicoDe);
        tabla.Filtro("Estado", EstadoDe);
        return tabla;
    }

    private Control Ordenes(Rol rol)
    {
        var tabla = TablaOrdenes(almacen.ObtenerOrdenes);
        if (rol is Rol.Administrador or Rol.Asesor)
        {
            tabla.Boton("Nueva orden", () => AbrirOrden(tabla));
            tabla.Boton("Editar orden", () => AbrirOrden(tabla, tabla.Seleccion.Id), requiereSeleccion: true);
            tabla.Boton("Eliminar orden", () => EliminarOrden(tabla, ConfirmarEliminacionOrden), requiereSeleccion: true);
        }
        tabla.Recargar();
        return tabla;
    }

    private Control ReportesOrdenes()
    {
        var desde = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddMonths(-1) };
        var hasta = new DateTimePicker { Format = DateTimePickerFormat.Short };
        var tabla = TablaOrdenes(() =>
        {
            if (desde.Value.Date > hasta.Value.Date)
                throw new ArgumentException("La fecha inicial debe ser anterior o igual a la final.");
            return almacen.ObtenerOrdenes().Where(o => o.Fecha.Date >= desde.Value.Date
                && o.Fecha.Date <= hasta.Value.Date).ToList();
        });
        tabla.Boton("Exportar CSV", tabla.Exportar);
        var fechas = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        fechas.Controls.AddRange([
            new Label { Text = "Desde", AutoSize = true }, desde,
            new Label { Text = "Hasta", AutoSize = true }, hasta
        ]);
        var contenedor = new Panel { Dock = DockStyle.Fill };
        contenedor.Controls.Add(tabla);
        contenedor.Controls.Add(fechas);
        desde.ValueChanged += (_, _) => tabla.Actualizar();
        hasta.ValueChanged += (_, _) => tabla.Actualizar();
        tabla.Recargar();
        return contenedor;
    }

    private bool ConfirmarEliminacionOrden(int id)
        => MessageBox.Show(this,
            $"¿Eliminar la orden #{id}? Los repuestos despachados de esta orden volverán a existencias.",
            "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
            == DialogResult.Yes;

    private void EliminarOrden(TablaModulo<OrdenServicio> tabla, Func<int, bool> confirmar)
    {
        int id = tabla.Seleccion.Id;
        if (!confirmar(id))
            return;

        almacen.Ordenes.EliminarOrden(id);
        tabla.Recargar();
    }

    private void AbrirOrden(TablaModulo<OrdenServicio> tabla, int? id = null)
    {
        OrdenServicio? original = null;
        List<DetalleRepuestoItem> detalleOriginal = [];
        if (id is int idOrden)
            (original, detalleOriginal) = almacen.Ordenes.ObtenerParaEditar(idOrden);

        var clientes = almacen.ObtenerClientes().ToDictionary(c => c.Id);
        var inventario = almacen.ObtenerRepuestos().ToDictionary(r => r.Id);
        var despachados = detalleOriginal.ToDictionary(r => r.IdRepuesto);
        using var dialogo = DialogoCampos.Crear(id.HasValue ? $"Editar orden #{id}" : "Abrir orden de servicio", anchoCliente: 650);
        var vehiculos = dialogo.Lista("Vehículo", almacen.ObtenerVehiculos(), nameof(Vehiculo.Placa));
        var mecanicos = dialogo.Lista("Mecánico", almacen.ObtenerMecanicos(), nameof(Mecanico.Nombre));
        var servicios = dialogo.Lista("Tipo de servicio", almacen.ObtenerServicios(), nameof(TipoServicio.Nombre));
        var diagnostico = dialogo.Texto("Diagnóstico", original?.Observaciones ?? "");
        diagnostico.MaxLength = 200;
        var repuestos = dialogo.Lista("Repuesto",
            inventario.Values.Where(r => r.Existencia > 0 || despachados.ContainsKey(r.Id)).ToList(), nameof(Repuesto.Nombre));
        var cantidad = new NumericUpDown { Minimum = 1, Maximum = int.MaxValue, Value = 1 };
        dialogo.Agregar("Cantidad", cantidad);
        var lista = new ListBox { Height = 128, IntegralHeight = false };
        dialogo.Agregar("Repuestos por despachar", lista);
        var acciones = new FlowLayoutPanel { AutoSize = true };
        var agregar = new Button { Text = "Agregar repuesto", AutoSize = true };
        var quitar = new Button { Text = "Quitar", AutoSize = true };
        acciones.Controls.AddRange([agregar, quitar]);
        dialogo.Agregar("", acciones);
        var detalle = detalleOriginal.Select(r => new DetalleRepuestoItem
        {
            IdRepuesto = r.IdRepuesto, Cantidad = r.Cantidad, PrecioUnitario = r.PrecioUnitario
        }).ToList();
        string DescribirRepuesto(DetalleRepuestoItem item) => $"{inventario[item.IdRepuesto].Nombre} × {item.Cantidad}";
        lista.Items.AddRange(detalle.Select(DescribirRepuesto).ToArray());
        var total = new Label { AutoSize = true };
        dialogo.Agregar("Total estimado", total);

        void ActualizarTotal()
        {
            if (vehiculos.SelectedItem is not Vehiculo vehiculo || servicios.SelectedItem is not TipoServicio servicio
                || !clientes.TryGetValue(vehiculo.IdCliente, out var cliente))
            {
                total.Text = "Seleccioná vehículo y servicio";
                return;
            }

            var orden = new OrdenServicio(vehiculo, cliente, servicio, diagnostico.Text);
            foreach (var linea in detalle)
                orden.Repuestos.Add(new DetalleRepuesto(inventario[linea.IdRepuesto], linea.Cantidad)
                    { PrecioUnitario = linea.PrecioUnitario });
            total.Text = $"₡{orden.Total:N2} (IVA incluido)";
        }

        agregar.Click += (_, _) =>
        {
            if (repuestos.SelectedItem is not Repuesto repuesto)
                return;
            int unidades = (int)cantidad.Value;
            int yaAgregadas = detalle.Find(item => item.IdRepuesto == repuesto.Id)?.Cantidad ?? 0;
            var previo = despachados.GetValueOrDefault(repuesto.Id);
            long cantidadNueva = (long)yaAgregadas + unidades;
            if (cantidadNueva > (long)repuesto.Existencia + (previo?.Cantidad ?? 0) || cantidadNueva > int.MaxValue)
            {
                MessageBox.Show(dialogo, "Las existencias son insuficientes para esa cantidad.", "Repuestos");
                return;
            }
            int indice = detalle.FindIndex(item => item.IdRepuesto == repuesto.Id);
            if (indice < 0)
            {
                var item = new DetalleRepuestoItem
                {
                    IdRepuesto = repuesto.Id, Cantidad = unidades, PrecioUnitario = previo?.PrecioUnitario ?? repuesto.PrecioVenta
                };
                detalle.Add(item);
                lista.Items.Add(DescribirRepuesto(item));
            }
            else
            {
                detalle[indice].Cantidad = (int)cantidadNueva;
                lista.Items[indice] = DescribirRepuesto(detalle[indice]);
            }
            ActualizarTotal();
        };
        quitar.Click += (_, _) =>
        {
            int indice = lista.SelectedIndex;
            if (indice < 0)
                return;
            detalle.RemoveAt(indice);
            lista.Items.RemoveAt(indice);
            ActualizarTotal();
        };
        vehiculos.SelectedValueChanged += (_, _) => ActualizarTotal();
        servicios.SelectedValueChanged += (_, _) => ActualizarTotal();
        dialogo.Load += (_, _) =>
        {
            if (original is not null)
            {
                SeleccionarPorId<Vehiculo>(vehiculos, original.IdVehiculo);
                SeleccionarPorId<Mecanico>(mecanicos, original.IdMecanico);
                SeleccionarPorId<TipoServicio>(servicios, original.IdTipoServicio);
            }
            ActualizarTotal();
        };

        OrdenServicio? guardada = null;
        dialogo.Confirmar("Guardar orden", () =>
        {
            if (vehiculos.SelectedItem is not Vehiculo vehiculo
                || !clientes.TryGetValue(vehiculo.IdCliente, out var cliente)
                || mecanicos.SelectedItem is not Mecanico mecanico
                || servicios.SelectedItem is not TipoServicio servicio)
                throw new ArgumentException("Seleccioná un vehículo con cliente, un mecánico y el tipo de servicio.");
            var operaciones = new ServicioOrdenes(almacen);
            string observaciones = Validador.Texto(diagnostico.Text, "Diagnóstico");
            if (original is null)
                guardada = operaciones.AbrirOrden(vehiculo, cliente, servicio, observaciones, mecanico, detalle);
            else
                operaciones.EditarOrden(original, detalleOriginal, vehiculo, cliente, servicio, observaciones, mecanico, detalle);
        });
        if (dialogo.ShowDialog(this) != DialogResult.OK)
            return;

        tabla.Recargar();
        if (guardada is null)
            return;

        using var factura = DialogoCampos.Crear($"Orden #{guardada.Id} | Resumen de facturación", anchoCliente: 650);
        factura.Agregar("Detalle", new TextBox
        {
            ReadOnly = true, Multiline = true, Height = 300, ScrollBars = ScrollBars.Both,
            WordWrap = false, Text = guardada.GenerarFactura()
        });
        factura.Confirmar("Cerrar", () => { });
        factura.ShowDialog(this);
    }

    private static void SeleccionarPorId<T>(ComboBox lista, int id) where T : ServiAuto.Interfaces.IEntidad
    {
        lista.SelectedIndex = -1;
        for (int i = 0; i < lista.Items.Count; i++)
            if (lista.Items[i] is T item && item.Id == id)
            {
                lista.SelectedIndex = i;
                return;
            }
    }
}
