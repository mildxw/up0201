using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PracticeShop;

internal static class Ui
{
    private static readonly string assets = Path.Combine(AppContext.BaseDirectory, "Assets");
    public static string Placeholder => Path.Combine(assets, "picture.png");
    public static string Logo => Path.Combine(assets, "icon.png");
    public static string Icon => Path.Combine(assets, "icon.ico");

    public static Brush BrushFrom(string color) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

    public static BitmapImage LoadBitmap(string path, int decodeWidth = 0)
    {
        using var stream = File.OpenRead(path);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        if (decodeWidth > 0)
        {
            image.DecodePixelWidth = decodeWidth;
        }
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    public static string? ManagedImagePath(string dataFolder, string? relativePath)
    {
        if (relativePath is null || !relativePath.StartsWith("products/", StringComparison.Ordinal))
        {
            return null;
        }
        string name = relativePath["products/".Length..];
        if (string.IsNullOrWhiteSpace(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name is "." or "..")
        {
            return null;
        }
        return Path.Combine(dataFolder, "products", name);
    }

    public static ImageSource ProductPhoto(string dataFolder, string? relativePath)
    {
        string? path = ManagedImagePath(dataFolder, relativePath);
        if (path is not null)
        {
            try
            {
                return LoadBitmap(path);
            }
            catch (Exception exception) when (exception is IOException or NotSupportedException or UnauthorizedAccessException)
            {
                Debug.WriteLine(exception);
            }
        }
        return LoadBitmap(Placeholder);
    }

    public static BitmapSource ReadUpload(string path)
    {
        using var stream = File.OpenRead(path);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        BitmapFrame frame = decoder.Frames[0];
        if (frame.PixelWidth <= 0 || frame.PixelHeight <= 0 || (long)frame.PixelWidth * frame.PixelHeight > 40_000_000)
        {
            throw new ValidationException("Выберите изображение размером до 40 мегапикселей.");
        }
        double scale = Math.Min(1, Math.Min(300.0 / frame.PixelWidth, 200.0 / frame.PixelHeight));
        int width = Math.Clamp((int)Math.Floor(frame.PixelWidth * scale), 1, 300);
        int height = Math.Clamp((int)Math.Floor(frame.PixelHeight * scale), 1, 200);
        double scaleX = (double)width / frame.PixelWidth;
        double scaleY = (double)height / frame.PixelHeight;
        BitmapSource resized = scale == 1 ? frame : new TransformedBitmap(frame, new ScaleTransform(scaleX, scaleY));

        // После копирования пикселей исходный файл можно закрыть до сохранения товара.
        var detached = new WriteableBitmap(resized);
        detached.Freeze();
        return detached;
    }

    public static string SaveImage(string dataFolder, BitmapSource bitmap)
    {
        string relative = $"products/{Guid.NewGuid():N}.png";
        string path = ManagedImagePath(dataFolder, relative)!;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            using var stream = new FileStream(path, FileMode.CreateNew);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            encoder.Save(stream);
            return relative;
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    public static void RemoveUnusedImage(Window owner, ShopDatabase database, string? relative)
    {
        string? path = ManagedImagePath(database.DataFolder, relative);
        if (path is null)
        {
            return;
        }
        try
        {
            if (!database.IsImageUsed(relative!))
            {
                File.Delete(path);
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            MessageBox.Show(owner, "Запись сохранена, но прежнее фото осталось в папке data/products. " +
                "Проверьте права доступа к папке.", "Проверьте файл изображения", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    public static string Money(decimal value) => $"{value:N2} ₽";
    public static string Date(DateTime date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
}
