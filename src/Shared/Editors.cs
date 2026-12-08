using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace PracticeShop;

internal abstract class ShopEditor : Window
{
    private readonly StackPanel fields = new() { Margin = new Thickness(26, 14, 26, 10) };

    protected ShopEditor(string title, UserSession user)
    {
        Title = title;
        Width = 710;
        Height = 750;
        MinHeight = 490;
        MinWidth = 510;
        MaxHeight = SystemParameters.WorkArea.Height;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(StyleProperty, typeof(Window));

        var body = new DockPanel();
        Content = body;
        var heading = new DockPanel { Margin = new Thickness(26, 20, 26, 4) };
        var identity = new TextBlock
        {
            Text = user.FullName,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(14, 0, 0, 0)
        };
        DockPanel.SetDock(identity, Dock.Right);
        heading.Children.Add(identity);
        var titleLabel = new TextBlock { Text = title };
        titleLabel.SetResourceReference(StyleProperty, "Heading");
        heading.Children.Add(titleLabel);
        DockPanel.SetDock(heading, Dock.Top);
        body.Children.Add(heading);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(26, 7, 26, 18)
        };
        var back = new Button { Content = "Назад", IsCancel = true };
        var save = new Button { Content = "Сохранить", IsDefault = true, Margin = new Thickness(0) };
        save.SetResourceReference(StyleProperty, "ActionButton");
        save.Click += (_, _) => TrySave();
        actions.Children.Add(back);
        actions.Children.Add(save);
        DockPanel.SetDock(actions, Dock.Bottom);
        body.Children.Add(actions);
        body.Children.Add(new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = fields
        });
    }

    protected void AddField(string label, UIElement control)
    {
        fields.Children.Add(new Label
        {
            Content = label,
            Target = control,
            Padding = new Thickness(0, 0, 0, 3)
        });
        if (control is FrameworkElement element)
        {
            element.Margin = new Thickness(0, 0, 0, 9);
        }
        fields.Children.Add(control);
    }

    protected TextBox AddText(string label, string? value = null, int maxLength = 300, bool multiline = false)
    {
        var input = new TextBox { Text = value ?? "", MaxLength = maxLength };
        if (multiline)
        {
            input.AcceptsReturn = true;
            input.TextWrapping = TextWrapping.Wrap;
            input.MinHeight = 68;
            input.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        }
        AddField(label, input);
        return input;
    }

    protected ComboBox AddOptions(string label, List<Lookup> options, Lookup? selection = null)
    {
        var input = new ComboBox
        {
            ItemsSource = options,
            DisplayMemberPath = nameof(Lookup.Name),
            SelectedValuePath = nameof(Lookup.Id),
            IsTextSearchEnabled = true
        };
        if (selection is not null)
        {
            input.SelectedValue = selection.Id;
        }
        AddField(label, input);
        return input;
    }

    protected static string Required(TextBox input, string label)
    {
        string value = input.Text.Trim();
        if (value.Length == 0)
        {
            throw new ValidationException($"Заполните поле «{label}».");
        }
        return value;
    }

    protected static Lookup Selected(ComboBox input, string label) => input.SelectedItem as Lookup
        ?? throw new ValidationException($"Выберите значение в поле «{label}».");

    protected static decimal ParseDecimal(TextBox input, string label, decimal max)
    {
        string data = Required(input, label).Replace(',', '.');
        if (!decimal.TryParse(data, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal value)
            || value < 0 || value > max || decimal.Round(value, 2) != value)
        {
            throw new ValidationException($"Укажите в поле «{label}» число от 0 до {max} с точностью до сотых.");
        }
        return value;
    }

    protected void ShowWarning(string message) =>
        MessageBox.Show(this, message, "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);

    protected abstract void Save();

    private void TrySave()
    {
        try
        {
            Save();
            DialogResult = true;
        }
        catch (ValidationException exception)
        {
            ShowWarning(exception.Message);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            MessageBox.Show(this, "Не удалось сохранить запись. Проверьте доступ к папке приложения.\n\n" +
                exception.Message, "Ошибка сохранения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}

internal sealed class ProductEditor : ShopEditor
{
    private readonly ShopDatabase database;
    private readonly UserSession user;
    private readonly Product? existing;
    private readonly TextBox sku;
    private readonly TextBox name;
    private readonly TextBox description;
    private readonly ComboBox category;
    private readonly ComboBox manufacturer;
    private readonly ComboBox supplier;
    private readonly ComboBox unit;
    private readonly TextBox price;
    private readonly TextBox stock;
    private readonly TextBox discount;
    private readonly Image preview;
    private BitmapSource? upload;

    public ProductEditor(ShopDatabase database, UserSession user, Product? existing)
        : base(existing is null ? "Добавление товара" : "Редактирование товара", user)
    {
        this.database = database;
        this.user = user;
        this.existing = existing;
        if (existing is not null)
        {
            AddText("ID товара", existing.Id.ToString(CultureInfo.InvariantCulture)).IsReadOnly = true;
        }
        sku = AddText("Артикул", existing?.Sku, 50);
        name = AddText("Наименование", existing?.Name, 300);
        category = AddOptions("Категория", database.Categories(), existing?.Category);
        description = AddText("Описание", existing?.Description, 2000, multiline: true);
        manufacturer = AddOptions("Производитель", database.Manufacturers(), existing?.Manufacturer);
        supplier = AddOptions("Поставщик", database.Suppliers(), existing?.Supplier);
        var units = database.Units();
        unit = AddOptions("Единица измерения", units, existing?.Unit ?? units.FirstOrDefault());
        price = AddText("Цена, ₽", existing?.Price.ToString("0.00"), 16);
        stock = AddText("Количество на складе", existing?.Stock.ToString(), 10);
        discount = AddText("Действующая скидка, %", existing?.Discount.ToString("0.##") ?? "0", 6);

        var photoPanel = new StackPanel { Orientation = Orientation.Horizontal };
        preview = new Image
        {
            Width = 144,
            Height = 96,
            Source = Ui.ProductPhoto(database.DataFolder, existing?.ImagePath),
            Stretch = Stretch.Uniform,
            Margin = new Thickness(0, 0, 14, 0)
        };
        var chooseFile = new Button
        {
            Content = "Выбрать фото",
            VerticalAlignment = VerticalAlignment.Center
        };
        chooseFile.Click += ChoosePhoto;
        photoPanel.Children.Add(preview);
        photoPanel.Children.Add(chooseFile);
        AddField("Фото товара", photoPanel);
    }

    private void ChoosePhoto(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Выберите фото товара",
            Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }
        try
        {
            BitmapSource candidate = Ui.ReadUpload(dialog.FileName);
            upload = candidate;
            preview.Source = candidate;
        }
        catch (ValidationException exception)
        {
            ShowWarning(exception.Message);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            ShowWarning("Файл не удалось открыть как изображение. Выберите другой JPG, PNG или BMP.");
        }
    }

    protected override void Save()
    {
        if (!int.TryParse(Required(stock, "Количество на складе"), NumberStyles.None,
            CultureInfo.InvariantCulture, out int quantity))
        {
            throw new ValidationException("Количество на складе должно быть целым неотрицательным числом.");
        }
        var draft = new ProductDraft(Required(sku, "Артикул").ToUpperInvariant(), Required(name, "Наименование"),
            Selected(unit, "Единица измерения"), (long)(ParseDecimal(price, "Цена", 999_999_999_999m) * 100m),
            Selected(supplier, "Поставщик"), Selected(manufacturer, "Производитель"), Selected(category, "Категория"),
            (int)(ParseDecimal(discount, "Действующая скидка", 100m) * 100m), quantity,
            Required(description, "Описание"), existing?.ImagePath);

        string? newPath = upload is null ? null : Ui.SaveImage(database.DataFolder, upload);
        try
        {
            database.SaveProduct(user, existing?.Id, draft with { ImagePath = newPath ?? draft.ImagePath });
        }
        catch
        {
            Ui.RemoveUnusedImage(this, database, newPath);
            throw;
        }
        if (newPath is not null)
        {
            Ui.RemoveUnusedImage(this, database, existing?.ImagePath);
        }
    }
}

internal sealed class OrderEditor : ShopEditor
{
    private readonly ShopDatabase database;
    private readonly UserSession user;
    private readonly Order? existing;
    private readonly TextBox articles;
    private readonly ComboBox status;
    private readonly ComboBox pickupPoint;
    private readonly DatePicker orderDate;
    private readonly DatePicker pickupDate;

    public OrderEditor(ShopDatabase database, UserSession user, Order? existing)
        : base(existing is null ? "Добавление заказа" : "Редактирование заказа", user)
    {
        this.database = database;
        this.user = user;
        this.existing = existing;
        Height = 610;
        if (existing is not null)
        {
            AddText("Номер заказа", existing.Id.ToString(CultureInfo.InvariantCulture)).IsReadOnly = true;
        }
        string? positions = existing is null ? null
            : string.Join(Environment.NewLine, existing.Items.Select(item => $"{item.Sku}, {item.Quantity}"));
        articles = AddText("Артикулы товаров и количество", positions, 4000, multiline: true);
        articles.ToolTip = "Каждая строка — артикул и количество через запятую. Если указать только артикул, количество будет равно 1.";
        AddField("Формат позиции", new TextBlock { Text = "Артикул, количество. Каждую позицию вводите с новой строки." });
        status = AddOptions("Статус заказа", database.OrderStatuses(), existing?.Status);
        pickupPoint = AddOptions("Адрес пункта выдачи", database.PickupPoints(), existing?.PickupPoint);
        orderDate = AddDate("Дата заказа", existing?.OrderDate ?? DateTime.Today);
        pickupDate = AddDate("Дата выдачи", existing?.PickupDate ?? DateTime.Today);
    }

    private DatePicker AddDate(string label, DateTime value)
    {
        var picker = new DatePicker { SelectedDate = value, SelectedDateFormat = DatePickerFormat.Short };
        picker.DateValidationError += (_, e) =>
        {
            e.ThrowException = false;
            picker.SelectedDate = null;
            picker.Text = e.Text;
        };
        AddField(label, picker);
        return picker;
    }

    protected override void Save()
    {
        DateTime ordered = ReadPicker(orderDate, "Дата заказа");
        DateTime pickup = ReadPicker(pickupDate, "Дата выдачи");
        if (pickup < ordered)
        {
            throw new ValidationException("Дата выдачи должна быть не раньше даты заказа.");
        }
        var products = database.Products().ToDictionary(item => item.Sku, StringComparer.OrdinalIgnoreCase);
        var items = new List<OrderItem>();
        var seen = new HashSet<int>();
        string[] lines = Required(articles, "Артикулы товаров и количество").Split(['\r', '\n'],
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (string line in lines)
        {
            string[] parts = line.Split(',', StringSplitOptions.TrimEntries);
            int quantity = 1;
            if (parts.Length > 2 || (parts.Length == 2 && (!int.TryParse(parts[1], out quantity) || quantity <= 0)))
            {
                throw new ValidationException($"Проверьте количество в строке «{line}». Укажите целое число больше нуля.");
            }
            if (!products.TryGetValue(parts[0], out Product? product))
            {
                throw new ValidationException($"Артикул «{parts[0]}» отсутствует в каталоге. Проверьте его написание.");
            }
            if (!seen.Add(product.Id))
            {
                throw new ValidationException($"Артикул «{product.Sku}» повторяется. Укажите суммарное количество в одной строке.");
            }
            items.Add(new OrderItem(product.Id, product.Sku, quantity));
        }
        database.SaveOrder(user, existing?.Id, new OrderDraft(ordered, pickup, Selected(pickupPoint, "Адрес пункта выдачи"),
            Selected(status, "Статус заказа"), items));
    }

    private static DateTime ReadPicker(DatePicker datePicker, string label)
    {
        if (!DateTime.TryParse(datePicker.Text, CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.None, out DateTime date))
        {
            throw new ValidationException($"Введите действительную дату в поле «{label}» в формате ДД.ММ.ГГГГ.");
        }
        return date.Date;
    }
}
