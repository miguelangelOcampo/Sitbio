using System.Text;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Sitbio.Desktop.Services;
using Sitbio.Desktop.ViewModels;

namespace Sitbio.Desktop.Tests.ViewModels;

/// <summary>
/// Campana del Técnico de Mantenimiento (AC-03): avisa cuando se le asigna una orden de trabajo, cuenta solo
/// las posteriores a la última revisión de ese usuario y «Ver orden» lleva a UI-012. No consulta los cambios
/// de tiquetes, que son de quien reporta la falla.
/// </summary>
public class CentroAlertasMisOrdenesTests
{
    private static readonly EquiposPrueba.Reloj Reloj = new();
    private static readonly DateTimeOffset Ahora = Reloj.GetUtcNow();

    private readonly IServicioMantenimiento _mantenimiento = Substitute.For<IServicioMantenimiento>();
    private readonly IServicioTiquetes _tiquetes = Substitute.For<IServicioTiquetes>();
    private readonly IServicioOrdenes _ordenes = Substitute.For<IServicioOrdenes>();
    private readonly PreferenciasEnMemoria _preferencias = new();
    private readonly Guid _tecnico = Guid.NewGuid();

    private static string B64(string texto) => Convert.ToBase64String(Encoding.UTF8.GetBytes(texto)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static SesionActual Sesion(string rol, Guid usuario)
    {
        var sesion = new SesionActual();
        sesion.Iniciar(new SesionUsuario($"{B64("{}")}.{B64($$"""{"sub":"{{usuario}}"}""")}.firma", Ahora.AddMinutes(30), rol, false, "Carlos", "Ruiz"));
        return sesion;
    }

    private Orden Orden(string codigo, TimeSpan hace, string tipo = "correctivo") =>
        new(Guid.NewGuid(), Guid.NewGuid(), codigo, _tecnico, "Carlos Ruiz", tipo, "alta", EstadosOrden.Asignada,
            null, Guid.NewGuid(), "PL-001", "Monitor", "Urgencias", "No enciende", Ahora - hace, null, false, null, null, null, null, Ahora - hace);

    private CentroAlertasViewModel Centro(string rol, Guid? usuario = null, params Orden[] ordenes)
    {
        _mantenimiento.AlertasAsync(Arg.Any<CancellationToken>()).Returns(new ResumenAlertas(15, [], 0));
        _tiquetes.MisCambiosAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns([]);
        _ordenes.MisNovedadesAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>()).Returns(ordenes);
        return new CentroAlertasViewModel(_mantenimiento, _tiquetes, Sesion(rol, usuario ?? _tecnico), _preferencias, Reloj, _ordenes);
    }

    [Fact]
    public async Task Tecnico_VeLaOrdenAsignadaEnLaCampana()
    {
        var vm = Centro("AC-03", null, Orden("TQT-000003", TimeSpan.FromMinutes(5)));

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.Equal(("Centro de alertas", true, true, false), (vm.Titulo, vm.VeVencimientos, vm.VeMisOrdenes, vm.VeMisTiquetes));
        Assert.Equal(["Orden del tiquete TQT-000003"], vm.Novedades.Select(n => n.Titulo));
        Assert.Equal(("Se te asignó una orden correctiva.", "PL-001 · Monitor", "Prioridad alta · Hace 5 min"),
            (vm.Novedades[0].Texto, vm.Novedades[0].Equipo, vm.Novedades[0].Detalle));
        Assert.Equal((1, 1, true, true), (vm.NovedadesSinLeer, vm.Pendientes, vm.HayNovedades, vm.HayNovedadesSinLeer));
        Assert.Equal("1 orden nueva", vm.TextoPendientes);
        await _tiquetes.DidNotReceiveWithAnyArgs().MisCambiosAsync(default, default);
    }

    [Fact]
    public async Task SoloCuentaLoPosteriorALaUltimaRevisionDelUsuario()
    {
        _preferencias.Guardar(new Preferencias().ConRevisionOrdenes(_tecnico, Ahora.AddHours(-1)));
        var vm = Centro("AC-03", null,
            Orden("TQT-000003", TimeSpan.FromMinutes(5)),
            Orden("TQT-000002", TimeSpan.FromHours(2)));

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.Equal([true, false], vm.Novedades.Select(n => n.Nuevo));
        Assert.Equal(1, vm.NovedadesSinLeer);
    }

    [Fact]
    public async Task LaRevisionDeOtroUsuarioDeLaEstacion_NoMarcaComoVistoLoMio()
    {
        _preferencias.Guardar(new Preferencias().ConRevisionOrdenes(Guid.NewGuid(), Ahora));
        var vm = Centro("AC-03", null, Orden("TQT-000003", TimeSpan.FromMinutes(5)));

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.Equal(1, vm.NovedadesSinLeer);
    }

    [Fact]
    public async Task AbrirElPanel_GuardaComoVistaLaAsignacionMasReciente_YQuitaElNumero()
    {
        var vm = Centro("AC-03", null,
            Orden("TQT-000003", TimeSpan.FromMinutes(5)),
            Orden("TQT-000002", TimeSpan.FromHours(2)));
        await vm.CargarCommand.ExecuteAsync(null);
        Assert.Equal(2, vm.NovedadesSinLeer);

        vm.AlternarCommand.Execute(null);
        await vm.CargarCommand.ExecutionTask!;

        Assert.Equal(0, vm.NovedadesSinLeer);
        Assert.Equal(Ahora.AddMinutes(-5), _preferencias.Leer().RevisionOrdenesDe(_tecnico));

        var otra = Centro("AC-03", null, Orden("TQT-000003", TimeSpan.FromMinutes(5)));
        await otra.CargarCommand.ExecuteAsync(null);
        Assert.Equal(0, otra.NovedadesSinLeer);
    }

    [Fact]
    public async Task VerOrden_AbreUi012ConElIdYCierraElPanel()
    {
        var vm = Centro("AC-03", null, Orden("TQT-000003", TimeSpan.FromMinutes(5)));
        await vm.CargarCommand.ExecuteAsync(null);
        vm.AlternarCommand.Execute(null);
        SolicitudNavegacion? pedida = null;
        vm.NavegacionSolicitada += (_, s) => pedida = s;

        vm.AbrirNovedadCommand.Execute(vm.Novedades[0]);

        Assert.Equal(new SolicitudNavegacion(OrdenesViewModel.IdPantalla, vm.Novedades[0].Orden.Id.ToString()), pedida);
        Assert.False(vm.Abierto);
    }

    [Fact]
    public async Task SiLaConsultaFalla_LoAvisaSinNumero()
    {
        var vm = Centro("AC-03");
        _ordenes.MisNovedadesAsync(Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ErrorApi(null, Mensajes.Msg011, new Dictionary<string, string>(), true));

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.Equal(("Sin conexión", "MSG-011"), (vm.AvisoNovedades!.Titulo, vm.AvisoNovedades.Codigo));
        Assert.Equal((0, false), (vm.Pendientes, vm.SinNovedades));
    }

    [Fact]
    public async Task SinOrdenesNuevas_LoDice()
    {
        var vm = Centro("AC-03");

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.True(vm.SinNovedades);
        Assert.Equal(0, vm.Pendientes);
    }

    [Fact]
    public async Task OtrosRoles_NoConsultaNovedadesDeOrdenes()
    {
        var vm = Centro("AC-04", null, Orden("TQT-000003", TimeSpan.FromMinutes(5)));

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.False(vm.VeMisOrdenes);
        await _ordenes.DidNotReceiveWithAnyArgs().MisNovedadesAsync(default, default);
    }

    private sealed class PreferenciasEnMemoria : IServicioPreferencias
    {
        private Preferencias _actuales = new();

        public Preferencias Leer() => _actuales;

        public void Guardar(Preferencias preferencias) => _actuales = preferencias;
    }
}
