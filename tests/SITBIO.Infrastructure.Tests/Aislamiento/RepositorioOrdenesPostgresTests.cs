using Microsoft.EntityFrameworkCore;
using Npgsql;
using NSubstitute;
using Sitbio.Application.Comun;
using Sitbio.Application.Comun.Errores;
using Sitbio.Application.Ordenes;
using Sitbio.Application.Tiquetes;
using Sitbio.Domain.Inventario;
using Sitbio.Domain.Mantenimiento;
using Sitbio.Domain.Peticiones;
using Sitbio.Domain.Seguridad;
using Sitbio.Infrastructure.Mantenimiento;
using Sitbio.Infrastructure.Peticiones;
using Sitbio.Infrastructure.Persistencia;

namespace Sitbio.Infrastructure.Tests.Aislamiento;

/// <summary>
/// <see cref="RepositorioOrdenes"/> contra la base real (HU-004): la orden, su historial y el tiquete
/// «asignado» se guardan juntos; el técnico candidato se lee con rol y estado (RN-003) solo dentro de la
/// institución; un tiquete no recibe dos órdenes ni con asignaciones simultáneas.
/// </summary>
public class RepositorioOrdenesPostgresTests : IAsyncLifetime
{
    private const string Variable = FactIntegracionAttribute.VariablePostgres;

    private readonly string _cadena = Environment.GetEnvironmentVariable(Variable) ?? string.Empty;
    private readonly Guid _tenantA = Guid.NewGuid();
    private readonly Guid _tenantB = Guid.NewGuid();
    private readonly Guid _ingenieroA = Guid.NewGuid();
    private readonly Guid _tecnicoA = Guid.NewGuid();
    private readonly Guid _otroTecnicoA = Guid.NewGuid();
    private readonly Guid _tecnicoInactivoA = Guid.NewGuid();
    private readonly Guid _tecnicoB = Guid.NewGuid();
    private readonly Guid _clinicoA = Guid.NewGuid();
    private Guid _equipoA;

    private (SitbioDbContext Contexto, RepositorioOrdenes Ordenes, RepositorioTiquetes Tiquetes) Crear(Guid tenantId)
    {
        var contextoUsuario = Substitute.For<IContextoUsuario>();
        contextoUsuario.TenantId.Returns(tenantId);
        var options = new DbContextOptionsBuilder<SitbioDbContext>().UseNpgsql(_cadena).Options;
        var contexto = new SitbioDbContext(options, contextoUsuario);
        return (contexto, new RepositorioOrdenes(contexto), new RepositorioTiquetes(contexto, contextoUsuario));
    }

    public async Task InitializeAsync()
    {
        if (_cadena.Length == 0)
        {
            return;
        }

        _equipoA = await Preparar(_tenantA, [
            (_ingenieroA, CodigosRol.IngenieroBiomedico, true),
            (_tecnicoA, CodigosRol.TecnicoMantenimiento, true),
            (_otroTecnicoA, CodigosRol.TecnicoMantenimiento, true),
            (_tecnicoInactivoA, CodigosRol.TecnicoMantenimiento, false),
            (_clinicoA, CodigosRol.PersonalClinico, true),
        ]);
        await Preparar(_tenantB, [(_tecnicoB, CodigosRol.TecnicoMantenimiento, true)]);
    }

    private async Task<Guid> Preparar(Guid tenant, (Guid Id, string Rol, bool Activo)[] usuarios)
    {
        var (contexto, _, _) = Crear(tenant);
        await using (contexto)
        {
            var nit = $"T{Random.Shared.NextInt64(100_000_000, 999_999_999)}";
            var ubicacion = Guid.NewGuid();
            await contexto.Database.ExecuteSqlAsync(
                $"INSERT INTO sitbio.tenant (id_tenant, nombre, nit, plan, max_equipos) VALUES ({tenant}, {"Prueba órdenes"}, {nit}, {"Consultorio"}, {300})");
            await contexto.Database.ExecuteSqlAsync(
                $"INSERT INTO sitbio.ubicacion (id_ubicacion, tenant_id, nombre) VALUES ({ubicacion}, {tenant}, {"Urgencias"})");
            foreach (var (id, rol, activo) in usuarios)
            {
                await contexto.Database.ExecuteSqlAsync(
                    $"INSERT INTO sitbio.usuario (id_usuario, tenant_id, rol_id, nombres, apellidos, correo, contrasena_hash, estado_activo) SELECT {id}, {tenant}, id_rol, {"Carlos"}, {"Ruiz"}, {$"{id:N}@prueba-ordenes.co"}, {"hash"}, {activo} FROM sitbio.rol WHERE codigo = {rol}");
            }

            var tipo = new TipoEquipo(tenant, "Monitor");
            var equipo = new EquipoBiomedico(tenant, tipo.Id, ubicacion, "SN-OT1", "PL-OT1", "Mindray", "uMEC10", DateTimeOffset.UtcNow);
            contexto.AddRange(tipo, equipo);
            await contexto.SaveChangesAsync();
            return equipo.Id;
        }
    }

