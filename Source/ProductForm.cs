namespace ChudoObuv;

public class ProductForm : Form
{
    Product product;
    ComboBox sizeBox = new ComboBox();
    TextBox quantityBox = AppStyle.CreateNumberBox();
    Label availableLabel = new Label();
    List<Dictionary<string, object>> stock;
    List<Dictionary<string, object>> availableStock = new List<Dictionary<string, object>>();

    public ProductForm(Product selectedProduct)
    {
        product = selectedProduct;
        AppStyle.Apply(this, "карточка товара");
        ClientSize = new Size(860, 600);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        PictureBox picture = new PictureBox();
        picture.Image = AppStyle.LoadProductImage(product.ImageName);
        picture.SizeMode = PictureBoxSizeMode.Zoom;
        picture.SetBounds(20, 90, 300, 260);
        Controls.Add(picture);

        AddLabel("Производство: " + product.Production, 340, 85, 500, 25);
        AddLabel("Наименование: " + product.Name, 340, 112, 500, 45);
        AddLabel("Категория: " + product.Category, 340, 160, 500, 25);
        AddLabel("Цена со скидкой: " + product.FinalPrice.ToString("N2") + " ₽", 340, 187, 500, 25);
        AddLabel("Состав:", 340, 217, 500, 22);
        AddTextBox(product.Composition, 340, 240, 500, 70);
        AddLabel("Описание:", 340, 315, 500, 22);
        AddTextBox(product.Description, 340, 338, 500, 80);

        stock = Database.Select(
            "SELECT s.StockItemId, z.SizeValue, s.Quantity FROM StockItems s JOIN Sizes z ON z.SizeId = s.SizeId WHERE s.ProductId = @productId ORDER BY z.SizeValue",
            ("@productId", product.Id));
        string sizeRange = string.Join("; ", stock.Select(row => Convert.ToDouble(row["SizeValue"]).ToString()));
        AddLabel("Размерный ряд: " + sizeRange, 340, 425, 500, 45);

        AddLabel("Доступный размер:", 20, 370, 180, 25);
        sizeBox.DropDownStyle = ComboBoxStyle.DropDownList;
        sizeBox.SetBounds(200, 367, 120, 30);
        Controls.Add(sizeBox);
        AddLabel("Количество пар:", 20, 410, 180, 25);
        quantityBox.SetBounds(200, 407, 120, 30);
        Controls.Add(quantityBox);
        availableLabel.SetBounds(20, 450, 300, 25);
        Controls.Add(availableLabel);

        foreach (Dictionary<string, object> row in stock)
        {
            if (Convert.ToInt32(row["Quantity"]) > 0)
            {
                availableStock.Add(row);
                sizeBox.Items.Add(Convert.ToDouble(row["SizeValue"]).ToString());
            }
        }

        FlowLayoutPanel buttons = AppStyle.CreateButtonPanel();
        Button backButton = AppStyle.CreateButton("Назад");
        backButton.Click += (sender, e) => Close();
        buttons.Controls.Add(backButton);
        Button addButton = AppStyle.CreateButton("Добавить в заказ");
        addButton.Enabled = !Session.IsGuest && availableStock.Count > 0;
        addButton.Click += AddClick;
        buttons.Controls.Add(addButton);
        Controls.Add(buttons);
        Controls.Add(AppStyle.CreateHeader("Карточка товара", true));

        sizeBox.SelectedIndexChanged += (sender, e) => ShowAvailable();
        if (availableStock.Count > 0)
        {
            sizeBox.SelectedIndex = 0;
        }
        else
        {
            availableLabel.Text = "Нет в наличии";
        }
        if (Session.IsGuest)
        {
            AddLabel("Для оформления заказа войдите по логину.", 20, 485, 320, 45);
        }
    }

    void AddLabel(string text, int x, int y, int width, int height)
    {
        Label label = new Label();
        label.Text = text;
        label.UseMnemonic = false;
        label.SetBounds(x, y, width, height);
        Controls.Add(label);
    }

    void AddTextBox(string text, int x, int y, int width, int height)
    {
        TextBox box = new TextBox();
        box.Text = text;
        box.Multiline = true;
        box.ReadOnly = true;
        box.ScrollBars = ScrollBars.Vertical;
        box.BackColor = AppStyle.MainColor;
        box.SetBounds(x, y, width, height);
        Controls.Add(box);
    }

    // Остаток выбранного размера за вычетом уже добавленного в корзину
    int GetAvailable()
    {
        Dictionary<string, object> row = availableStock[sizeBox.SelectedIndex];
        return Convert.ToInt32(row["Quantity"]) - Session.QuantityInCart(Convert.ToInt32(row["StockItemId"]));
    }

    void ShowAvailable()
    {
        availableLabel.Text = "Доступно пар: " + GetAvailable();
    }

    void AddClick(object sender, EventArgs e)
    {
        if (sizeBox.SelectedIndex < 0)
        {
            Messages.Error("Выберите размер из списка.");
            return;
        }
        int quantity;
        if (!int.TryParse(quantityBox.Text, out quantity) || quantity <= 0)
        {
            Messages.Error("Введите количество пар целым числом больше нуля.");
            return;
        }
        int available = GetAvailable();
        if (quantity > available)
        {
            Messages.Warning("Недостаточно товара на складе. Доступно пар: " + available + ". Уменьшите количество или выберите другой размер.");
            return;
        }
        Dictionary<string, object> row = availableStock[sizeBox.SelectedIndex];
        int stockItemId = Convert.ToInt32(row["StockItemId"]);
        CartItem item = Session.Cart.FirstOrDefault(c => c.StockItemId == stockItemId);
        if (item == null)
        {
            item = new CartItem();
            item.StockItemId = stockItemId;
            item.ProductTitle = product.Title;
            item.Size = Convert.ToDouble(row["SizeValue"]);
            item.Price = product.FinalPrice;
            Session.Cart.Add(item);
        }
        item.Quantity += quantity;
        ShowAvailable();
        Messages.Information("Товар добавлен в заказ. Чтобы оформить заказ, откройте «Корзину» и подтвердите его.");
        Close();
    }
}
