using ServiAuto.Entidades;
using ServiAuto.Negocio;
using ServiAuto.Utilidades;

namespace ServiAuto.Presentacion;

/// <summary>Menú y espacio de trabajo de la sesión activa.</summary>
internal sealed partial class FrmPrincipal : Form
{
    private readonly Panel contenido = new() { Dock = DockStyle.Fill };
    private readonly Almacen almacen;

    internal FrmPrincipal(Usuario sesion, Almacen almacen)
    {
        this.almacen = almacen;
        Text = "ServiAuto | Gestión de taller";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1120, 690);
        MinimumSize = new Size(850, 510);

        var menu = new MenuStrip();
        var operacion = new ToolStripMenuItem("Taller");
        var ayuda = new ToolStripMenuItem("Ayuda");
        menu.Items.AddRange([operacion, ayuda]);
        Controls.Add(contenido);
        Controls.Add(menu);
        MainMenuStrip = menu;

        if (sesion.Rol is Rol.Administrador or Rol.Asesor)
        {
            operacion.DropDownItems.Add("Clientes", null, (_, _) => Abrir(Clientes));
            operacion.DropDownItems.Add("Vehículos", null, (_, _) => Abrir(Vehiculos));
        }
        operacion.DropDownItems.Add("Órdenes de servicio", null, (_, _) => Abrir(() => Ordenes(sesion.Rol)));
        if (sesion.Rol is Rol.Administrador or Rol.Asesor)
        {
            operacion.DropDownItems.Add("Repuestos", null, (_, _) => Abrir(() => Repuestos(sesion.Rol)));
            operacion.DropDownItems.Add("Reporte de órdenes", null, (_, _) => Abrir(ReportesOrdenes));
            operacion.DropDownItems.Add("Reporte de existencias", null, (_, _) => Abrir(ReporteExistencias));
        }
        if (sesion.Rol == Rol.Administrador)
        {
            operacion.DropDownItems.Add("Mecánicos", null, (_, _) => Abrir(Mecanicos));
            operacion.DropDownItems.Add("Tipos de servicio", null, (_, _) => Abrir(Servicios));
        }
        operacion.DropDownItems.Add("Salir", null, (_, _) => Close());