    public async Task DisposeAsync()
    {
        if (_cadena.Length == 0)
        {
            return;
        }

        var (contexto, _, _) = Crear(_tenantA);
        await using (contexto)
        {
            foreach (var tabla in new[] { "calibracion", "orden_trabajo", "historial_tiquete", "tiquete", "historial_estado_equipo", "equipo_biomedico", "tipo_equipo", "ubicacion", "usuario" })
            {
                await contexto.Database.ExecuteSqlRawAsync(
                    $"DELETE FROM sitbio.{tabla} WHERE tenant_id IN (@a, @b)",
                    new NpgsqlParameter("a", _tenantA),
                    new NpgsqlParameter("b", _tenantB));
            }

            await contexto.Database.ExecuteSqlAsync($"DELETE FROM sitbio.tenant WHERE id_tenant IN ({_tenantA}, {_tenantB})");
        }
    }

    private async Task<Guid> Reportar(string criticidad = Criticidades.Alta, Guid? reportante = null)
    {
        var (contexto, _, tiquetes) = Crear(_tenantA);
        await using (contexto)
        {
            var tiquete = new Tiquete(_tenantA, _equipoA, reportante ?? _ingenieroA, "No enciende", "Pantalla en negro", criticidad, DateTimeOffset.UtcNow);
            await tiquetes.RegistrarAsync(tiquete, tiquete.Recepcion(), null, CancellationToken.None);
            return tiquete.Id;
        }
    }

