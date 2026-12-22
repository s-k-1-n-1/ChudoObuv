using Microsoft.Data.Sqlite;
using System.Globalization;

namespace ChudoObuv;

public class CartForm : Form
{
    DataGridView grid = AppStyle.CreateGrid();
    ComboBox clientBox = new ComboBox();
    TextBox quantityBox = AppStyle.CreateNumberBox();
    Label totalLabel = new Label();
    List<int> clientIds = new List<int>();

    public CartForm()
    {
        AppStyle.Apply(this, "корзина");
        ClientSize = new Size(950, 550);
        MinimumSize = new Size(900, 450);

        grid.Dock = DockStyle.Fill;
        grid.Columns.Add("Product", "Товар (производство | наименование)");
        grid.Columns.Add("Size", "Размер");
        grid.Columns.Add("Quantity", "Количество");
        grid.Columns.Add("Price", "Цена за пару, ₽");
        grid.Columns.Add("Sum", "Сумма, ₽");
        grid.Columns["Product"].FillWeight = 300;
        grid.SelectionChanged += (sender, e) => ShowQuantity();
        Controls.Add(grid);

        FlowLayoutPanel edit = new FlowLayoutPanel();
        edit.Dock = DockStyle.Bottom;
        edit.Height = 100;
        edit.Padding = new Padding(8);
        AddText(edit, "Клиент:");
        clientBox.DropDownStyle = ComboBoxStyle.DropDownList;
        clientBox.Width = 320;
        edit.Controls.Add(clientBox);
        totalLabel.AutoSize = true;
        totalLabel.Font = new Font("Calibri", 14, FontStyle.Bold);
        totalLabel.Margin = new Padding(30, 3, 3, 3);
        edit.Controls.Add(totalLabel);
        edit.SetFlowBreak(totalLabel, true);
        AddText(edit, "Новое количество:");
        quantityBox.Width = 80;
        edit.Controls.Add(quantityBox);
        Button changeButton = AppStyle.CreateButton("Изменить количество");
        changeButton.Click += ChangeClick;
        edit.Controls.Add(changeButton);
        Button removeButton = AppStyle.CreateButton("Удалить позицию");
        removeButton.Click += RemoveClick;
        edit.Controls.Add(removeButton);
        Controls.Add(edit);

        FlowLayoutPanel buttons = AppStyle.CreateButtonPanel();
        Button backButton = AppStyle.CreateButton("Назад");
        backButton.Click += (sender, e) => Close();
        buttons.Controls.Add(backButton);
        Button confirmButton = AppStyle.CreateButton("Подтвердить заказ");
        confirmButton.Click += ConfirmClick;
        buttons.Controls.Add(confirmButton);
        Button cancelButton = AppStyle.CreateButton("Отказаться от заказа");
        cancelButton.Click += CancelClick;
        buttons.Controls.Add(cancelButton);
        Controls.Add(buttons);
        Controls.Add(AppStyle.CreateHeader("Ваш заказ", true));

        LoadClients();
        Load += (sender, e) => ShowCart();
    }

    void AddText(FlowLayoutPanel panel, string text)
    {
        Label label = new Label();
        label.Text = text;
        label.AutoSize = true;
        label.Margin = new Padding(3, 7, 3, 3);
        panel.Controls.Add(label);
    }

    // Менеджер и администратор выбирают клиента, остальные оформляют заказ на себя
    void LoadClients()
    {
        List<Dictionary<string, object>> users = Database.Select("SELECT UserId, Surname || ' ' || FirstName || ' ' || Patronymic AS FullName FROM Users ORDER BY Surname");
        foreach (Dictionary<string, object> user in users)
        {
            int userId = Convert.ToInt32(user["UserId"]);
            if (Session.CanManageOrders || userId == Session.UserId)
            {
                clientIds.Add(userId);
                clientBox.Items.Add(user["FullName"].ToString());
            }
        }
        clientBox.SelectedIndex = clientIds.IndexOf(Session.UserId);
        clientBox.Enabled = Session.CanManageOrders;
    }

    void ShowCart()
    {
        grid.Rows.Clear();
        foreach (CartItem item in Session.Cart)
        {
            grid.Rows.Add(item.ProductTitle, item.Size, item.Quantity, item.Price.ToString("N2"), (item.Price * item.Quantity).ToString("N2"));
        }
        totalLabel.Text = "Итого: " + Session.Cart.Sum(item => item.Price * item.Quantity).ToString("N2") + " ₽";
        ShowQuantity();
    }

