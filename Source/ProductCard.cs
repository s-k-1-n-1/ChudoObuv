namespace ChudoObuv;

// Одна строка каталога по макету КИМ: фото | название, категория, количество, состав | цена
public class ProductCard : TableLayoutPanel
{
    public ProductCard(Product product, EventHandler click)
    {
        Height = 170;
        ColumnCount = 3;
        RowCount = 1;
        CellBorderStyle = TableLayoutPanelCellBorderStyle.None;
        BorderStyle = BorderStyle.FixedSingle;
        Cursor = Cursors.Hand;
        BackColor = product.TotalQuantity <= 3 ? AppStyle.LowStockColor : AppStyle.MainColor;
        ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        PictureBox picture = new PictureBox();
        picture.Image = AppStyle.LoadProductImage(product.ImageName);
        picture.SizeMode = PictureBoxSizeMode.Zoom;
        picture.Dock = DockStyle.Fill;
        Controls.Add(picture, 0, 0);

        Panel info = new Panel();
        info.Dock = DockStyle.Fill;

        Label composition = CreateLabel(product.Composition, 10);
        composition.Dock = DockStyle.Fill;
        composition.TextAlign = ContentAlignment.TopLeft;
        info.Controls.Add(composition);

        // «много» - больше 5 пар по всем размерам, иначе «мало»
        string quantityText = product.TotalQuantity > 5 ? "много" : "мало";
        info.Controls.Add(CreateLabel("Количество: " + quantityText, 12));
        info.Controls.Add(CreateLabel(product.Category, 12));

        Label title = CreateLabel(product.Title, 14);
        title.Height = 45;
        title.TextAlign = ContentAlignment.MiddleCenter;
        info.Controls.Add(title);
        Controls.Add(info, 1, 0);

        string priceText = product.FinalPrice.ToString("N2") + " ₽";
        if (product.HasDiscount)
        {
            priceText += "\nскидка 25%";
        }
        Label price = CreateLabel(priceText, 16);
        price.Dock = DockStyle.Fill;
        price.TextAlign = ContentAlignment.MiddleCenter;
        Controls.Add(price, 2, 0);

        AddClick(this, click);
    }

    Label CreateLabel(string text, float fontSize)
    {
        Label label = new Label();
        label.Text = text;
        label.Font = new Font("Calibri", fontSize);
        label.Dock = DockStyle.Top;
        label.Height = 27;
        label.UseMnemonic = false;
        return label;
    }

    // Клик по любой части карточки открывает товар
    void AddClick(Control control, EventHandler click)
    {
        control.Click += (sender, e) => click(this, e);
        foreach (Control child in control.Controls)
        {
            AddClick(child, click);
        }
    }
}
