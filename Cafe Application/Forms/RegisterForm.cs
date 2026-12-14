using System.ComponentModel;
using CafeApplication.Data;
using CafeApplication.Models;
using CafeApplication.UI;

namespace CafeApplication.Forms
{
    public class RegisterForm : BaseAuthForm
    {
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public CustomerAccount? RegisteredUser { get; private set; }

        private TextBox _txtName = null!;
        private TextBox _txtEmail = null!;
        private TextBox _txtPhone = null!;
        private TextBox _txtPass = null!;
        private Label _lblError = null!;

        public RegisterForm(ICafeRepository repository)
            : base(repository, "Cafe Management System - Sign Up", 520, 450, 366)
        {
            StartPosition = FormStartPosition.CenterParent;
        }

        protected override void BuildCardContent(RoundedPanel card)
        {
            var lblTitle = new Label
            {
                Text = "Create CafeBrew Account",
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = ThemePalette.CaramelTitle,
                Size = new Size(card.Width, 34),
                Location = new Point(0, 18),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblSub = new Label
            {
                Text = "Register to save orders and pay online or in-store.",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Italic),
                ForeColor = ThemePalette.TextMuted,
                Size = new Size(card.Width, 22),
                Location = new Point(0, 52),
                TextAlign = ContentAlignment.MiddleCenter
            };

            _txtName = AddField(card, "Full Name:", 92);
            _txtEmail = AddField(card, "Email:", 134);
            _txtPhone = AddField(card, "Phone:", 176);
            _txtPass = AddField(card, "Password:", 218, true);

            _lblError = new Label
            {
                Text = "",
                ForeColor = Color.Firebrick,
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(30, 256),
                Size = new Size(380, 22),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var btnCreate = new RoundedButton
            {
                Text = "Create Account",
                Location = new Point(66, 290),
                Size = new Size(145, 36),
                CornerRadius = 10,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnCreate.Click += OnCreateClicked;

            var btnBack = new RoundedButton
            {
                Text = "Back to Login",
                Location = new Point(236, 290),
                Size = new Size(135, 36),
                CornerRadius = 10,
                NormalBackColor = Color.White,
                HoverBackColor = ThemePalette.CreamBg,
                BorderColor = Color.FromArgb(190, 190, 190),
                ForeColor = ThemePalette.TextDark
            };
            btnBack.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            card.Controls.AddRange(new Control[] { lblTitle, lblSub, _lblError, btnCreate, btnBack });
        }

        private static TextBox AddField(Control parent, string labelText, int y, bool isPassword = false)
        {
            var lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(36, y),
                Size = new Size(105, 26),
                TextAlign = ContentAlignment.MiddleRight
            };
            var txt = new TextBox
            {
                Location = new Point(150, y),
                Size = new Size(230, 28),
                Font = new Font("Segoe UI", 10f),
                UseSystemPasswordChar = isPassword
            };
            parent.Controls.Add(lbl);
            parent.Controls.Add(txt);
            return txt;
        }

        private void OnCreateClicked(object? sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_txtName.Text) ||
                string.IsNullOrWhiteSpace(_txtEmail.Text) ||
                _txtPass.Text.Length < 4)
            {
                _lblError.Text = "Please enter your name, valid email, and password (min 4 chars).";
                return;
            }

            var (success, message, user) = Repository.RegisterUser(
                _txtName.Text, _txtEmail.Text, _txtPhone.Text, _txtPass.Text);

            if (success && user != null)
            {
                RegisteredUser = user;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                _lblError.Text = message;
            }
        }
    }
}
