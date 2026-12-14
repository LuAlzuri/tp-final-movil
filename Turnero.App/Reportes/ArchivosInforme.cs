using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;

namespace Turnero.App.Reportes;

public sealed class ArchivosInforme
{
    public Task<bool> PrevisualizarAsync(string ruta, string titulo) =>
        Launcher.Default.OpenAsync(new OpenFileRequest(titulo, new ReadOnlyFile(ruta, "application/pdf")));

    public Task<bool> DescargarAsync(string ruta, CancellationToken ct)
    {
#if ANDROID
        return DescargasPdfAndroid.GuardarAsync(ruta, ct);
#else
        throw new PlatformNotSupportedException("La selección de destino para descargar informes está disponible en Android.");
#endif
    }
}
