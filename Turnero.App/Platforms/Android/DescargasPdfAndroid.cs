using Android.App;
using Android.Content;
using Microsoft.Maui.ApplicationModel;

namespace Turnero.App.Reportes;

internal static class DescargasPdfAndroid
{
    private static readonly object acceso = new();
    private static TaskCompletionSource<Android.Net.Uri?>? pendiente;
    private static int codigo;

    public static async Task<bool> GuardarAsync(string ruta, CancellationToken ct)
    {
        // El archivo ya está generado: descargar no hace otra petición a la API.
        await using var origen = File.OpenRead(ruta);
        var destino = await ElegirDestinoAsync(Path.GetFileName(ruta), ct);
        if (destino is null) return false;

        var resolver = Android.App.Application.Context.ContentResolver
            ?? throw new IOException("No se pudo acceder al destino seleccionado.");
        try
        {
            await using var salida = resolver.OpenOutputStream(destino, "wt")
                ?? throw new IOException("No se pudo abrir el destino seleccionado.");
            await origen.CopyToAsync(salida, ct);
            await salida.FlushAsync(ct);
            return true;
        }
        catch
        {
            // Se creó un documento nuevo: intentar retirar una copia incompleta.
            try { Android.Provider.DocumentsContract.DeleteDocument(resolver, destino); }
            catch (Exception) { /* Algunos proveedores no permiten borrarlo. */ }
            throw;
        }
        finally { destino.Dispose(); }
    }

    private static async Task<Android.Net.Uri?> ElegirDestinoAsync(string nombre, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var respuesta = new TaskCompletionSource<Android.Net.Uri?>(TaskCreationOptions.RunContinuationsAsynchronously);
        int solicitud;
        lock (acceso)
        {
            if (pendiente is not null)
                throw new InvalidOperationException("Ya hay una descarga esperando un destino.");
            codigo = codigo is < 0x5800 or >= 0x5fff ? 0x5800 : codigo + 1;
            solicitud = codigo;
            pendiente = respuesta;
        }

        using var registro = ct.Register(() => respuesta.TrySetCanceled(ct));
        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                ct.ThrowIfCancellationRequested();
                var actividad = Platform.CurrentActivity
                    ?? throw new InvalidOperationException("No hay una ventana activa para guardar el informe.");
                using var intento = new Intent(Intent.ActionCreateDocument);
                intento.AddCategory(Intent.CategoryOpenable);
                intento.SetType("application/pdf");
                intento.PutExtra(Intent.ExtraTitle, nombre);
                actividad.StartActivityForResult(intento, solicitud);
            });
            return await respuesta.Task;
        }
        finally
        {
            lock (acceso)
                if (ReferenceEquals(pendiente, respuesta)) pendiente = null;
        }
    }

    public static bool RecibirResultado(int solicitud, Result resultado, Intent? datos)
    {
        lock (acceso)
        {
            if (solicitud != codigo || pendiente is null) return false;
            if (resultado == Result.Canceled)
                pendiente.TrySetResult(null);
            else if (resultado == Result.Ok && datos?.Data is { } uri)
                pendiente.TrySetResult(uri);
            else
                pendiente.TrySetException(new IOException("No se recibió un destino válido para el informe."));
            return true;
        }
    }
}
