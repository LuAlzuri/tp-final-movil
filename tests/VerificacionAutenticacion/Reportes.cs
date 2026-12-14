using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using turnero_peluqueria.Data;
using turnero_peluqueria.DTOs;
using turnero_peluqueria.Entities;

namespace turnero_peluqueria.Verificaciones;

internal static partial class VerificacionAutenticacion
{
    private static async Task VerificarDetalleReportesSqlAsync(AppDbContext db)
    {
        var referencia = await db.Turnos.AsNoTracking().FirstAsync();
        var vet = await db.Veterinarios.AsNoTracking().FirstAsync();
        var prestaciones = new[] { new Servicio { Descripcion = "Baño de informe SQL" }, new Servicio { Descripcion = "Corte de informe SQL" } };
        db.Servicios.AddRange(prestaciones);
        await db.SaveChangesAsync();
        var ids = prestaciones.Select(s => s.Id).ToArray();
        var fecha = new DateOnly(2026, 2, 9);
        var cupo = new CupoDiario { FechaCupo = fecha.AddDays(-1), NroCupoDis = 4 };
        Turno Crear(bool completo)
        {
            var turno = new Turno { PerroId = referencia.PerroId, VeterinarioId = vet.Id,
                EstadoId = Estado.Completado, FechaSolicitud = new DateTime(2026, 2, 8, 12, 0, 0, DateTimeKind.Utc),
                FechaEstado = new DateTime(2026, 2, 10, 2, 59, 59, DateTimeKind.Utc) };
            db.CuposTurnos.Add(new CupoTurno { Turno = turno, CupoDiario = cupo });
            db.ServiciosPorTurno.AddRange(ids.Select((id, i) => new ServicioPorTurno
                { Turno = turno, ServicioId = id, Completado = completo || i == 0 }));
            return turno;
        }
        var completo = Crear(true);
        var parcial = Crear(false);
        await db.SaveChangesAsync();
        db.AuditoriaAcciones.Add(new AuditoriaAccion { Entidad = nameof(Turno), EntidadId = completo.Id.ToString(),
            Accion = "Completar", UsuarioId = vet.UserId });
        await db.SaveChangesAsync();
        var servicio = new turnero_peluqueria.Services.ReportesService(db);
        var periodo = new PeriodoReporteSolicitud { Desde = fecha, Hasta = fecha };
        var realizados = await servicio.ConsultarServiciosCompletosAsync(periodo, default);
        var incompletos = await servicio.ConsultarServiciosIncompletosAsync(periodo, default);
        Verificar(realizados is { Total: 1, Turnos.Count: 1 } && realizados.Turnos[0].TurnoId == completo.Id
            && realizados.Turnos[0].VeterinarioId == vet.Id && realizados.Turnos[0].Servicios.Count == 2,
            "SQL Server traduce el detalle, los servicios y la consulta del autor de la atención");
        Verificar(incompletos is { Total: 1, Turnos.Count: 1 } && incompletos.Turnos[0].TurnoId == parcial.Id
            && incompletos.Turnos[0].Servicios.Count(s => !s.Completado) == 1 && incompletos.Turnos[0].VeterinarioId is null,
            "SQL Server distingue los servicios incompletos y no atribuye una atención sin auditoría al aprobador");
        Verificar(realizados.Turnos[0].FechaFinalizacion == fecha && realizados.Turnos[0].FechaCupo == fecha.AddDays(-1),
            "SQL Server conserva el límite final del período argentino y separa la fecha reservada");
    }

