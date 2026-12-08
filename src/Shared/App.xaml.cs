using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;

namespace PracticeShop;

public partial class App : Application
{
    private Mutex? instance;
    private bool ownsMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var culture = CultureInfo.GetCultureInfo("ru-RU");
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));

        string folderId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            Path.GetFullPath(AppContext.BaseDirectory).ToUpperInvariant())));
        instance = new Mutex(false, $"Local\\PracticeShop-{Variant.Settings.Id}-{folderId}");
        try
        {
            try
            {
                ownsMutex = instance.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                ownsMutex = true;
            }
            if (!ownsMutex)
            {
                MessageBox.Show("Приложение уже запущено.", Variant.Settings.Name,
                    MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }
            Resources["ShopFont"] = new FontFamily(Variant.Settings.Font);
            Resources["SecondaryBrush"] = Ui.BrushFrom(Variant.Settings.Secondary);
            Resources["AccentBrush"] = Ui.BrushFrom(Variant.Settings.Accent);
            Resources["ActionTextBrush"] = Ui.BrushFrom(Variant.Settings.ActionText);
            MainWindow = new MainWindow(new ShopDatabase());
            MainWindow.Show();
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            MessageBox.Show("База данных недоступна. Проверьте, что папки Assets и Seed находятся рядом " +
                "с программой и что в папку программы можно записывать файлы.\n\n" + exception.Message,
                "Ошибка запуска", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (ownsMutex)
        {
            instance?.ReleaseMutex();
        }
        instance?.Dispose();
        base.OnExit(e);
    }
}
