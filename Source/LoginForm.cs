namespace ChudoObuv;

public class LoginForm : Form
{
    TextBox loginBox = new TextBox();

    public LoginForm()
    {
        AppStyle.Apply(this, "авторизация");
        ClientSize = new Size(480, 280);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        Label loginLabel = new Label();
        loginLabel.Text = "Логин:";
        loginLabel.SetBounds(60, 100, 360, 25);
        Controls.Add(loginLabel);

        loginBox.SetBounds(60, 128, 360, 30);
        loginBox.MaxLength = 50;
        Controls.Add(loginBox);

        Button enterButton = AppStyle.CreateButton("Войти");
        enterButton.SetBounds(60, 180, 170, 40);
        enterButton.Click += EnterClick;
        Controls.Add(enterButton);
        AcceptButton = enterButton;

        Button guestButton = AppStyle.CreateButton("Войти как гость");
        guestButton.SetBounds(250, 180, 170, 40);
        guestButton.Click += GuestClick;
        Controls.Add(guestButton);

        Controls.Add(AppStyle.CreateHeader("Чудо Обувь", false));
    }

    void EnterClick(object sender, EventArgs e)
    {
        string login = loginBox.Text.Trim();
        if (login == "")
        {
            Messages.Error("Поле «Логин» пустое. Введите свой логин и нажмите «Войти».");
            return;
        }
        List<Dictionary<string, object>> rows = Database.Select(
            "SELECT u.UserId, u.Surname, u.FirstName, u.Patronymic, r.Name AS Role FROM Users u JOIN Roles r ON r.RoleId = u.RoleId WHERE u.Login = @login",
            ("@login", login));
        if (rows.Count == 0)
        {
            Messages.Error("Пользователь с логином «" + login + "» не найден. Проверьте раскладку клавиатуры и написание или войдите как гость.");
            return;
        }
        Dictionary<string, object> user = rows[0];
        string fullName = user["Surname"] + " " + user["FirstName"] + " " + user["Patronymic"];
        Session.Start(Convert.ToInt32(user["UserId"]), fullName, user["Role"].ToString());
        OpenCatalog();
    }

    void GuestClick(object sender, EventArgs e)
    {
        Session.Start(0, "Гость", "Гость");
        OpenCatalog();
    }

    void OpenCatalog()
    {
        Hide();
        using (CatalogForm form = new CatalogForm(false))
        {
            form.ShowDialog();
        }
        loginBox.Clear();
        Show();
    }
}
