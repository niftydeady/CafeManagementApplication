using System.ComponentModel;
using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.UI;

namespace CafeApplication.Forms
{
    public class LoginForm : BaseAuthForm
    {
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public CafeUserBase AuthenticatedUser { get; private set; } = new GuestAccount();

        private TextBox _txtUser = null!;
        private TextBox _txtPass = null!;
        private Label _lblStatus = null!;

        public LoginForm(ICafeRepository repository)
            : base(repository, "Cafe Management System - Login", 520, 380, 290)
        {
            StartPosition = FormStartPosition.CenterScreen;
        }

        protected override void OnCloseButtonClicked() => Application.Exit();

        protected override void BuildCardContent(RoundedPanel card)
        {
            var picCardCup = new PictureBox
            {
                Size = new Size(42, 42),
                Location = new Point((card.Width - 42) / 2, 12),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = AssetLoader.Load("cup_logo.png"),
                BackColor = Color.Transparent
            };

            var lblTitle = new Label
            {
                Text = "Cafe Management System",
                Font = new Font("Segoe UI", 15.5f, FontStyle.Bold),
                ForeColor = ThemePalette.CaramelTitle,
                Size = new Size(card.Width, 32),
                Location = new Point(0, 56),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblWelcome = new Label
            {
                Text = "Welcome to the Cafe!",
                Font = new Font("Segoe UI", 10.5f, FontStyle.Italic),
                ForeColor = ThemePalette.TextMuted,
                Size = new Size(card.Width, 24),
                Location = new Point(0, 88),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblUser = new Label
            {
                Text = "User/Email:",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(48, 128),
                Size = new Size(100, 26),
                TextAlign = ContentAlignment.MiddleRight
            };

            _txtUser = new TextBox
            {
                Location = new Point(156, 128),
                Size = new Size(220, 28),
                Font = new Font("Segoe UI", 10f),
                Text = "admin@cafebrew.ph"
            };

            var lblPass = new Label
            {
                Text = "Password:",
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(48, 166),
                Size = new Size(100, 26),
                TextAlign = ContentAlignment.MiddleRight
            };

            _txtPass = new TextBox
            {
                Location = new Point(156, 166),
                Size = new Size(220, 28),
                Font = new Font("Segoe UI", 10f),
                UseSystemPasswordChar = true,
                Text = "Cafe1234"
            };

            _lblStatus = new Label
            {
                Text = "Admin: admin@cafebrew.ph  |  Customer: customer@cafebrew.ph",
                ForeColor = ThemePalette.TextMuted,
                Font = new Font("Segoe UI", 7.8f),
                Location = new Point(22, 198),
                Size = new Size(396, 20),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var btnLogin = new RoundedButton
            {
                Text = "Login",
                Location = new Point(66, 224),
                Size = new Size(116, 36),
                CornerRadius = 18,
                NormalBackColor = Color.White,
                HoverBackColor = ThemePalette.CreamBg,
                BorderColor = Color.FromArgb(30, 120, 215),
                BorderThickness = 2,
                ForeColor = ThemePalette.TextDark
            };
            btnLogin.Click += OnLoginClicked;

            var btnSignup = new RoundedButton
            {
                Text = "Sign up",
                Location = new Point(268, 224),
                Size = new Size(116, 36),
                CornerRadius = 18,
                NormalBackColor = Color.White,
                HoverBackColor = ThemePalette.CreamBg,
                BorderColor = Color.FromArgb(195, 195, 195),
                BorderThickness = 1,
                ForeColor = ThemePalette.TextDark
            };
            btnSignup.Click += OnSignupClicked;

            var lnkGuest = new LinkLabel
            {
                Text = "Continue to CafeBrew as Guest >>",
                Font = new Font("Segoe UI", 8.5f),
                LinkColor = ThemePalette.CaramelTitle,
                Size = new Size(card.Width, 20),
                Location = new Point(0, 262),
                TextAlign = ContentAlignment.MiddleCenter
            };
            lnkGuest.Click += (s, e) =>
            {
                AuthenticatedUser = new GuestAccount();
                DialogResult = DialogResult.OK;
                Close();
            };

            card.Controls.AddRange(new Control[]
            {
                picCardCup, lblTitle, lblWelcome, lblUser, _txtUser,
                lblPass, _txtPass, _lblStatus, btnLogin, btnSignup, lnkGuest
            });

            AcceptButton = btnLogin;
        }

        private void OnLoginClicked(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtUser.Text) || string.IsNullOrWhiteSpace(_txtPass.Text))
            {
                _lblStatus.ForeColor = Color.Firebrick;
                _lblStatus.Text = "Please enter your email/username and password.";
                return;
            }

            try
            {
                var user = Repository.AuthenticateUser(_txtUser.Text, _txtPass.Text);
                if (user != null)
                {
                    AuthenticatedUser = user;
                    DialogResult = DialogResult.OK;
                    Close();
                }
                else
                {
                    _lblStatus.ForeColor = Color.Firebrick;
                    _lblStatus.Text = "Invalid credentials. Try admin@cafebrew.ph or customer@cafebrew.ph (Cafe1234).";
                }
            }
            catch (Exception ex)
            {
                _lblStatus.ForeColor = Color.Firebrick;
                _lblStatus.Text = "MySQL Error: " + ex.Message;
            }
        }

        private void OnSignupClicked(object? sender, EventArgs e)
        {
            using var reg = new RegisterForm(Repository);
            if (reg.ShowDialog(this) == DialogResult.OK && reg.RegisteredUser != null)
            {
                AuthenticatedUser = reg.RegisteredUser;
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
