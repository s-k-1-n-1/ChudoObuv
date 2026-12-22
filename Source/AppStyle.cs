namespace ChudoObuv;

public static class AppStyle
{
    public static readonly Color MainColor = Color.White;
    public static readonly Color ExtraColor = ColorTranslator.FromHtml("#D2F6E7");
    public static readonly Color AccentColor = ColorTranslator.FromHtml("#70B2AF");
    public static readonly Color LowStockColor = ColorTranslator.FromHtml("#FF8080");

    static readonly Dictionary<string, Image> images = new Dictionary<string, Image>();

    public static void Apply(Form form, string title)
    {
        form.Text = "Чудо Обувь — " + title;
        form.Font = new Font("Calibri", 12);
        form.BackColor = MainColor;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.Icon = new Icon(Path.Combine(AppContext.BaseDirectory, "Resources", "Чудо Обувь.ico"));
    }

    public static Panel CreateHeader(string title, bool showUser)
    {
        Panel header = new Panel();
        header.Dock = DockStyle.Top;
        header.Height = 70;
        header.BackColor = ExtraColor;
        Label titleLabel = new Label();
        titleLabel.Text = title;
        titleLabel.Font = new Font("Calibri", 20, FontStyle.Bold);
        titleLabel.Dock = DockStyle.Fill;
        titleLabel.TextAlign = ContentAlignment.MiddleCenter;
        header.Controls.Add(titleLabel);
        PictureBox logo = new PictureBox();
        logo.Image = LoadImage(Path.Combine("Resources", "Чудо Обувь.png"));
        logo.SizeMode = PictureBoxSizeMode.Zoom;
        logo.Dock = DockStyle.Left;
        logo.Width = 70;
        header.Controls.Add(logo);
        if (showUser)
        {
            // ФИО пользователя в правом верхнем углу
            Label userLabel = new Label();
            userLabel.Text = Session.FullName;
            userLabel.Dock = DockStyle.Right;
            userLabel.Width = 290;
            userLabel.TextAlign = ContentAlignment.MiddleRight;
            header.Controls.Add(userLabel);
        }
        return header;
    }

    public static FlowLayoutPanel CreateButtonPanel()
    {
        FlowLayoutPanel panel = new FlowLayoutPanel();
        panel.Dock = DockStyle.Bottom;
        panel.Height = 60;
        panel.Padding = new Padding(8);
        panel.BackColor = ExtraColor;
        return panel;
    }

    public static Button CreateButton(string text)
    {
        Button button = new Button();
        button.Text = text;
        button.BackColor = AccentColor;
        button.FlatStyle = FlatStyle.Flat;
        button.AutoSize = true;
        button.MinimumSize = new Size(110, 38);
        return button;
    }

    public static DataGridView CreateGrid()
    {
        DataGridView grid = new DataGridView();
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.MultiSelect = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = MainColor;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = ExtraColor;
        grid.DefaultCellStyle.SelectionBackColor = AccentColor;
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        return grid;
    }

    // Поле, в которое можно ввести только цифры
    public static TextBox CreateNumberBox()
    {
        TextBox box = new TextBox();
        box.MaxLength = 4;
        box.Text = "1";
        box.KeyPress += (sender, e) =>
        {
            if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            {
                e.Handled = true;
                Messages.Warning("В это поле можно вводить только цифры.");
            }
        };
        return box;
    }

    // Каждый файл картинки читается один раз
    public static Image LoadImage(string relativePath)
    {
        if (!images.ContainsKey(relativePath))
        {
            images[relativePath] = Image.FromFile(Path.Combine(AppContext.BaseDirectory, relativePath));
        }
        return images[relativePath];
    }

    public static Image LoadProductImage(string imageName)
    {
        string relativePath = Path.Combine("Images", imageName);
        if (imageName == "" || !File.Exists(Path.Combine(AppContext.BaseDirectory, relativePath)))
        {
            relativePath = Path.Combine("Images", "picture.png");
        }
        return LoadImage(relativePath);
    }
}
