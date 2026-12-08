using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PracticeShop;

public partial class MainWindow : Window
{
    private readonly ShopDatabase database;
    private readonly Dictionary<int, ImageSource> photos = [];
    private UserSession user = UserSession.Guest;
    private List<Product> products = [];
    private bool signedIn;
    private bool showingOrders;

    internal MainWindow(ShopDatabase database)
    {
        this.database = database;
        InitializeComponent();
        Title = $"{Variant.Settings.Name} · Вход";
        Logo.Source = Ui.LoadBitmap(Ui.Logo, 96);
        Icon = BitmapFrame.Create(new Uri(Ui.Icon));
        ShopName.Text = Variant.Settings.Name;
        Loaded += (_, _) => LoginInput.Focus();
    }

    private void LoginClick(object sender, RoutedEventArgs e)
    {
        string login = LoginInput.Text.Trim();
        if (login.Length == 0 || PasswordInput.Password.Length == 0)
        {
            ShowLoginError("Введите логин и пароль.");
            return;
        }
        RunWithFeedback(() =>
        {
            UserSession? identity = database.SignIn(login, PasswordInput.Password);
            PasswordInput.Clear();
            if (identity is null)
            {
                ShowLoginError("Неверный логин или пароль. Проверьте данные и попробуйте снова.");
                PasswordInput.Focus();
                return;
            }
            EnterShop(identity);
        });
    }

    private void GuestClick(object sender, RoutedEventArgs e) => RunWithFeedback(() => EnterShop(UserSession.Guest));

    private void EnterShop(UserSession session)
    {
        products = database.Products();
        photos.Clear();
        user = session;
        showingOrders = false;
        SessionName.Text = user.FullName;
        SessionRole.Text = user.Role == Role.Guest ? "" : user.RoleName;
        if (user.CanBrowseOrders)
        {
            ConfigureFilters();
        }
        signedIn = true;
        LoginError.Visibility = Visibility.Collapsed;
        LoginView.Visibility = Visibility.Collapsed;
        ShopView.Visibility = Visibility.Visible;
        SessionPanel.Visibility = Visibility.Visible;
        RenderPage();
    }

    private void LogoutClick(object sender, RoutedEventArgs e)
    {
        signedIn = false;
        showingOrders = false;
        user = UserSession.Guest;
        CardList.ItemsSource = null;
        photos.Clear();
        SearchInput.Clear();
        FilterInput.ItemsSource = null;
        SortInput.ItemsSource = null;
        LoginInput.Clear();
        PasswordInput.Clear();
        LoginError.Visibility = Visibility.Collapsed;
        ShopView.Visibility = Visibility.Collapsed;
        SessionPanel.Visibility = Visibility.Collapsed;
        LoginView.Visibility = Visibility.Visible;
        Title = $"{Variant.Settings.Name} · Вход";
        LoginInput.Focus();
    }

    private void ConfigureFilters()
    {
        List<Lookup> options;
        string label;
        switch (Variant.Settings.Filter)
        {
            case FilterKind.Supplier:
                label = "Поставщик";
                options = [new(0, "Все поставщики"), .. database.Suppliers()];
                break;
            case FilterKind.Manufacturer:
                label = "Производитель";
                options = [new(0, "Все производители"), .. database.Manufacturers()];
                break;
            default:
                label = "Действующая скидка";
                options = [new(0, "Все диапазоны"), new(1, "0–11,99%"), new(2, "12–18,99%"), new(3, "19% и более")];
                break;
        }
        var sorting = new List<string>
        {
            "По умолчанию", "Остаток ↑", "Остаток ↓", "Цена ↑", "Цена ↓"
        };
        if (Variant.Settings.Filter != FilterKind.Supplier)
        {
            sorting.AddRange(["Скидка ↑", "Скидка ↓"]);
        }
        FilterLabel.Content = label;
        FilterInput.ItemsSource = options;
        FilterInput.SelectedIndex = 0;
        SortInput.ItemsSource = sorting;
        SortInput.SelectedIndex = 0;
    }

