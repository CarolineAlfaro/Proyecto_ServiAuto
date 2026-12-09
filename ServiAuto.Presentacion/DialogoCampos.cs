namespace ServiAuto.Presentacion;

/// <summary>Diálogo para capturar y validar datos antes de guardar.</summary>
internal class DialogoCampos : Form
{
    private readonly TableLayoutPanel campos = new()
    {
        AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2, Padding = new Padding(16)
    };
    private readonly bool ajustarAltura;

    protected DialogoCampos(string titulo, int anchoCliente = 540, int? altoCliente = null)
    {
        SuspendLayout();
        Text = titulo;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        AutoSize = false;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ClientSize = new Size(anchoCliente, altoCliente ?? 145);
        ajustarAltura = !altoCliente.HasValue;
        campos.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        campos.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        if (ajustarAltura)
        {
            var areaCampos = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            areaCampos.Controls.Add(campos);
            Controls.Add(areaCampos);
        }
        else
        {
            Controls.Add(campos);
        }
        ResumeLayout(false);
    }

    protected override void OnLoad(EventArgs e)
    {
        if (ajustarAltura)
        {
            Size marco = SizeFromClientSize(Size.Empty);
            Size pantalla = Screen.FromControl(this).WorkingArea.Size;
            int ancho = Math.Min(ClientSize.Width, pantalla.Width - marco.Width);
            int alto = campos.GetPreferredSize(new Size(ancho, 0)).Height;
            ClientSize = new Size(ancho, Math.Min(alto, pantalla.Height - marco.Height));
            CenterToParent();
        }
        base.OnLoad(e);
    }

    internal void Agregar(string etiqueta, Control control)
    {
        int fila = campos.RowCount++;
        campos.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        campos.Controls.Add(new Label { Text = etiqueta, AutoSize = true, Anchor = AnchorStyles.Left }, 0, fila);
        control.Dock = DockStyle.Fill;
        campos.Controls.Add(control, 1, fila);
    }

    internal TextBox Texto(string etiqueta, string valor = "", bool soloLectura = false)
    {
        var control = new TextBox { Text = valor, ReadOnly = soloLectura };
        Agregar(etiqueta, control);
        return control;
    }

    internal ComboBox Lista(string etiqueta, object datos, string propiedad)
    {
        var control = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = propiedad,
            DataSource = datos
        };
        Agregar(etiqueta, control);
        return control;
    }

    internal void Confirmar(string etiqueta, Action guardar)
    {
        var aceptar = new Button { Text = etiqueta, AutoSize = true };
        var cancelar = new Button { Text = "Cancelar", AutoSize = true, DialogResult = DialogResult.Cancel };
        var botones = new FlowLayoutPanel { AutoSize = true };
        botones.Controls.AddRange([aceptar, cancelar]);
        Agregar("", botones);
        AcceptButton = aceptar;
        CancelButton = cancelar;
        aceptar.Click += (_, _) =>
        {
            try
            {
                guardar();
                DialogResult = DialogResult.OK;
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (System.Data.Common.DbException)
            {
                MessageBox.Show(this, "SQL Server no pudo completar la operación. Revisá la conexión y los datos ingresados.",
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };
    }

    internal static DialogoCampos Crear(string titulo, int anchoCliente = 540) => new(titulo, anchoCliente);
}
