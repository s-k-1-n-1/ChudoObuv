namespace ChudoObuv;

public class CatalogForm : Form
{
    bool isNewOrder;
    List<Product> products = new List<Product>();
    FlowLayoutPanel list = new FlowLayoutPanel();
    TextBox searchBox = new TextBox();
    ComboBox categoryBox = new ComboBox();
    ComboBox sortBox = new ComboBox();
    Button cartButton = AppStyle.CreateButton("Корзина");

    // isNewOrder = true, когда каталог открыт из списка заказов для добавления заказа
    public CatalogForm(bool newOrder)
    {
        isNewOrder = newOrder;
        AppStyle.Apply(this, isNewOrder ? "добавление заказа" : "каталог товаров");
        ClientSize = new Size(1000, 680);
        MinimumSize = new Size(900, 500);

        list.Dock = DockStyle.Fill;
        list.FlowDirection = FlowDirection.TopDown;
        list.WrapContents = false;
        list.AutoScroll = true;
        list.Resize += (sender, e) => ResizeCards();
        Controls.Add(list);

        BuildButtons();
        BuildFilters();
        Controls.Add(AppStyle.CreateHeader(isNewOrder ? "Выбор товара" : "Каталог обуви", true));

        ReloadProducts();
    }

    void BuildButtons()
    {
        FlowLayoutPanel buttons = AppStyle.CreateButtonPanel();

        Button backButton = AppStyle.CreateButton("Назад");
        backButton.Click += (sender, e) => Close();
        buttons.Controls.Add(backButton);

        if (!Session.IsGuest)
        {
            cartButton.Click += CartClick;
            buttons.Controls.Add(cartButton);
        }

        if (Session.CanManageOrders && !isNewOrder)
        {
            Button ordersButton = AppStyle.CreateButton("Заказы");
            ordersButton.Click += OrdersClick;
            buttons.Controls.Add(ordersButton);
        }
        Controls.Add(buttons);
    }

    void BuildFilters()
    {
        // Гостю поиск, фильтр и сортировка недоступны
        if (Session.IsGuest)
        {
            categoryBox.Items.Add("Все категории");
            categoryBox.SelectedIndex = 0;
            return;
        }
        FlowLayoutPanel filters = new FlowLayoutPanel();
        filters.Dock = DockStyle.Top;
        filters.Height = 50;
        filters.Padding = new Padding(8);

        searchBox.Width = 380;
        searchBox.PlaceholderText = "Поиск по наименованию и описанию";
        searchBox.MaxLength = 100;
        filters.Controls.Add(searchBox);

        categoryBox.Width = 230;
        categoryBox.DropDownStyle = ComboBoxStyle.DropDownList;
        categoryBox.Items.Add("Все категории");
        foreach (Dictionary<string, object> row in Database.Select("SELECT Name FROM Categories ORDER BY Name"))
        {
            categoryBox.Items.Add(row["Name"].ToString());
        }
        categoryBox.SelectedIndex = 0;
        filters.Controls.Add(categoryBox);

        sortBox.Width = 230;
        sortBox.DropDownStyle = ComboBoxStyle.DropDownList;
        sortBox.Items.Add("Без сортировки");
        sortBox.Items.Add("Цена по возрастанию");
        sortBox.Items.Add("Цена по убыванию");
        sortBox.SelectedIndex = 0;
        filters.Controls.Add(sortBox);

        searchBox.TextChanged += (sender, e) => ShowProducts();
        categoryBox.SelectedIndexChanged += (sender, e) => ShowProducts();
        sortBox.SelectedIndexChanged += (sender, e) => ShowProducts();
        Controls.Add(filters);
    }

    void ReloadProducts()
    {
        products = Product.LoadAll();
        ShowProducts();
        UpdateCartButton();
    }

    // Поиск, фильтр и сортировка применяются вместе к одному списку
    void ShowProducts()
    {
        string search = searchBox.Text.Trim();
        IEnumerable<Product> result = products;
        if (search != "")
        {
            // Сравнение без учёта регистра, работает и для русских букв
            result = result.Where(p => p.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || p.Description.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        }
        if (categoryBox.SelectedIndex > 0)
        {
            result = result.Where(p => p.Category == categoryBox.Text);
        }
        if (sortBox.SelectedIndex == 1)
        {
            result = result.OrderBy(p => p.FinalPrice);
        }
        if (sortBox.SelectedIndex == 2)
        {
            result = result.OrderByDescending(p => p.FinalPrice);
        }

        list.SuspendLayout();
        while (list.Controls.Count > 0)
        {
            list.Controls[0].Dispose();
        }
        list.AutoScrollPosition = new Point(0, 0);
        foreach (Product product in result.ToList())
        {
            ProductCard card = new ProductCard(product, (sender, e) => OpenProduct(product));
            list.Controls.Add(card);
        }
        if (list.Controls.Count == 0)
        {
            Label emptyLabel = new Label();
            emptyLabel.Text = "Товары не найдены. Измените строку поиска или категорию.";
            emptyLabel.Height = 40;
            list.Controls.Add(emptyLabel);
        }
        ResizeCards();
        list.ResumeLayout();
    }

    void ResizeCards()
    {
        // Запас под вертикальную полосу прокрутки
        int width = list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8;
        foreach (Control control in list.Controls)
        {
            control.Width = width;
        }
    }

    void OpenProduct(Product product)
    {
        using (ProductForm form = new ProductForm(product))
        {
            form.ShowDialog();
        }
        UpdateCartButton();
    }

    void UpdateCartButton()
    {
        cartButton.Text = "Корзина (" + Session.Cart.Count + ")";
    }

    void CartClick(object sender, EventArgs e)
    {
        bool orderCreated;
        using (CartForm form = new CartForm())
        {
            orderCreated = form.ShowDialog() == DialogResult.OK;
        }
        // После оформления остатки и список товаров обновляются
        ReloadProducts();
        if (orderCreated && isNewOrder)
        {
            Close();
        }
    }

    void OrdersClick(object sender, EventArgs e)
    {
        using (OrdersForm form = new OrdersForm())
        {
            form.ShowDialog();
        }
        ReloadProducts();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // При закрытии каталога неподтверждённый заказ отменяется
        if (Session.Cart.Count > 0)
        {
            if (Messages.Confirm("Заказ не подтверждён. Если закрыть каталог, товары из корзины будут удалены. Продолжить?"))
            {
                Session.Cart.Clear();
            }
            else
            {
                e.Cancel = true;
            }
        }
        base.OnFormClosing(e);
    }
}