    /// <summary>
    /// Asigna como lo hace GestionOrdenes: si el tiquete ya no está «recibido» responde OT-001 antes de crear la
    /// orden; si no, guarda tiquete con seguimiento, orden e historial en un solo guardado.
    /// </summary>
    private async Task<Guid> Asignar(Guid tiqueteId, Guid tecnico, DateTimeOffset? ahora = null)
    {
        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var tiquete = (await ordenes.TiqueteAsync(tiqueteId, CancellationToken.None))!;
            if (tiquete.Estado != EstadosTiquete.Recibido)
            {
                throw new ErrorConflicto(GestionOrdenes.CodigoTiqueteAsignado, "El tiquete ya tiene una orden de trabajo.");
            }

            var (orden, cambio) = OrdenTrabajo.Correctiva(tiquete, tecnico, _ingenieroA, null, null, ahora ?? DateTimeOffset.UtcNow);
            await ordenes.RegistrarAsync(orden, cambio, CancellationToken.None);
            return orden.Id;
        }
    }

    [FactIntegracion(Variable)]
    public async Task Registrar_GuardaLaOrdenElHistorialYElTiqueteAsignadoJuntos()
    {
        var tiqueteId = await Reportar(Criticidades.Critica);

        var ordenId = await Asignar(tiqueteId, _tecnicoA);

        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var leida = (await ordenes.ObtenerAsync(ordenId, null, CancellationToken.None))!;
            Assert.Equal((EstadosOrden.Asignada, TiposMantenimiento.Correctivo, Criticidades.Critica), (leida.Orden.Estado, leida.Orden.TipoMantenimiento, leida.Orden.Prioridad));
            Assert.Equal(("PL-OT1", "Monitor", "Urgencias", "Carlos Ruiz"), (leida.PlacaInventario, leida.TipoEquipo, leida.Ubicacion, leida.Tecnico));
            Assert.Equal(("TQT-000001", "No enciende"), (leida.CodigoTiquete, leida.TipoFalla));
            Assert.Equal(("Pantalla en negro", "Carlos Ruiz"), (leida.DescripcionFalla, leida.Reportante));

            var tiquete = await contexto.Tiquetes.AsNoTracking().SingleAsync(t => t.Id == tiqueteId);
            Assert.Equal(EstadosTiquete.Asignado, tiquete.Estado);
            var cambios = await contexto.HistorialTiquetes.AsNoTracking().Where(h => h.TiqueteId == tiqueteId).Select(h => h.NuevoEstado).ToListAsync();
            Assert.Equal([EstadosTiquete.Asignado, EstadosTiquete.Recibido], cambios.Order(StringComparer.Ordinal));
        }
    }

    [FactIntegracion(Variable)]
    public async Task NovedadesAsignadas_SoloLasDelTecnicoDesdeLaFecha_YDeLaMasRecienteALaMasAntigua()
    {
        var tiqueteViejo = await Reportar();
        var tiqueteNuevo = await Reportar();
        var tiqueteFuera = await Reportar();
        var tiqueteOtroTecnico = await Reportar();
        var ahora = new DateTimeOffset(2026, 11, 13, 15, 0, 0, TimeSpan.Zero);
        var vieja = await Asignar(tiqueteViejo, _tecnicoA, ahora.AddDays(-10));
        var nueva = await Asignar(tiqueteNuevo, _tecnicoA, ahora.AddDays(-1));
        _ = await Asignar(tiqueteFuera, _tecnicoA, ahora.AddDays(-40));
        _ = await Asignar(tiqueteOtroTecnico, _otroTecnicoA, ahora.AddDays(-1));

        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var recientes = await ordenes.NovedadesAsignadasAsync(_tecnicoA, ahora.AddDays(-30), 50, CancellationToken.None);

            Assert.Equal([nueva, vieja], recientes.Select(n => n.Orden.Id));
            Assert.All(recientes, n => Assert.Equal(_tecnicoA, n.Orden.TecnicoId));
            Assert.Equal([nueva], (await ordenes.NovedadesAsignadasAsync(_tecnicoA, ahora.AddDays(-30), 1, CancellationToken.None)).Select(n => n.Orden.Id));
        }

        var (ajeno, ordenesB, _) = Crear(_tenantB);
        await using (ajeno)
        {
            Assert.Empty(await ordenesB.NovedadesAsignadasAsync(_tecnicoA, ahora.AddDays(-30), 50, CancellationToken.None));
        }
    }

    [FactIntegracion(Variable)]
    public async Task Guardar_IniciaLaOrdenEnlazaLaIntervencion_YElTiqueteQuedaEnEjecucion()
    {
        var tiqueteId = await Reportar();
        var ordenId = await Asignar(tiqueteId, _tecnicoA);
        var inicio = new DateTimeOffset(2026, 11, 13, 15, 0, 0, TimeSpan.Zero);

        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var orden = (await ordenes.OrdenAsync(ordenId, CancellationToken.None))!;
            var tiquete = (await ordenes.TiqueteAsync(tiqueteId, CancellationToken.None))!;
            Assert.True(orden.Iniciar(inicio));
            orden.EnlazarIntervencion("65f1a2b3c4d5e6f7a8b9c0d1");
            await ordenes.GuardarAsync(tiquete.IniciarEjecucion(_tecnicoA, "Inició", inicio), CancellationToken.None);
            var tipo = await contexto.Equipos.AsNoTracking().Where(e => e.Id == _equipoA).Select(e => e.TipoEquipoId).SingleAsync();
            Assert.Equal(tipo, await ordenes.TipoEquipoAsync(_equipoA, CancellationToken.None));
            Assert.Null(await ordenes.TipoEquipoAsync(Guid.NewGuid(), CancellationToken.None));
        }

        var (lectura, _, _) = Crear(_tenantA);
        await using (lectura)
        {
            var guardada = await lectura.Ordenes.AsNoTracking().SingleAsync(o => o.Id == ordenId);
            Assert.Equal((EstadosOrden.EnEjecucion, (DateTimeOffset?)inicio, "65f1a2b3c4d5e6f7a8b9c0d1"), (guardada.Estado, guardada.FechaInicio, guardada.IntervencionId));
            Assert.Equal(EstadosTiquete.EnEjecucion, (await lectura.Tiquetes.AsNoTracking().SingleAsync(t => t.Id == tiqueteId)).Estado);
            Assert.Contains(EstadosTiquete.EnEjecucion, await lectura.HistorialTiquetes.AsNoTracking().Where(h => h.TiqueteId == tiqueteId).Select(h => h.NuevoEstado).ToListAsync());
        }

        // Otra institución no la ve (RN-008).
        var (ajeno, ordenesB, _) = Crear(_tenantB);
        await using (ajeno)
        {
            Assert.Null(await ordenesB.OrdenAsync(ordenId, CancellationToken.None));
        }
    }

    [FactIntegracion(Variable)]
    public async Task Equipo_TraeTipoUbicacionYElVencimientoDeLaUltimaCalibracion_SoloDeLaInstitucion()
    {
        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var sinCalibracion = (await ordenes.EquipoAsync(_equipoA, CancellationToken.None))!;
            Assert.Equal(("PL-OT1", "Monitor", "Urgencias", (DateOnly?)null),
                (sinCalibracion.Equipo.PlacaInventario, sinCalibracion.TipoEquipo, sinCalibracion.Ubicacion, sinCalibracion.VenceCalibracion));

            foreach (var (fecha, vence) in new[] { (new DateOnly(2025, 1, 10), new DateOnly(2026, 1, 10)), (new DateOnly(2026, 1, 10), new DateOnly(2027, 1, 10)) })
            {
                await contexto.Database.ExecuteSqlAsync(
                    $"INSERT INTO sitbio.calibracion (tenant_id, equipo_id, registrado_por_id, fecha_calibracion, patron_referencia, fecha_vencimiento) VALUES ({_tenantA}, {_equipoA}, {_ingenieroA}, {fecha}, {"Analizador Fluke"}, {vence})");
            }
        }

        var (lectura, ordenesA, _) = Crear(_tenantA);
        await using (lectura)
        {
            Assert.Equal(new DateOnly(2027, 1, 10), (await ordenesA.EquipoAsync(_equipoA, CancellationToken.None))!.VenceCalibracion);
            Assert.Null(await ordenesA.EquipoAsync(Guid.NewGuid(), CancellationToken.None));
        }

        var (ajeno, ordenesB, _) = Crear(_tenantB);
        await using (ajeno)
        {
            Assert.Null(await ordenesB.EquipoAsync(_equipoA, CancellationToken.None));
        }
    }

    [FactIntegracion(Variable)]
    public async Task GuardarAprobacion_LaOrdenAprobadaElTiqueteCerradoYElEstadoDelEquipoQuedanJuntos()
    {
        var tiqueteId = await Reportar(Criticidades.Critica);
        var ordenId = await Asignar(tiqueteId, _tecnicoA);
        var ahora = new DateTimeOffset(2026, 11, 13, 15, 0, 0, TimeSpan.Zero);

        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var orden = (await ordenes.OrdenAsync(ordenId, CancellationToken.None))!;
            var tiquete = (await ordenes.TiqueteAsync(tiqueteId, CancellationToken.None))!;
            orden.Iniciar(ahora);
            orden.EnlazarIntervencion("65f1a2b3c4d5e6f7a8b9c0d1");
            await ordenes.GuardarAsync(tiquete.IniciarEjecucion(_tecnicoA, "Inició", ahora), CancellationToken.None);
            orden.Cerrar(ahora.AddHours(1));
            await ordenes.GuardarAsync(null, CancellationToken.None);

            var equipo = (await ordenes.EquipoAsync(_equipoA, CancellationToken.None))!.Equipo;
            orden.Aprobar(_ingenieroA, "Laura Gómez", ahora.AddHours(2));
            var cambioTiquete = tiquete.Cerrar(_ingenieroA, "Orden aprobada", ahora.AddHours(2));
            var cambioEquipo = equipo.CambiarEstado(EstadosEquipo.EnMantenimiento, "Orden aprobada: sale «En mantenimiento».", _ingenieroA, ahora.AddHours(2));
            await ordenes.GuardarAprobacionAsync(cambioTiquete, cambioEquipo, CancellationToken.None);
        }

        var (lectura, _, _) = Crear(_tenantA);
        await using (lectura)
        {
            var orden = await lectura.Ordenes.AsNoTracking().SingleAsync(o => o.Id == ordenId);
            Assert.Equal((EstadosOrden.Aprobada, (Guid?)_ingenieroA, "Laura Gómez"), (orden.Estado, orden.AprobadoPorId, orden.FirmaAprobacion));
            Assert.Equal(((DateTimeOffset?)ahora.AddHours(1), (DateTimeOffset?)ahora.AddHours(2)), (orden.FechaCierre, orden.FechaAprobacion));

            var tiquete = await lectura.Tiquetes.AsNoTracking().SingleAsync(t => t.Id == tiqueteId);
            Assert.Equal((EstadosTiquete.Cerrado, (DateTimeOffset?)ahora.AddHours(2)), (tiquete.Estado, tiquete.FechaCierre));
            Assert.Contains(EstadosTiquete.Cerrado, await lectura.HistorialTiquetes.AsNoTracking().Where(h => h.TiqueteId == tiqueteId).Select(h => h.NuevoEstado).ToListAsync());

            Assert.Equal(EstadosEquipo.EnMantenimiento, (await lectura.Equipos.AsNoTracking().SingleAsync(e => e.Id == _equipoA)).EstadoEquipoId);
            Assert.Contains(
                await lectura.HistorialEstados.AsNoTracking().Where(h => h.EquipoId == _equipoA).Select(h => h.NuevoEstadoId).ToListAsync(),
                id => id == EstadosEquipo.EnMantenimiento);
        }
    }

    [FactIntegracion(Variable)]
    public async Task Tecnico_TraeRolYEstadoSoloDentroDeLaInstitucion()
    {
        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            Assert.Equal(new TecnicoCandidato(_tecnicoA, CodigosRol.TecnicoMantenimiento, true), await ordenes.TecnicoAsync(_tecnicoA, CancellationToken.None));
            Assert.Equal(new TecnicoCandidato(_tecnicoInactivoA, CodigosRol.TecnicoMantenimiento, false), await ordenes.TecnicoAsync(_tecnicoInactivoA, CancellationToken.None));
            Assert.Equal(CodigosRol.IngenieroBiomedico, (await ordenes.TecnicoAsync(_ingenieroA, CancellationToken.None))!.CodigoRol);
            Assert.Null(await ordenes.TecnicoAsync(_tecnicoB, CancellationToken.None));
        }
    }

    [FactIntegracion(Variable)]
    public async Task Tecnicos_SoloActivosConSuCargaDelMenosAlMasOcupado()
    {
        await Asignar(await Reportar(), _tecnicoA);
        await Asignar(await Reportar(), _tecnicoA);
        await Asignar(await Reportar(), _otroTecnicoA);

        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var tecnicos = await ordenes.TecnicosAsync(CancellationToken.None);

            // Sin el inactivo (RN-003), sin el Ingeniero y sin el técnico de otra institución.
            Assert.Equal([(_otroTecnicoA, 1), (_tecnicoA, 2)], tecnicos.Select(t => (t.Id, t.OrdenesAbiertas)));
            Assert.All(tecnicos, t => Assert.Equal("Carlos Ruiz", t.Nombre));
        }
    }

    [FactIntegracion(Variable)]
    public async Task Listar_PorEquipo_DeLaMasRecienteALaMasAntigua()
    {
        var ahora = DateTimeOffset.UtcNow;
        var antigua = await Asignar(await Reportar(Criticidades.Critica), _tecnicoA, ahora.AddDays(-3));
        var reciente = await Asignar(await Reportar(Criticidades.Baja), _otroTecnicoA, ahora);

        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var (delEquipo, total) = await ordenes.ListarAsync(new FiltroOrdenes(null, EquipoId: _equipoA), null, CancellationToken.None);
            Assert.Equal([reciente, antigua], delEquipo.Select(o => o.Orden.Id));
            Assert.Equal(2, total);

            Assert.Equal(0, (await ordenes.ListarAsync(new FiltroOrdenes(null, EquipoId: Guid.NewGuid()), null, CancellationToken.None)).Total);
        }
    }

    [FactIntegracion(Variable)]
    public async Task Listar_FiltraPorTecnicoYOrdenaPorPrioridad()
    {
        var baja = await Asignar(await Reportar(Criticidades.Baja), _tecnicoA);
        var critica = await Asignar(await Reportar(Criticidades.Critica), _tecnicoA);
        var deOtro = await Asignar(await Reportar(Criticidades.Alta), _otroTecnicoA);

        var (contexto, ordenes, _) = Crear(_tenantA);
        await using (contexto)
        {
            var (suyas, totalSuyas) = await ordenes.ListarAsync(new FiltroOrdenes(null), _tecnicoA, CancellationToken.None);
            Assert.Equal([critica, baja], suyas.Select(o => o.Orden.Id));
            Assert.Equal(2, totalSuyas);

            var (todas, total) = await ordenes.ListarAsync(new FiltroOrdenes(EstadosOrden.Asignada), null, CancellationToken.None);
            Assert.Equal([critica, deOtro, baja], todas.Select(o => o.Orden.Id));
            Assert.Equal(3, total);

            Assert.Null(await ordenes.ObtenerAsync(deOtro, _tecnicoA, CancellationToken.None));
            Assert.Empty((await ordenes.ListarAsync(new FiltroOrdenes(EstadosOrden.Cerrada), null, CancellationToken.None)).Items);
        }

        var (otraInstitucion, ordenesB, _) = Crear(_tenantB);
        await using (otraInstitucion)
        {
            Assert.Equal(0, (await ordenesB.ListarAsync(new FiltroOrdenes(null), null, CancellationToken.None)).Total);
        }
    }

    [FactIntegracion(Variable)]
    public async Task Registrar_AsignacionesSimultaneasDelMismoTiquete_SoloUnaGana()
    {
        var tiqueteId = await Reportar();

        var resultados = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            try
            {
                await Asignar(tiqueteId, _tecnicoA);
                return null;
            }
            catch (ErrorConflicto error)
            {
                return error.Codigo;
            }
        }));

        Assert.Single(resultados, r => r is null);
        Assert.All(resultados.Where(r => r is not null), codigo => Assert.Equal(GestionOrdenes.CodigoTiqueteAsignado, codigo));
        var (contexto, _, _) = Crear(_tenantA);
        await using (contexto)
        {
            Assert.Equal(1, await contexto.Ordenes.CountAsync(o => o.TiqueteId == tiqueteId));
        }
    }

    // ---------- J-09: notificaciones propias y aislamiento (HU-017) ----------

    [FactIntegracion(Variable)]
    public async Task J09_MisCambios_SoloLosDeTiquetesPropiosHechosPorOtros_YDentroDeLaInstitucion()
    {
        var antes = DateTimeOffset.UtcNow.AddMinutes(-1);
        await Asignar(await Reportar(reportante: _clinicoA), _tecnicoA);
        await Asignar(await Reportar(), _otroTecnicoA); // del ingeniero, asignado por él mismo

        var (contexto, _, tiquetes) = Crear(_tenantA);
        await using (contexto)
        {
            var mios = await tiquetes.CambiosDeReportanteAsync(_clinicoA, antes, 50, CancellationToken.None);
            var cambio = Assert.Single(mios);
            Assert.Equal(
                ("PL-OT1", "Monitor", EstadosTiquete.Recibido, EstadosTiquete.Asignado, "Carlos Ruiz"),
                (cambio.PlacaInventario, cambio.TipoEquipo, cambio.EstadoAnterior, cambio.NuevoEstado, cambio.Usuario));

            // La recepción y la asignación las hizo el mismo ingeniero: no son avisos para él.
            Assert.Empty(await tiquetes.CambiosDeReportanteAsync(_ingenieroA, antes, 50, CancellationToken.None));
            Assert.Empty(await tiquetes.CambiosDeReportanteAsync(_clinicoA, DateTimeOffset.UtcNow.AddMinutes(1), 50, CancellationToken.None));

            // J-08: el tiquete trae el técnico y el estado de la orden que lo atiende.
            var leido = (await tiquetes.ObtenerAsync(cambio.Codigo, _clinicoA, CancellationToken.None))!;
            Assert.Equal(("Carlos Ruiz", EstadosOrden.Asignada), (leido.Tecnico, leido.EstadoOrden));
        }

        var (otroContexto, _, otraInstitucion) = Crear(_tenantB);
        await using (otroContexto)
        {
            Assert.Empty(await otraInstitucion.CambiosDeReportanteAsync(_clinicoA, antes, 50, CancellationToken.None));
        }
    }

    [FactIntegracion(Variable)]
    public async Task J09_TiqueteSinOrden_NoTieneTecnicoNiOrden()
    {
        await Reportar(reportante: _clinicoA);

        var (contexto, _, tiquetes) = Crear(_tenantA);
        await using (contexto)
        {
            var (lista, _) = await tiquetes.ListarAsync(new FiltroTiquetes(null, null), _clinicoA, CancellationToken.None);
            var leido = Assert.Single(lista);
            Assert.Equal((null, null), (leido.Tecnico, leido.EstadoOrden));
        }
    }
}
