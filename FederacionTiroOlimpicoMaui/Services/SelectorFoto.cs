#if WINDOWS
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
#endif

namespace FederacionTiroOlimpicoMaui.Services;

// Obtiene la foto de un integrante ya reducida (lado máximo y calidad JPEG).
// Devuelve null si el usuario cancela.
public static class SelectorFoto
{
    public static bool PuedeHacerFoto =>
        (DeviceInfo.Platform == DevicePlatform.Android || DeviceInfo.Platform == DevicePlatform.iOS)
        && MediaPicker.Default.IsCaptureSupported;

    public static async Task<byte[]?> ElegirAsync(int ladoMaximo, int calidad)
    {
#if WINDOWS
        // En Windows (app sin empaquetar) MediaPicker y FilePicker lanzan COMException 0x80004005:
        // se usa el selector de Windows App SDK y la imagen se reduce con WinRT.
        string? ruta;
        try
        {
            ruta = await ElegirArchivoEnWindowsAsync();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"al abrir el selector de archivos: {ex.GetType().Name} {ex.Message}", ex);
        }

        if (ruta is null) return null;

        try
        {
            var bytes = await File.ReadAllBytesAsync(ruta);
            return await ReducirEnWindowsAsync(bytes, ladoMaximo, calidad);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"al procesar la imagen: {ex.GetType().Name} {ex.Message}", ex);
        }
#else
        var archivos = await MediaPicker.Default.PickPhotosAsync(Opciones(ladoMaximo, calidad));
        return await LeerAsync(archivos?.FirstOrDefault());
#endif
    }

    public static async Task<byte[]?> HacerFotoAsync(int ladoMaximo, int calidad)
        => await LeerAsync(await MediaPicker.Default.CapturePhotoAsync(Opciones(ladoMaximo, calidad)));

    private static MediaPickerOptions Opciones(int ladoMaximo, int calidad) => new()
    {
        Title = "Foto del integrante",
        MaximumWidth = ladoMaximo,
        MaximumHeight = ladoMaximo,
        CompressionQuality = calidad
    };

    private static async Task<byte[]?> LeerAsync(FileResult? archivo)
    {
        if (archivo is null) return null;

        await using var origen = await archivo.OpenReadAsync();
        using var memoria = new MemoryStream();
        await origen.CopyToAsync(memoria);
        return memoria.ToArray();
    }

#if WINDOWS
    // Devuelve la ruta del archivo elegido o null si se cancela
    private static async Task<string?> ElegirArchivoEnWindowsAsync()
    {
        var ventana = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as Microsoft.UI.Xaml.Window
            ?? throw new InvalidOperationException("No se encuentra la ventana de la aplicación.");

        var selector = new Microsoft.Windows.Storage.Pickers.FileOpenPicker(ventana.AppWindow.Id)
        {
            SuggestedStartLocation = Microsoft.Windows.Storage.Pickers.PickerLocationId.PicturesLibrary,
            ViewMode = Microsoft.Windows.Storage.Pickers.PickerViewMode.Thumbnail
        };
        foreach (var extension in new[] { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" })
            selector.FileTypeFilter.Add(extension);

        var resultado = await selector.PickSingleFileAsync();
        return resultado?.Path;
    }

    private static async Task<byte[]> ReducirEnWindowsAsync(byte[] original, int ladoMaximo, int calidad)
    {
        // Stream nativo de WinRT (sin el adaptador de .NET) para el decodificador
        using var entrada = new InMemoryRandomAccessStream();
        using (var escritor = new DataWriter(entrada.GetOutputStreamAt(0)))
        {
            escritor.WriteBytes(original);
            await escritor.StoreAsync();
            await escritor.FlushAsync();
            escritor.DetachStream();
        }
        entrada.Seek(0);

        var decoder = await BitmapDecoder.CreateAsync(entrada);

        // La escala se calcula sobre el lado mayor, así que no importa la orientación EXIF
        var escala = Math.Min(1.0, (double)ladoMaximo / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
        var transformacion = new BitmapTransform
        {
            ScaledWidth = (uint)Math.Max(1, Math.Round(decoder.PixelWidth * escala)),
            ScaledHeight = (uint)Math.Max(1, Math.Round(decoder.PixelHeight * escala)),
            InterpolationMode = BitmapInterpolationMode.Fant
        };

        using var bitmap = await decoder.GetSoftwareBitmapAsync(
            BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, transformacion,
            ExifOrientationMode.RespectExifOrientation, ColorManagementMode.ColorManageToSRgb);

        using var salida = new InMemoryRandomAccessStream();
        var propiedades = new BitmapPropertySet
        {
            { "ImageQuality", new BitmapTypedValue(calidad / 100f, Windows.Foundation.PropertyType.Single) }
        };
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, salida, propiedades);
        encoder.SetSoftwareBitmap(bitmap);
        await encoder.FlushAsync();

        var bytes = new byte[salida.Size];
        using var lector = new DataReader(salida.GetInputStreamAt(0));
        await lector.LoadAsync((uint)salida.Size);
        lector.ReadBytes(bytes);
        return bytes;
    }
#endif
}