        ayuda.DropDownItems.Add("Uso del sistema", null, (_, _) => MessageBox.Show(this,
            "Abrí un módulo desde Taller. Combiná los filtros para localizar registros. Seleccioná una fila antes de editar o eliminar.",
            "Ayuda de ServiAuto"));
        ayuda.DropDownItems.Add("Quiénes somos", null, (_, _) => MessageBox.Show(this,
            "Equipo de desarrollo de ServiAuto\nUniversidad Americana de Costa Rica", "Quiénes somos"));
        ayuda.DropDownItems.Add("Acerca de", null, (_, _) => MessageBox.Show(this,
            $"ServiAuto {typeof(FrmPrincipal).Assembly.GetName().Version}\nSistema de gestión de taller automotriz y repuestos.",
            "Acerca de ServiAuto"));
        contenido.Controls.Add(new Label
        {
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font(SystemFonts.MessageBoxFont!.FontFamily, 20),
            Text = $"ServiAuto\n{sesion.NombreUsuario} · {sesion.Rol}"
        });
    }

    private void Abrir(Func<Control> crear)
    {
        try
        {
            Control nuevo = crear();
            while (contenido.Controls.Count > 0)
                contenido.Controls[0].Dispose();
            contenido.Controls.Add(nuevo);
        }
        catch (Exception ex) when (ex is System.Data.Common.DbException or InvalidOperationException or ArgumentException)
        {
            MessageBox.Show(this, "No se pudo cargar el módulo. Revisá la conexión y los datos de SQL Server.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void Eliminar(string nombre, Action eliminar)
    {
        if (MessageBox.Show(this, $"¿Eliminar {nombre}?", "Confirmar eliminación",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            eliminar();
    }

    private Control Clientes()
    {
        var tabla = new TablaModulo<Cliente>(almacen.ObtenerClientes,
            ("ID", c => c.Id), ("Identificación", c => c.Identificacion), ("Nombre", c => c.Nombre),
            ("Tipo", c => c.TipoCliente), ("Teléfono", c => c.Telefono), ("Correo", c => c.Correo));
        tabla.Filtro("Nombre", c => c.Nombre);
        tabla.Filtro("Identificación", c => c.Identificacion);
        tabla.Boton("Nuevo", () => EditarCliente(tabla, null));
        tabla.Boton("Editar", () => EditarCliente(tabla, tabla.Seleccion));
        tabla.Boton("Eliminar", () =>
        {
            Cliente cliente = tabla.Seleccion;
            Eliminar(cliente.Nombre, () =>
            {
                almacen.EliminarCliente(cliente.Id);
                tabla.Recargar();
            });
        });
        tabla.Recargar();
        return tabla;
    }

    private void EditarCliente(TablaModulo<Cliente> tabla, Cliente? cliente)
    {
        using var dialogo = DialogoCampos.Crear(cliente is null ? "Nuevo cliente" : "Editar cliente");
        var identificacion = dialogo.Texto("Identificación", cliente?.Identificacion ?? "", cliente is not null);
        var nombre = dialogo.Texto("Nombre", cliente?.Nombre ?? "");
        var telefono = dialogo.Texto("Teléfono", cliente?.Telefono ?? "");
        var correo = dialogo.Texto("Correo", cliente?.Correo ?? "");
        ComboBox? tipo = cliente is null ? dialogo.Lista("Tipo", new[] { "Particular", "Empresa" }, "") : null;
        var direccion = dialogo.Texto("Dirección", cliente?.Direccion ?? "");
        var contacto = dialogo.Texto("Contacto de empresa", cliente?.ContactoEmpresa ?? "");

        dialogo.Confirmar("Guardar", () =>
        {
            var datos = new Cliente(Validador.Identificacion(identificacion.Text), Validador.Texto(nombre.Text, "Nombre"),
                Validador.Correo(correo.Text), Validador.Telefono(telefono.Text));
            if (cliente is null)
                almacen.InsertarCliente(datos, (string)tipo!.SelectedItem!, direccion.Text.Trim(), contacto.Text.Trim());
            else
            {
                datos.Id = cliente.Id;
                almacen.ActualizarCliente(datos, direccion.Text.Trim(), contacto.Text.Trim());
            }
        });
        if (dialogo.ShowDialog(this) == DialogResult.OK)
            tabla.Recargar();
    }

    private Control Vehiculos()
    {
        var clientes = almacen.ObtenerClientes().ToDictionary(c => c.Id, c => c.Nombre);
        var tabla = new TablaModulo<Vehiculo>(almacen.ObtenerVehiculos,
            ("Placa", v => v.Placa), ("Marca", v => v.Marca), ("Modelo", v => v.Modelo),
            ("Año", v => v.Anio), ("Color", v => v.Color),
            ("Cliente", v => clientes.GetValueOrDefault(v.IdCliente, $"#{v.IdCliente}")));
        tabla.Filtro("Placa", v => v.Placa);
        tabla.Filtro("Marca", v => v.Marca);
        tabla.Filtro("Modelo", v => v.Modelo);
        tabla.Boton("Nuevo", () => EditarVehiculo(tabla, null));
        tabla.Boton("Editar", () => EditarVehiculo(tabla, tabla.Seleccion));
        tabla.Boton("Eliminar", () =>
        {
            Vehiculo vehiculo = tabla.Seleccion;
            Eliminar(vehiculo.Placa, () =>
            {
                almacen.EliminarVehiculo(vehiculo.Id);
                tabla.Recargar();
            });
        });
        tabla.Recargar();
        return tabla;
    }

    private void EditarVehiculo(TablaModulo<Vehiculo> tabla, Vehiculo? vehiculo)
    {
        using var dialogo = DialogoCampos.Crear(vehiculo is null ? "Nuevo vehículo" : "Editar vehículo");
        var clientes = dialogo.Lista("Cliente", almacen.ObtenerClientes(), nameof(Cliente.Nombre));
        if (vehiculo is not null)
        {
            clientes.ValueMember = nameof(Cliente.Id);
            clientes.SelectedValue = vehiculo.IdCliente;
            clientes.Enabled = false;
        }
        var placa = dialogo.Texto("Placa", vehiculo?.Placa ?? "");
        var marca = dialogo.Texto("Marca", vehiculo?.Marca ?? "");
        var modelo = dialogo.Texto("Modelo", vehiculo?.Modelo ?? "");
        var fecha = new NumericUpDown { Minimum = 1886, Maximum = Math.Max(DateTime.Today.Year + 1, vehiculo?.Anio ?? 0) };
        fecha.Value = Math.Max(1886, vehiculo?.Anio ?? DateTime.Today.Year);
        dialogo.Agregar("Año", fecha);
        var color = dialogo.Texto("Color", vehiculo?.Color ?? "");

        dialogo.Confirmar("Guardar", () =>
        {
            int idCliente = vehiculo?.IdCliente ?? (clientes.SelectedItem as Cliente)?.Id
                ?? throw new ArgumentException("Seleccioná el cliente del vehículo.");
            var datos = new Vehiculo(Validador.Placa(placa.Text), Validador.Texto(marca.Text, "Marca"),
                Validador.Texto(modelo.Text, "Modelo"), (int)fecha.Value, 0, idCliente, color.Text.Trim());
            if (vehiculo is null)
                almacen.InsertarVehiculo(datos);
            else
            {
                datos.Id = vehiculo.Id;
                almacen.ActualizarVehiculo(datos);
            }
        });
        if (dialogo.ShowDialog(this) == DialogResult.OK)
            tabla.Recargar();
    }

    private Control Repuestos(Rol rol)
    {
        var tabla = new TablaModulo<Repuesto>(almacen.ObtenerRepuestos,
            ("Código", r => r.Codigo), ("Nombre", r => r.Nombre), ("Precio de venta (₡)", r => r.PrecioVenta),
            ("Existencias", r => r.Existencia));
        tabla.Filtro("Código", r => r.Codigo);
        tabla.Filtro("Nombre", r => r.Nombre);
        if (rol == Rol.Administrador)
        {
            tabla.Boton("Nuevo", () => EditarRepuesto(tabla, null));
            tabla.Boton("Editar", () => EditarRepuesto(tabla, tabla.Seleccion));
            tabla.Boton("Eliminar", () =>
            {
                Repuesto repuesto = tabla.Seleccion;
                Eliminar(repuesto.Nombre, () =>
                {
                    almacen.EliminarRepuesto(repuesto.Id);
                    tabla.Recargar();
                });
            });
        }
        tabla.Recargar();
        return tabla;
    }

    private void EditarRepuesto(TablaModulo<Repuesto> tabla, Repuesto? repuesto)
    {
        using var dialogo = DialogoCampos.Crear(repuesto is null ? "Nuevo repuesto" : "Editar repuesto");
        var codigo = dialogo.Texto("Código", repuesto?.Codigo ?? "");
        var nombre = dialogo.Texto("Nombre", repuesto?.Nombre ?? "");
        var precio = new NumericUpDown
        {
            DecimalPlaces = 2, Maximum = Math.Max(1_000_000_000m, repuesto?.PrecioVenta ?? 0),
            Value = Math.Max(0, repuesto?.PrecioVenta ?? 0)
        };
        dialogo.Agregar("Precio de venta (₡)", precio);
        var existencias = new NumericUpDown
        {
            Maximum = int.MaxValue, Value = Math.Max(0, repuesto?.Existencia ?? 0)
        };
        existencias.Enabled = repuesto is null;
        dialogo.Agregar("Existencias", existencias);

        dialogo.Confirmar("Guardar", () =>
        {
            var datos = new Repuesto(Validador.Texto(codigo.Text, "Código"), Validador.Texto(nombre.Text, "Nombre"),
                (int)existencias.Value, 0, 0, precio.Value);
            if (repuesto is null)
                almacen.InsertarRepuesto(datos);
            else
            {
                datos.Id = repuesto.Id;
                almacen.ActualizarFichaRepuesto(datos);
            }
        });
        if (dialogo.ShowDialog(this) == DialogResult.OK)
            tabla.Recargar();
    }

    private Control ReporteExistencias()
    {
        var limite = new NumericUpDown { Maximum = int.MaxValue, Value = 5, Width = 85 };
        var tabla = new TablaModulo<Repuesto>(() => almacen.ObtenerRepuestos()
            .Where(r => r.Existencia <= limite.Value).OrderBy(r => r.Existencia).ToList(),
            ("Código", r => r.Codigo), ("Repuesto", r => r.Nombre), ("Existencias", r => r.Existencia));
        tabla.Filtro("Código", r => r.Codigo);
        tabla.Filtro("Repuesto", r => r.Nombre);
        tabla.Boton("Exportar CSV", tabla.Exportar);
        var opciones = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8) };
        opciones.Controls.AddRange([new Label { Text = "Existencia máxima", AutoSize = true }, limite]);
        var contenedor = new Panel { Dock = DockStyle.Fill };
        contenedor.Controls.Add(tabla);
        contenedor.Controls.Add(opciones);
        limite.ValueChanged += (_, _) => tabla.Actualizar();
        tabla.Recargar();
        return contenedor;
    }

    private Control Mecanicos()
    {
        var tabla = new TablaModulo<Mecanico>(almacen.ObtenerMecanicos,
            ("Nombre", m => m.Nombre), ("Identificación", m => m.Identificacion),
            ("Teléfono", m => m.Telefono), ("Correo", m => m.Correo));
        tabla.Filtro("Nombre", m => m.Nombre);
        tabla.Recargar();
        return tabla;
    }

    private Control Servicios()
    {
        var tabla = new TablaModulo<TipoServicio>(almacen.ObtenerServicios,
            ("Servicio", s => s.Nombre), ("Mano de obra (₡)", s => s.TarifaManoObra));
        tabla.Filtro("Servicio", s => s.Nombre);
        tabla.Recargar();
        return tabla;
    }
}
