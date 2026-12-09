using System.Text;

namespace ServiAuto.Presentacion;

/// <summary>Presenta registros con filtros combinables y acciones sobre la selección.</summary>
internal sealed class TablaModulo<T> : UserControl where T : class
{
    private readonly DataGridView tabla = new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, MultiSelect = false,
        AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = Color.White, BorderStyle = BorderStyle.None
    };
    private readonly FlowLayoutPanel barra = new()
    {
        Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(8), BackColor = Color.WhiteSmoke
    };
    private readonly List<(TextBox Campo, Func<T, string> Valor)> filtros = [];
    private readonly (string Nombre, Func<T, object?> Valor)[] columnas;
    private readonly Func<List<T>> cargar;
    private List<T> registros = [];

    internal TablaModulo(Func<List<T>> cargar, params (string Nombre, Func<T, object?> Valor)[] columnas)
    {
        this.cargar = cargar;
        this.columnas = columnas;
        Dock = DockStyle.Fill;
        Controls.Add(tabla);
        Controls.Add(barra);
        foreach (var columna in columnas)
            tabla.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = columna.Nombre });
        Boton("Actualizar lista", Recargar);
    }

    internal T Seleccion => tabla.CurrentRow?.Tag as T
        ?? throw new InvalidOperationException("Seleccioná un registro de la lista.");

    internal void Filtro(string nombre, Func<T, string> valor)
    {
        var campo = new TextBox { PlaceholderText = nombre, Width = 125 };
        filtros.Add((campo, valor));
        barra.Controls.Add(campo);
        campo.TextChanged += (_, _) => Mostrar();
    }

    internal void Boton(string texto, Action accion)
    {
        var boton = new Button { Text = texto, AutoSize = true };
        barra.Controls.Add(boton);
        boton.Click += (_, _) => Ejecutar(accion);
    }

    internal void Actualizar() => Ejecutar(Recargar);

    internal void Recargar()
    {
        registros.Clear();
        tabla.Rows.Clear();
        registros = cargar();
        Mostrar();
    }

    private void Mostrar()
    {
        tabla.Rows.Clear();
        foreach (var registro in registros)
        {
            if (!filtros.All(f => f.Valor(registro).Contains(f.Campo.Text.Trim(), StringComparison.OrdinalIgnoreCase)))
                continue;

            int fila = tabla.Rows.Add(columnas.Select(c => c.Valor(registro) ?? string.Empty).ToArray());
            tabla.Rows[fila].Tag = registro;
        }
    }

    internal void Exportar()
    {
        using var ventana = new SaveFileDialog { Filter = "Archivo CSV (*.csv)|*.csv", AddExtension = true };
        if (ventana.ShowDialog(this) != DialogResult.OK)
            return;

        using var archivo = new StreamWriter(ventana.FileName, false, new UTF8Encoding(true));
        archivo.WriteLine(string.Join(",", columnas.Select(c => CeldaCsv(c.Nombre))));
        foreach (DataGridViewRow fila in tabla.Rows)
            archivo.WriteLine(string.Join(",", fila.Cells.Cast<DataGridViewCell>().Select(c => CeldaCsv(c.Value))));
    }

    private static string CeldaCsv(object? valor)
    {
        string texto = Convert.ToString(valor, System.Globalization.CultureInfo.InvariantCulture) ?? "";
        if (valor is string && texto.TrimStart(' ').FirstOrDefault() is ('=' or '+' or '-' or '@' or '\t' or '\r' or '\n'))
            texto = "'" + texto;
        return "\"" + texto.Replace("\"", "\"\"") + "\"";
    }

    private void Ejecutar(Action accion)
    {
        try
        {
            accion();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, ex.Message, "ServiAuto", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (System.Data.Common.DbException)
        {
            MessageBox.Show(this, "No se pudo completar la operación en SQL Server.", "ServiAuto",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
