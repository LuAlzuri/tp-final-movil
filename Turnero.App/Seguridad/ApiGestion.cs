using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Turnero.App.Seguridad;

public sealed class ApiGestion(SesionService sesion)
{
    internal async Task CambiarContrasenaAsync(DatosCambioContrasena datos, CancellationToken ct)
    {
        using var contenido = JsonContent.Create(new { datos.ContrasenaActual, datos.ContrasenaNueva });
        using var respuesta = await EnviarAsync(HttpMethod.Post, "api/autenticacion/cambiar-contrasena",
            ct, contenido, recurso: "contrasena");
    }

    internal async Task<List<T>> ListarPaginadoAsync<T>(string ruta, CancellationToken ct, string? recurso = null)
    {
        const int tamanoPagina = 100;
        var separador = ruta.Contains('?') ? '&' : '?';
        var registros = new List<T>();
        for (var pagina = 1; ; pagina++)
        {
            using var respuesta = await EnviarAsync(HttpMethod.Get, $"{ruta}{separador}pagina={pagina}&tamano={tamanoPagina}",
                ct, recurso: recurso);
            var resultados = await LeerAsync<List<T>>(respuesta, ct);
            registros.AddRange(resultados);
            if (resultados.Count < tamanoPagina)
                return registros;
        }
    }

    internal async Task<HttpResponseMessage> EnviarAsync(HttpMethod metodo, string ruta, CancellationToken ct,
        HttpContent? contenido = null, string? recurso = null)
    {
        using var solicitud = new HttpRequestMessage(metodo, ruta) { Content = contenido };
        try
        {
            var respuesta = await sesion.EnviarAutenticadoAsync(solicitud, ct);
            if (respuesta.IsSuccessStatusCode)
                return respuesta;

            using (respuesta)
            {
                var mensaje = respuesta.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "Tu sesión venció. Volvé a iniciar sesión.",
                    HttpStatusCode.Forbidden => recurso switch
                    {
                        "contrasena" => "La contraseña actual no es correcta.",
                        "veterinarios" => "Tu cuenta no tiene permiso para gestionar veterinarios.",
                        "vetos" => "Tu cuenta no tiene permiso para gestionar vetos.",
                        "auditoria" => "Tu cuenta no tiene permiso para consultar auditorías.",
                        "informes" => "Tu cuenta no tiene permiso para consultar informes.",
                        "turnos" => "Tu cuenta no tiene permiso para consultar turnos.",
                        "perros" => "Tu cuenta no tiene permiso para gestionar perros.",
                        "cupos" => "Tu cuenta no tiene permiso para gestionar cupos.",
                        "tutores" or "telefonos" => "Tu cuenta no tiene permiso para gestionar tutores.",
                        _ => "Tu cuenta no tiene permiso para gestionar catálogos."
                    },
                    HttpStatusCode.NotFound => recurso switch
                    {
                        "veterinarios" => "El veterinario ya no está disponible.",
                        "auditoria" or "informes" => "El informe no está disponible.",
                        "turnos" => "El turno ya no está disponible.",
                        "perros" => "El perro o el tutor ya no está disponible.",
                        "cupos" => "El cupo diario ya no está disponible.",
                        "tutores" => "El tutor ya no está disponible.",
                        "telefonos" => "El teléfono o el tutor ya no está disponible.",
                        _ => "La entrada ya no está disponible."
                    },
                    HttpStatusCode.BadRequest => "Revisá los datos ingresados.",
                    HttpStatusCode.Conflict => "La operación entra en conflicto con los datos registrados.",
                    _ => "La API no pudo completar la operación."
                };

                if (respuesta.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Conflict
                    || (respuesta.StatusCode == HttpStatusCode.Forbidden && recurso == "turnos"))
                {
                    try
                    {
                        var detalle = await respuesta.Content.ReadFromJsonAsync<ErrorApi>(ct);
                        if (!string.IsNullOrWhiteSpace(detalle?.Error))
                            mensaje = detalle.Error;
                        else if (detalle?.Errors is { Count: > 0 } errores)
                            mensaje = string.Join(" ", errores.Values.SelectMany(e => e).Where(e => !string.IsNullOrWhiteSpace(e)).Distinct().Take(3));
                    }
                    catch (Exception ex) when (ex is JsonException or NotSupportedException)
                    {
                        // Algunos errores de validación no incluyen el campo error.
                    }
                }

                throw new GestionApiException(mensaje, respuesta.StatusCode);
            }
        }
        catch (HttpRequestException ex)
        {
            throw new GestionApiException(ex.StatusCode == HttpStatusCode.Unauthorized
                ? "Tu sesión venció. Volvé a iniciar sesión."
                : "No se pudo conectar con la API. Revisá tu conexión y volvé a intentar.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new GestionApiException("La API tardó demasiado en responder. Revisá el listado antes de repetir la operación.");
        }
    }

    internal static async Task<T> LeerAsync<T>(HttpResponseMessage respuesta, CancellationToken ct)
    {
        try
        {
            return await respuesta.Content.ReadFromJsonAsync<T>(ct)
                ?? throw new GestionApiException("La API devolvió una respuesta vacía.");
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            throw new GestionApiException("La API devolvió una respuesta inesperada.");
        }
    }

    private sealed record ErrorApi(string? Error, Dictionary<string, string[]>? Errors = null);
}

public sealed class GestionApiException(string mensaje, HttpStatusCode? estado = null) : Exception(mensaje)
{
    public HttpStatusCode? Estado { get; } = estado;
}
