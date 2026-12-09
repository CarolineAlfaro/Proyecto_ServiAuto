using ServiAuto.Entidades;
using ServiAuto.Negocio;

namespace ServiAuto.Presentacion;

/// <summary>Valida las credenciales y entrega la sesión al iniciar la aplicación.</summary>
internal sealed class FrmLogin : DialogoCampos
{
    internal Usuario? Sesion { get; private set; }
    internal Almacen? Almacen { get; private set; }

    internal FrmLogin(Func<Almacen> crearAlmacen)
        : base("ServiAuto | Inicio de sesión", anchoCliente: 460, altoCliente: 145)
    {
        StartPosition = FormStartPosition.CenterScreen;
        var usuario = Texto("Usuario");
        var clave = Texto("Contraseña");
        clave.UseSystemPasswordChar = true;

        Confirmar("Ingresar", () =>
        {
            if (string.IsNullOrWhiteSpace(usuario.Text) || string.IsNullOrWhiteSpace(clave.Text))
                throw new ArgumentException("Digitá el usuario y la contraseña.");

            try
            {
                Almacen ??= crearAlmacen();
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or FormatException)
            {
                throw new InvalidOperationException("Revisá el archivo appsettings.json y la conexión a SQL Server.", ex);
            }

            var sesion = Autenticacion.ValidarDesdeBD(Almacen, usuario.Text, clave.Text);
            if (sesion is null || !Enum.IsDefined(sesion.Rol))
            {
                clave.Clear();
                clave.Focus();
                throw new ArgumentException("Las credenciales son incorrectas o el usuario no tiene un rol válido.");
            }

            Sesion = sesion;
        });
    }
}
