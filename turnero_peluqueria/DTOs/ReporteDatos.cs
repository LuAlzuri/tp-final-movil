namespace turnero_peluqueria.DTOs;

public sealed record SolicitudesPorDia(DateOnly Fecha, int Cantidad);
public sealed record FrecuenciaSolicitudesDatos(int Total, IReadOnlyList<SolicitudesPorDia> Solicitudes);
public sealed record ServicioAtencionReporte(int ServicioId, string Descripcion, bool Completado);
public sealed record TurnoAtendidoReporte(int TurnoId, DateOnly? FechaCupo, DateOnly FechaFinalizacion,
    int PerroId, string PerroNombre, int TutorId, string TutorNombre,
    int? VeterinarioId, string? VeterinarioNombre, IReadOnlyList<ServicioAtencionReporte> Servicios);
public sealed record ServiciosCompletosDatos(int Total, IReadOnlyList<TurnoAtendidoReporte> Turnos);
public sealed record PatologiaReporte(string Descripcion, int Cantidad);
public sealed record ObservacionReporte(int TurnoId, DateOnly Fecha, string Observacion);
public sealed record ServiciosIncompletosDatos(int Total, IReadOnlyList<PatologiaReporte> Patologias,
    IReadOnlyList<ObservacionReporte> Observaciones, IReadOnlyList<TurnoAtendidoReporte> Turnos);
