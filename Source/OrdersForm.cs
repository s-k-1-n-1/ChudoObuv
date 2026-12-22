using Microsoft.Data.Sqlite;
using System.Globalization;

namespace ChudoObuv;

public class OrdersForm : Form
{
    DataGridView ordersGrid = AppStyle.CreateGrid();
    DataGridView itemsGrid = AppStyle.CreateGrid();
    DateTimePicker datePicker = new DateTimePicker();
    Label totalLabel = new Label();
    bool isLoading;

    public OrdersForm()
    {
        AppStyle.Apply(this, "заказы");
        ClientSize = new Size(1000, 660);
        MinimumSize = new Size(900, 550);

        itemsGrid.Dock = DockStyle.Fill;
        itemsGrid.Columns.Add("Product", "Товар (производство | наименование)");
        itemsGrid.Columns.Add("Size", "Размер");
        itemsGrid.Columns.Add("Quantity", "Количество");
        itemsGrid.Columns.Add("Price", "Цена за пару, ₽");
        itemsGrid.Columns.Add("Sum", "Сумма, ₽");
        itemsGrid.Columns["Product"].FillWeight = 300;
        Controls.Add(itemsGrid);

        totalLabel.Dock = DockStyle.Top;
        totalLabel.Height = 30;
        totalLabel.Font = new Font("Calibri", 13, FontStyle.Bold);
        Controls.Add(totalLabel);

        ordersGrid.Dock = DockStyle.Top;
        ordersGrid.Height = 250;
        ordersGrid.Columns.Add("Number", "Номер заказа");
        ordersGrid.Columns.Add("Date", "Дата заказа");
        ordersGrid.Columns.Add("Client", "ФИО клиента");
        ordersGrid.Columns["Client"].FillWeight = 300;
        ordersGrid.SelectionChanged += (sender, e) => LoadItems();
        Controls.Add(ordersGrid);

        BuildButtons();
        Controls.Add(AppStyle.CreateHeader("Заказы", true));
        Load += (sender, e) => LoadOrders();
    }

    void BuildButtons()
    {
        FlowLayoutPanel buttons = AppStyle.CreateButtonPanel();
        buttons.Height = Session.IsAdministrator ? 110 : 60;

        Button backButton = AppStyle.CreateButton("Назад");
        backButton.Click += (sender, e) => Close();
        buttons.Controls.Add(backButton);
        Button addButton = AppStyle.CreateButton("Добавить заказ");
        addButton.Click += AddClick;
        buttons.Controls.Add(addButton);
        Button deleteButton = AppStyle.CreateButton("Удалить заказ");
        deleteButton.Click += DeleteOrderClick;
        buttons.Controls.Add(deleteButton);

        if (Session.IsAdministrator)
        {
            buttons.SetFlowBreak(deleteButton, true);
            datePicker.Format = DateTimePickerFormat.Short;
            datePicker.Width = 140;
            datePicker.MaxDate = DateTime.Today;
            datePicker.Margin = new Padding(3, 10, 3, 3);
            buttons.Controls.Add(datePicker);
            Button dateButton = AppStyle.CreateButton("Изменить дату");
            dateButton.Click += ChangeDateClick;
            buttons.Controls.Add(dateButton);
            Button deleteItemButton = AppStyle.CreateButton("Удалить позицию");
            deleteItemButton.Click += DeleteItemClick;
            buttons.Controls.Add(deleteItemButton);
        }
        Controls.Add(buttons);
    }