    private void RenderPage(List<Order>? orders = null)
    {
        PageHeading.Text = showingOrders ? "Заказы" : "Каталог товаров";
        Title = $"{Variant.Settings.Name} · {PageHeading.Text}";
        NavigateButton.Visibility = Show(user.CanBrowseOrders);
        NavigateButton.Content = showingOrders ? "‹ К товарам" : "Заказы";
        AddButton.Visibility = Show(user.CanManage);
        AddButton.Content = showingOrders ? "Добавить заказ" : "Добавить товар";
        EditButton.Visibility = Show(user.CanManage);
        DeleteButton.Visibility = Show(user.CanManage);
        FilterPanel.Visibility = Show(user.CanBrowseOrders && !showingOrders);

        if (showingOrders)
        {
            List<OrderCard> cards = (orders ?? database.Orders(user)).Select(order => new OrderCard(order)).ToList();
            SetCards(cards, "OrderCard", "Заказов пока нет", "Заказов");
        }
        else
        {
            RenderProducts();
        }
    }

    private void RenderProducts()
    {
        IEnumerable<Product> matching = products;
        if (user.CanBrowseOrders)
        {
            int filter = (FilterInput.SelectedItem as Lookup)?.Id ?? 0;
            matching = CatalogQuery.Apply(products, SearchInput.Text, filter, SortInput.SelectedIndex, Variant.Settings.Filter);
        }
        var cards = matching.Select(product =>
        {
            if (!photos.TryGetValue(product.Id, out var photo))
            {
                photo = Ui.ProductPhoto(database.DataFolder, product.ImagePath);
                photos[product.Id] = photo;
            }
            return new ProductCard(product, photo);
        }).ToList();
        SetCards(cards, "ProductCard", "Товары не найдены", "Товаров");
    }

    private void SetCards<T>(List<T> cards, string template, string empty, string label)
    {
        CardList.ItemTemplate = (DataTemplate)CardList.Resources[template];
        CardList.ItemsSource = cards;
        EmptyList.Text = cards.Count == 0 ? empty : "";
        StatusLine.Text = $"{label} — {cards.Count}";
        UpdateSelection();
    }

    private void CatalogChanged(object sender, RoutedEventArgs e)
    {
        if (signedIn && !showingOrders)
        {
            RunWithFeedback(RenderProducts);
        }
    }

    private void CardSelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateSelection();

    private void UpdateSelection()
    {
        bool selected = user.CanManage && CardList.SelectedItem is not null;
        EditButton.IsEnabled = selected;
        DeleteButton.IsEnabled = selected;
    }

    private void NavigateClick(object sender, RoutedEventArgs e) => RunWithFeedback(() =>
    {
        if (showingOrders)
        {
            List<Product> current = database.Products();
            products = current;
            photos.Clear();
            showingOrders = false;
            RenderPage();
        }
        else
        {
            List<Order> orders = database.Orders(user);
            showingOrders = true;
            RenderPage(orders);
        }
    });

    private void AddClick(object sender, RoutedEventArgs e) => RunWithFeedback(() => OpenEditor(null));
    private void EditClick(object sender, RoutedEventArgs e) => RunWithFeedback(() =>
    {
        if (CardList.SelectedItem is not null)
        {
            OpenEditor(CardList.SelectedItem);
        }
    });