    CartItem GetSelectedItem()
    {
        if (grid.CurrentRow == null || grid.CurrentRow.Index >= Session.Cart.Count)
        {
            return null;
        }
        return Session.Cart[grid.CurrentRow.Index];
    }

    void ShowQuantity()
    {
        CartItem item = GetSelectedItem();
        if (item != null)
        {
            quantityBox.Text = item.Quantity.ToString();
        }
    }

    void ChangeClick(object sender, EventArgs e)
    {
        CartItem item = GetSelectedItem();
        if (item == null)
        {
            Messages.Warning("Выберите позицию в списке.");
            return;
        }
        int quantity;
        if (!int.TryParse(quantityBox.Text, out quantity) || quantity <= 0)
        {
            Messages.Error("Введите количество пар целым числом больше нуля. Чтобы убрать товар, нажмите «Удалить позицию».");
            return;
        }
        List<Dictionary<string, object>> rows = Database.Select("SELECT Quantity FROM StockItems WHERE StockItemId = @id", ("@id", item.StockItemId));
        int available = Convert.ToInt32(rows[0]["Quantity"]);
        if (quantity > available)
        {
            Messages.Warning("Недостаточно товара на складе. Доступно пар: " + available + ".");
            return;
        }
        item.Quantity = quantity;
        ShowCart();
    }

    void RemoveClick(object sender, EventArgs e)
    {
        CartItem item = GetSelectedItem();
        if (item == null)
        {
            Messages.Warning("Выберите позицию в списке.");
            return;
        }
        if (Messages.Confirm("Удалить «" + item.ProductTitle + "» из заказа?"))
        {
            Session.Cart.Remove(item);
            ShowCart();
        }
    }

    void CancelClick(object sender, EventArgs e)
    {
        if (Messages.Confirm("Отказаться от заказа? Все позиции будут удалены из корзины."))
        {
            Session.Cart.Clear();
            Close();
        }
    }

    void ConfirmClick(object sender, EventArgs e)
    {
        if (Session.Cart.Count == 0)
        {
            Messages.Warning("Корзина пуста. Добавьте товар из каталога.");
            return;
        }
        try
        {
            SaveOrder(clientIds[clientBox.SelectedIndex]);
        }
        catch (Exception ex)
        {
            Messages.Error("Заказ не оформлен: " + ex.Message);
            return;
        }
        Session.Cart.Clear();
        Messages.Information("Заказ оформлен. Остатки на складе пересчитаны.");
        DialogResult = DialogResult.OK;
    }

    // Заказ сохраняется целиком или не сохраняется совсем (транзакция)
    void SaveOrder(int clientId)
    {
        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        using SqliteCommand orderCommand = Database.CreateCommand(connection, transaction,
            "INSERT INTO Orders (OrderDate, UserId) VALUES (@date, @userId); SELECT last_insert_rowid();",
            ("@date", DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
            ("@userId", clientId));
        long orderId = (long)orderCommand.ExecuteScalar();
        foreach (CartItem item in Session.Cart)
        {
            // Остаток уменьшается, только если товара хватает
            using SqliteCommand stockCommand = Database.CreateCommand(connection, transaction,
                "UPDATE StockItems SET Quantity = Quantity - @quantity WHERE StockItemId = @id AND Quantity >= @quantity",
                ("@quantity", item.Quantity),
                ("@id", item.StockItemId));
            if (stockCommand.ExecuteNonQuery() == 0)
            {
                throw new InvalidOperationException("Недостаточно товара «" + item.ProductTitle + "», размер " + item.Size + ". Измените количество.");
            }
            using SqliteCommand itemCommand = Database.CreateCommand(connection, transaction,
                "INSERT INTO OrderItems (OrderId, StockItemId, Quantity, UnitPrice) VALUES (@orderId, @id, @quantity, @price)",
                ("@orderId", orderId),
                ("@id", item.StockItemId),
                ("@quantity", item.Quantity),
                ("@price", (double)item.Price));
            itemCommand.ExecuteNonQuery();
        }
        transaction.Commit();
    }
}