    void LoadOrders()
    {
        isLoading = true;
        ordersGrid.Rows.Clear();
        List<Dictionary<string, object>> orders = Database.Select(@"
            SELECT o.OrderId, o.OrderDate, u.Surname || ' ' || u.FirstName || ' ' || u.Patronymic AS Client
            FROM Orders o JOIN Users u ON u.UserId = o.UserId
            ORDER BY o.OrderDate DESC, o.OrderId DESC");
        foreach (Dictionary<string, object> order in orders)
        {
            DateTime date = DateTime.ParseExact(order["OrderDate"].ToString(), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            int index = ordersGrid.Rows.Add(order["OrderId"], date.ToString("dd.MM.yyyy"), order["Client"]);
            ordersGrid.Rows[index].Tag = date;
        }
        if (ordersGrid.Rows.Count > 0)
        {
            ordersGrid.CurrentCell = ordersGrid.Rows[0].Cells[0];
        }
        isLoading = false;
        LoadItems();
    }

    int GetSelectedOrderId()
    {
        if (ordersGrid.CurrentRow == null)
        {
            return 0;
        }
        return Convert.ToInt32(ordersGrid.CurrentRow.Cells["Number"].Value);
    }

    void LoadItems()
    {
        if (isLoading)
        {
            return;
        }
        itemsGrid.Rows.Clear();
        decimal total = 0;
        List<Dictionary<string, object>> items = Database.Select(@"
            SELECT i.OrderItemId, m.Name || ' | ' || p.Name AS Product, z.SizeValue, i.Quantity, i.UnitPrice
            FROM OrderItems i
            JOIN StockItems s ON s.StockItemId = i.StockItemId
            JOIN Products p ON p.ProductId = s.ProductId
            JOIN Productions m ON m.ProductionId = p.ProductionId
            JOIN Sizes z ON z.SizeId = s.SizeId
            WHERE i.OrderId = @orderId",
            ("@orderId", GetSelectedOrderId()));
        foreach (Dictionary<string, object> item in items)
        {
            decimal price = Convert.ToDecimal(item["UnitPrice"]);
            int quantity = Convert.ToInt32(item["Quantity"]);
            total += price * quantity;
            int index = itemsGrid.Rows.Add(item["Product"], item["SizeValue"], quantity, price.ToString("N2"), (price * quantity).ToString("N2"));
            itemsGrid.Rows[index].Tag = Convert.ToInt32(item["OrderItemId"]);
        }
        totalLabel.Text = "Состав заказа № " + GetSelectedOrderId() + ". Итоговая сумма: " + total.ToString("N2") + " ₽";
        if (ordersGrid.CurrentRow != null && ordersGrid.CurrentRow.Tag != null)
        {
            DateTime date = (DateTime)ordersGrid.CurrentRow.Tag;
            datePicker.Value = date > datePicker.MaxDate ? datePicker.MaxDate : date;
        }
    }

    void AddClick(object sender, EventArgs e)
    {
        // Новый заказ собирается в отдельной корзине, текущая корзина сохраняется
        List<CartItem> savedCart = Session.Cart;
        Session.Cart = new List<CartItem>();
        using (CatalogForm form = new CatalogForm(true))
        {
            form.ShowDialog();
        }
        Session.Cart = savedCart;
        LoadOrders();
    }

    void ChangeDateClick(object sender, EventArgs e)
    {
        int orderId = GetSelectedOrderId();
        if (orderId == 0)
        {
            Messages.Warning("Выберите заказ в списке.");
            return;
        }
        string newDate = datePicker.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (!Messages.Confirm("Изменить дату заказа № " + orderId + " на " + datePicker.Value.ToString("dd.MM.yyyy") + "?"))
        {
            return;
        }
        using (SqliteConnection connection = Database.Open())
        {
            using SqliteCommand command = Database.CreateCommand(connection, null,
                "UPDATE Orders SET OrderDate = @date WHERE OrderId = @id",
                ("@date", newDate),
                ("@id", orderId));
            command.ExecuteNonQuery();
        }
        LoadOrders();
        Messages.Information("Дата заказа изменена.");
    }

    void DeleteOrderClick(object sender, EventArgs e)
    {
        int orderId = GetSelectedOrderId();
        if (orderId == 0)
        {
            Messages.Warning("Выберите заказ в списке.");
            return;
        }
        if (!Messages.Confirm("Удалить заказ № " + orderId + "? Действие нельзя отменить. Товары вернутся на склад."))
        {
            return;
        }
        DeleteOrder(orderId);
        LoadOrders();
        Messages.Information("Заказ удалён, остатки восстановлены.");
    }

    void DeleteOrder(int orderId)
    {
        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        // Сначала возвращаем на склад пары из всех позиций заказа
        using SqliteCommand restoreCommand = Database.CreateCommand(connection, transaction, @"
            UPDATE StockItems
            SET Quantity = Quantity + (SELECT i.Quantity FROM OrderItems i WHERE i.OrderId = @id AND i.StockItemId = StockItems.StockItemId)
            WHERE StockItemId IN (SELECT StockItemId FROM OrderItems WHERE OrderId = @id)",
            ("@id", orderId));
        restoreCommand.ExecuteNonQuery();
        // Позиции удаляются каскадно по внешнему ключу
        using SqliteCommand deleteCommand = Database.CreateCommand(connection, transaction,
            "DELETE FROM Orders WHERE OrderId = @id",
            ("@id", orderId));
        deleteCommand.ExecuteNonQuery();
        transaction.Commit();
    }

    void DeleteItemClick(object sender, EventArgs e)
    {
        if (itemsGrid.CurrentRow == null)
        {
            Messages.Warning("Выберите товарную позицию в составе заказа.");
            return;
        }
        if (itemsGrid.Rows.Count == 1)
        {
            Messages.Warning("Это единственная позиция заказа. Чтобы убрать её, нажмите «Удалить заказ».");
            return;
        }
        if (!Messages.Confirm("Удалить выбранную позицию? Пары вернутся на склад."))
        {
            return;
        }
        DeleteItem((int)itemsGrid.CurrentRow.Tag);
        LoadOrders();
        Messages.Information("Позиция удалена, остатки восстановлены.");
    }

    void DeleteItem(int orderItemId)
    {
        using SqliteConnection connection = Database.Open();
        using SqliteTransaction transaction = connection.BeginTransaction();
        // Пока позиция не удалена, берём из неё количество и возвращаем на склад
        using SqliteCommand restoreCommand = Database.CreateCommand(connection, transaction, @"
            UPDATE StockItems
            SET Quantity = Quantity + (SELECT Quantity FROM OrderItems WHERE OrderItemId = @id)
            WHERE StockItemId = (SELECT StockItemId FROM OrderItems WHERE OrderItemId = @id)",
            ("@id", orderItemId));
        restoreCommand.ExecuteNonQuery();
        using SqliteCommand deleteCommand = Database.CreateCommand(connection, transaction,
            "DELETE FROM OrderItems WHERE OrderItemId = @id",
            ("@id", orderItemId));
        deleteCommand.ExecuteNonQuery();
        transaction.Commit();
    }
}
