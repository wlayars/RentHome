using RentHome.Auth;
using RentHome.UI;

namespace RentHome.UI;

public sealed class AuthForm : Form
{
    private readonly AuthService _service = new();
    private readonly TextBox _loginEmail = new();
    private readonly TextBox _loginPassword = new();
    private readonly TextBox _name = new();
    private readonly TextBox _email = new();
    private readonly TextBox _phone = new();
    private readonly TextBox _password = new();
    private readonly TextBox _confirm = new();
    private readonly ComboBox _role = new();
    private readonly Button _loginButton;
    private readonly Button _registerButton;

    public CurrentUser? AuthenticatedUser { get; private set; }

    public AuthForm()
    {
        Text = "RentHome — аккаунт";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(560, 650);
        BackColor = Palette.Background;
        Font = new Font("Segoe UI", 9.5F);

        var header = new Panel { Dock = DockStyle.Top, Height = 105, BackColor = Palette.Sidebar };
        header.Controls.Add(new Label
        {
            Text = "RentHome", ForeColor = Color.White,
            Font = new Font("Segoe UI", 23, FontStyle.Bold),
            Location = new Point(28, 18), AutoSize = true
        });
        header.Controls.Add(new Label
        {
            Text = "Войдите или создайте аккаунт",
            ForeColor = Palette.SidebarMuted, Font = new Font("Segoe UI", 10),
            Location = new Point(31, 63), AutoSize = true
        });

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(18, 7) };
        var login = new TabPage("Вход") { BackColor = Palette.Background, Padding = new Padding(26) };
        var register = new TabPage("Регистрация") { BackColor = Palette.Background, Padding = new Padding(26) };
        tabs.TabPages.Add(login);
        tabs.TabPages.Add(register);

        _loginButton = MakeButton("Войти");
        _registerButton = MakeButton("Создать аккаунт");

        var loginLayout = MakePageLayout();
        AddInput(loginLayout, "Электронная почта", _loginEmail);
        AddInput(loginLayout, "Пароль", _loginPassword, true);
        var loginHint = new Label
        {
            Text = "После входа откроются функции вашей роли.",
            ForeColor = Palette.Muted, Dock = DockStyle.Top, Height = 48,
            TextAlign = ContentAlignment.MiddleLeft
        };
        loginLayout.Controls.Add(loginHint);
        var loginFooter = new Panel { Dock = DockStyle.Bottom, Height = 62 };
        _loginButton.Dock = DockStyle.Fill;
        loginFooter.Controls.Add(_loginButton);
        login.Controls.Add(loginLayout);
        login.Controls.Add(loginFooter);

        var registerLayout = MakePageLayout();
        AddInput(registerLayout, "ФИО", _name);
        AddInput(registerLayout, "Электронная почта", _email);
        AddInput(registerLayout, "Телефон (необязательно)", _phone);
        AddInput(registerLayout, "Пароль (минимум 8 символов)", _password, true);
        AddInput(registerLayout, "Повторите пароль", _confirm, true);
        var roleLabel = new Label { Text = "Тип аккаунта", ForeColor = Palette.Text, Dock = DockStyle.Top, Height = 24 };
        _role.DropDownStyle = ComboBoxStyle.DropDownList;
        _role.Font = new Font("Segoe UI", 10);
        _role.Items.Add(new RoleOption("Арендатор", "Tenant"));
        _role.Items.Add(new RoleOption("Арендодатель", "Landlord"));
        _role.SelectedIndex = 0;
        _role.Size = new Size(430, 34);
        registerLayout.Controls.Add(roleLabel);
        registerLayout.Controls.Add(_role);
        var registerFooter = new Panel { Dock = DockStyle.Bottom, Height = 62 };
        _registerButton.Dock = DockStyle.Fill;
        registerFooter.Controls.Add(_registerButton);
        register.Controls.Add(registerLayout);
        register.Controls.Add(registerFooter);

        _loginButton.Click += LoginClicked;
        _registerButton.Click += RegisterClicked;
        Controls.Add(tabs);
        Controls.Add(header);
    }

    private static FlowLayoutPanel MakePageLayout() => new()
    {
        Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
        WrapContents = false, AutoScroll = true, Padding = new Padding(2, 10, 2, 10),
        BackColor = Palette.Background
    };

    private static void AddInput(FlowLayoutPanel layout, string caption, TextBox input, bool password = false)
    {
        var group = new Panel { Width = 450, Height = 76, Margin = new Padding(0, 0, 0, 5) };
        group.Controls.Add(new Label
        {
            Text = caption, ForeColor = Palette.Text,
            Location = new Point(0, 0), AutoSize = true
        });
        input.Location = new Point(0, 25);
        input.Size = new Size(430, 34);
        input.Font = new Font("Segoe UI", 10);
        input.BorderStyle = BorderStyle.FixedSingle;
        input.UseSystemPasswordChar = password;
        group.Controls.Add(input);
        layout.Controls.Add(group);
    }

    private static Button MakeButton(string text)
    {
        var button = new Button
        {
            Text = text, FlatStyle = FlatStyle.Flat,
            BackColor = Palette.Accent, ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            Cursor = Cursors.Hand, UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private async void LoginClicked(object? sender, EventArgs e)
    {
        _loginButton.Enabled = false;
        _loginButton.Text = "Входим...";
        try
        {
            var (user, error) = await _service.LoginAsync(_loginEmail.Text, _loginPassword.Text);
            if (user == null)
            {
                MessageBox.Show(error, "Не удалось войти", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AuthenticatedUser = user;
            DialogResult = DialogResult.OK;
            Close();
        }
        finally { _loginButton.Enabled = true; _loginButton.Text = "Войти"; }
    }

    private async void RegisterClicked(object? sender, EventArgs e)
    {
        if (_password.Text != _confirm.Text)
        {
            MessageBox.Show("Пароли не совпадают.", "Проверьте данные", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (_role.SelectedItem is not RoleOption selected) return;

        _registerButton.Enabled = false;
        _registerButton.Text = "Создаём аккаунт...";
        try
        {
            var (user, error) = await _service.RegisterAsync(
                _name.Text, _email.Text, _phone.Text, _password.Text, selected.Value);
            if (user == null)
            {
                MessageBox.Show(error, "Не удалось зарегистрироваться", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            AuthenticatedUser = user;
            DialogResult = DialogResult.OK;
            Close();
        }
        finally { _registerButton.Enabled = true; _registerButton.Text = "Создать аккаунт"; }
    }

    private sealed record RoleOption(string Title, string Value)
    {
        public override string ToString() => Title;
    }
}