    private static async Task VerificarReportesAsync(FabricaApi fabrica, HttpClient cliente, string tokenAdmin)
    {
        const string periodo = "?desde=2026-03-10&hasta=2026-03-10";
        Autorizar(cliente, null);
        var vet = await IniciarSesionAsync(cliente, "vet-nuevo@turnero.test");
        var tutor = await IniciarSesionAsync(cliente, "tutor-otro@turnero.test");
        await using var alcance = fabrica.Services.CreateAsyncScope();
        var db = alcance.ServiceProvider.GetRequiredService<AppDbContext>();
        var perroId = await db.Perros.Where(p => p.TutorId == tutor.Usuario.TutorId).OrderBy(p => p.Id).Select(p => p.Id).FirstAsync();
        var veterinarioId = vet.Usuario.VeterinarioId!.Value;
        var servicios = await db.Servicios.OrderBy(s => s.Id).Select(s => s.Id).Take(2).ToListAsync();
        db.PerrosPatologias.Add(new PerroPatologia
        {
            PerroId = perroId, Patologia = new Patologia { Descripcion = "Dermatitis" }
        });

        var inicio = new DateTime(2026, 3, 10, 3, 0, 0, DateTimeKind.Utc);
        var fin = inicio.AddDays(1);
        Turno Agregar(DateTime solicitud, DateTime fechaEstado, int estado, string? observacion, params bool[] realizados)
        {
            var turno = new Turno
            {
                PerroId = perroId, EstadoId = estado, VeterinarioId = veterinarioId,
                FechaSolicitud = solicitud, FechaEstado = fechaEstado, Observaciones = observacion
            };
            db.Turnos.Add(turno);
            for (var i = 0; i < realizados.Length; i++)
                db.ServiciosPorTurno.Add(new ServicioPorTurno { Turno = turno, ServicioId = servicios[i], Completado = realizados[i] });
            return turno;
        }

        var completo = Agregar(inicio.AddMinutes(-1), inicio.AddHours(10), Estado.Completado, null, true, true);
        var sinRealizar = Agregar(inicio, fin.AddMinutes(-1), Estado.Completado, "El perro necesitó pausas durante el baño.", false, false);
        var parcial = Agregar(inicio.AddHours(1), inicio.AddHours(11), Estado.Completado, "Se completó el corte. El baño quedó pendiente.", true, false);
        Agregar(inicio.AddHours(2), inicio.AddHours(12), Estado.Completado, "Sin servicios asociados");
        Agregar(inicio.AddHours(3), inicio.AddHours(13), Estado.Rechazado, "Observación fuera del informe", false);
        Agregar(fin, fin, Estado.Completado, "Observación del día siguiente", false);

        var autorAtencion = new Veterinario
        {
            Matricula = 98764, Eliminado = true,
            Usuario = new Usuario { Username = "vet-atencion-informe", Email = "vet-atencion@turnero.test",
                Nombre = "Ana", Apellido = "Atención", Rol = Usuario.RolVeterinario, PasswordHash = "hash-no-utilizado-en-login" }
        };
        db.Veterinarios.Add(autorAtencion);
        var fechaCupo = new DateOnly(2026, 3, 8);
        var cupo = new CupoDiario { FechaCupo = fechaCupo, NroCupoDis = 10 };
        db.CuposTurnos.Add(new CupoTurno { Turno = completo, CupoDiario = cupo });
        // Se conserva un turno histórico sin reserva ni auditoría para no atribuirlo al aprobador.
        await db.SaveChangesAsync();
        foreach (var turno in new[] { completo, parcial })
        {
            db.AuditoriaAcciones.Add(new AuditoriaAccion { Accion = "Aprobar", Entidad = nameof(Turno),
                EntidadId = turno.Id.ToString(), UsuarioId = vet.Usuario.Id });
            db.AuditoriaAcciones.Add(new AuditoriaAccion { Accion = "Completar", Entidad = nameof(Turno),
                EntidadId = turno.Id.ToString(), UsuarioId = autorAtencion.UserId });
        }
        await db.SaveChangesAsync();

        var rutas = new[] { "frecuencia-solicitudes", "servicios-completos", "servicios-incompletos" };
        foreach (var reporte in rutas)
        {
            var ruta = "/api/reportes/" + reporte;
            Autorizar(cliente, vet.Token);
            await EsperarCodigo(cliente.GetAsync(ruta + periodo), HttpStatusCode.Forbidden, "Solo el administrador descarga reportes");
            await EsperarCodigo(cliente.GetAsync(ruta + "/datos" + periodo), HttpStatusCode.Forbidden, "Solo el administrador consulta reportes");
            Autorizar(cliente, tutor.Token);
            await EsperarCodigo(cliente.GetAsync(ruta + "/datos" + periodo), HttpStatusCode.Forbidden, "El tutor no accede al detalle administrativo de atenciones");
            Autorizar(cliente, tokenAdmin);
            using var respuesta = await cliente.GetAsync(ruta + periodo);
            Verificar(respuesta.StatusCode == HttpStatusCode.OK && respuesta.Content.Headers.ContentType?.MediaType == "application/pdf"
                && respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"') == reporte + ".pdf", "La descarga debe devolver un PDF con nombre");
            var bytes = await respuesta.Content.ReadAsByteArrayAsync();
            Verificar(bytes.AsSpan().StartsWith("%PDF-"u8), "El contenido debe ser un PDF generado");
            var carpeta = Environment.GetEnvironmentVariable("TURNERO_PDF_VERIFICACION");
            if (!string.IsNullOrWhiteSpace(carpeta))
                await File.WriteAllBytesAsync(Path.Combine(carpeta, reporte + ".pdf"), bytes);
        }

        var frecuencia = await cliente.GetFromJsonAsync<FrecuenciaSolicitudesDatos>("/api/reportes/frecuencia-solicitudes/datos" + periodo);
        Verificar(frecuencia is { Total: 4 } && frecuencia.Solicitudes.SequenceEqual([new(new DateOnly(2026, 3, 10), 4)]),
            "La frecuencia agrupa las solicitudes por día argentino");
        var completos = await cliente.GetFromJsonAsync<ServiciosCompletosDatos>("/api/reportes/servicios-completos/datos" + periodo);
        Verificar(completos is { Total: 1 }, "Solo se cuentan los turnos finalizados con todos los servicios realizados");
        var detalleCompleto = completos!.Turnos.Single();
        var identidadPerro = await db.Perros.Where(p => p.Id == perroId)
            .Select(p => new { p.Nombre, p.TutorId, Tutor = p.Tutor.Usuario.Nombre + " " + p.Tutor.Usuario.Apellido }).SingleAsync();
        Verificar(detalleCompleto.TurnoId == completo.Id && detalleCompleto.PerroId == perroId
            && detalleCompleto.PerroNombre == identidadPerro.Nombre && detalleCompleto.TutorId == identidadPerro.TutorId
            && detalleCompleto.TutorNombre == identidadPerro.Tutor.Trim(), "El informe identifica turno, paciente y tutor sin confundir sus ID");
        Verificar(detalleCompleto.FechaCupo == fechaCupo && detalleCompleto.FechaFinalizacion == new DateOnly(2026, 3, 10),
            "El detalle distingue fecha reservada de finalización argentina y conserva el filtro por finalización");
        Verificar(detalleCompleto.VeterinarioId == autorAtencion.Id && detalleCompleto.VeterinarioNombre == "Ana Atención"
            && detalleCompleto.VeterinarioId != veterinarioId, "El veterinario de atención se obtiene de Completar, no del aprobador, aun dado de baja");
        var descripciones = await db.Servicios.Where(s => servicios.Contains(s.Id)).OrderBy(s => s.Id).Select(s => s.Descripcion).ToListAsync();
        Verificar(detalleCompleto.Servicios.Select(s => s.ServicioId).SequenceEqual(servicios)
            && detalleCompleto.Servicios.Select(s => s.Descripcion).SequenceEqual(descripciones)
            && detalleCompleto.Servicios.All(s => s.Completado), "Cada turno completo conserva todos sus servicios y resultados");
        var incompletos = await cliente.GetFromJsonAsync<ServiciosIncompletosDatos>("/api/reportes/servicios-incompletos/datos" + periodo);
        Verificar(incompletos is { Total: 2 } && incompletos.Patologias.SequenceEqual([new("Dermatitis", 2)])
            && incompletos.Observaciones.Count == 2, "Los datos de servicios incompletos incluyen patologías y observaciones");
        Verificar(incompletos!.Total == incompletos.Turnos.Count && incompletos.Turnos.Select(t => t.TurnoId).SequenceEqual([parcial.Id, sinRealizar.Id]),
            "El detalle no duplica turnos por servicio y se ordena por finalización e ID");
        var detalleParcial = incompletos.Turnos.Single(t => t.TurnoId == parcial.Id);
        Verificar(detalleParcial.Servicios.Select(s => s.Completado).SequenceEqual([true, false])
            && detalleParcial.VeterinarioId == autorAtencion.Id, "El informe incompleto distingue los servicios realizados de los no realizados");
        var detalleSinAutor = incompletos.Turnos.Single(t => t.TurnoId == sinRealizar.Id);
        Verificar(detalleSinAutor.VeterinarioId is null && detalleSinAutor.VeterinarioNombre is null
            && detalleSinAutor.FechaCupo is null && detalleSinAutor.Servicios.All(s => !s.Completado),
            "Los históricos sin evidencia no inventan un autor ni una fecha de reserva");
        var vacios = await cliente.GetFromJsonAsync<ServiciosCompletosDatos>("/api/reportes/servicios-completos/datos?desde=2025-01-01&hasta=2025-01-01");
        Verificar(vacios is { Total: 0, Turnos.Count: 0 }, "Un informe vacío devuelve una colección vacía y un total coherente");

        await EsperarCodigo(cliente.GetAsync("/api/reportes/frecuencia-solicitudes?desde=2026-03-11&hasta=2026-03-10"),
            HttpStatusCode.BadRequest, "Se rechaza un período invertido");
        await EsperarCodigo(cliente.GetAsync("/api/reportes/servicios-completos"),
            HttpStatusCode.BadRequest, "Se exigen las dos fechas del período");
        await EsperarCodigo(cliente.GetAsync("/api/reportes/servicios-incompletos?desde=2025-01-01&hasta=2025-01-01"),
            HttpStatusCode.OK, "Un período sin datos también devuelve un PDF");
    }
}