    private void CardDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.OriginalSource is DependencyObject source
            && ItemsControl.ContainerFromElement(CardList, source) is ListBoxItem)
        {
            EditClick(sender, e);
        }
    }

    private void OpenEditor(object? card)
    {
        if (!user.CanManage)
        {
            return;
        }
        Window editor;
        if (showingOrders)
        {
            int? id = (card as OrderCard)?.Item.Id;
            var current = id.HasValue ? database.Orders(user).SingleOrDefault(order => order.Id == id) : null;
            if (id.HasValue && current is null)
            {
                RenderPage();
                throw new ValidationException("Заказ уже удалён. Список обновлён.");
            }
            editor = new OrderEditor(database, user, current);
        }
        else
        {
            int? id = (card as ProductCard)?.Item.Id;
            var current = id.HasValue ? database.Products().SingleOrDefault(product => product.Id == id) : null;
            if (id.HasValue && current is null)
            {
                Refresh();
                throw new ValidationException("Товар уже удалён. Список обновлён.");
            }
            editor = new ProductEditor(database, user, current);
        }
        editor.Owner = this;
        editor.Icon = Icon;
        if (editor.ShowDialog() == true)
        {
            Refresh();
            MessageBox.Show(this, "Изменения сохранены.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void DeleteClick(object sender, RoutedEventArgs e) => RunWithFeedback(() =>
    {
        if (!user.CanManage)
        {
            return;
        }
        object? selection = CardList.SelectedItem;
        string? name = selection switch
        {
            ProductCard product => $"товар «{product.Item.Name}»",
            OrderCard order => $"заказ №{order.Item.Id}",
            _ => null
        };
        if (name is null || MessageBox.Show(this, $"Удалить {name}? Восстановить запись из приложения будет нельзя.",
            "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
        {
            return;
        }
        if (selection is ProductCard productCard)
        {
            database.DeleteProduct(user, productCard.Item.Id);
            Ui.RemoveUnusedImage(this, database, productCard.Item.ImagePath);
        }
        else if (selection is OrderCard orderCard)
        {
            database.DeleteOrder(user, orderCard.Item.Id);
        }
        Refresh();
        MessageBox.Show(this, "Запись удалена.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
    });

    private void Refresh()
    {
        if (!showingOrders)
        {
            products = database.Products();
            photos.Clear();
        }
        RenderPage();
    }

    private void ShowLoginError(string message)
    {
        LoginError.Text = message;
        LoginError.Visibility = Visibility.Visible;
    }

    private void RunWithFeedback(Action action)
    {
        try
        {
            action();
        }
        catch (ValidationException exception)
        {
            MessageBox.Show(this, exception.Message, "Проверьте действие", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (Exception exception)
        {
            Debug.WriteLine(exception);
            MessageBox.Show(this, "Действие не завершено. Проверьте доступ к папке приложения и повторите попытку.\n\n" +
                exception.Message, "Ошибка приложения", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static Visibility Show(bool visible) => visible ? Visibility.Visible : Visibility.Collapsed;
}

internal sealed record ProductCard(Product Item, ImageSource Photo)
{
    private static readonly Brush promotion = Ui.BrushFrom(Variant.Settings.Promotion);
    private static readonly Brush unavailable = Ui.BrushFrom(Variant.Settings.OutOfStock);
    public string Category => Item.Category.Name;
    public string Name => Item.Name;
    public string Description => Item.Description;
    public string Manufacturer => $"Производитель — {Item.Manufacturer.Name}";
    public string Supplier => $"Поставщик — {Item.Supplier.Name}";
    public string Sku => $"Артикул — {Item.Sku}";
    public string Stock => $"На складе — {Item.Stock} {Item.Unit.Name}";
    public string OriginalPrice => Ui.Money(Item.Price);
    public string FinalPrice => Ui.Money(Item.SalePrice);
    public string Discount => $"{Item.Discount:0.##}%";
    public Visibility OldPriceVisibility => Item.SalePrice < Item.Price ? Visibility.Visible : Visibility.Collapsed;
    public Brush Tint => Item.Stock == 0 ? unavailable :
        Item.Discount > Variant.Settings.PromotionThreshold ? promotion : Brushes.White;
}

internal sealed record OrderCard(Order Item)
{
    public string Number => $"Заказ №{Item.Id}";
    public string Articles => $"Артикулы — {Item.Articles}";
    public string Status => $"Статус — {Item.Status.Name}";
    public string PickupPoint => $"Пункт выдачи — {Item.PickupPoint.Name}";
    public string OrderDate => $"Дата заказа — {Ui.Date(Item.OrderDate)}";
    public string PickupDate => Ui.Date(Item.PickupDate);
}
