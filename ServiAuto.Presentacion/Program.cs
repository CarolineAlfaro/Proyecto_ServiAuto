using ServiAuto.Negocio;

namespace ServiAuto.Presentacion;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        using var login = new FrmLogin(() => new Almacen());
        if (login.ShowDialog() == DialogResult.OK && login.Sesion is { } sesion)
            Application.Run(new FrmPrincipal(sesion, login.Almacen!));
    }
}
