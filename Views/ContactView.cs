using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class ContactView : BasePageView
    {
        private readonly RoundedPanel _card;
        private readonly Label _lblInfo;
        private readonly TextBox _txtName;
        private readonly TextBox _txtEmail;
        private readonly TextBox _txtMsg;

        public ContactView() : base(ThemePalette.CreamBg)
        {
            EnableVerticalAutoScroll();

            _card = new RoundedPanel
            {
                Size = new Size(640, 440),
                CornerRadius = 16,
                FillColor = Color.White,
                BorderColor = ThemePalette.BorderSubtle
            };

            var lblTitle = new Label
            {
                Text = "Contact CafeBrew",
                Font = new Font("Georgia", 20f, FontStyle.Bold),
                ForeColor = ThemePalette.TextDark,
                Location = new Point(36, 28),
                Size = new Size(400, 36)
            };

            _lblInfo = new Label
            {
                Text = "Have a catering request, bean wholesale inquiry, or feedback? Send us a message directly.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(36, 68),
                Size = new Size(560, 28)
            };

            _txtName = new TextBox { Location = new Point(36, 114), Size = new Size(560, 30), Font = new Font("Segoe UI", 10f), PlaceholderText = "Your Full Name" };
            _txtEmail = new TextBox { Location = new Point(36, 160), Size = new Size(560, 30), Font = new Font("Segoe UI", 10f), PlaceholderText = "Your Email Address" };
            _txtMsg = new TextBox { Location = new Point(36, 206), Size = new Size(560, 120), Font = new Font("Segoe UI", 10f), Multiline = true, ScrollBars = ScrollBars.Vertical, PlaceholderText = "Write your message here..." };

            var btnSend = new RoundedButton
            {
                Text = "SEND MESSAGE",
                Location = new Point(36, 350),
                Size = new Size(188, 42),
                CornerRadius = 21,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnSend.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtName.Text) || string.IsNullOrWhiteSpace(_txtMsg.Text))
                {
                    MessageBox.Show("Please enter your name and message.", "CafeBrew");
                    return;
                }
                MessageBox.Show("Thank you! Your message has been sent to the CafeBrew team.", "Message Sent");
                _txtName.Clear();
                _txtEmail.Clear();
                _txtMsg.Clear();
            };

            _card.Controls.AddRange(new Control[] { lblTitle, _lblInfo, _txtName, _txtEmail, _txtMsg, btnSend });
            Controls.Add(_card);

            Resize += (s, e) => CenterCard();
            HandleCreated += (s, e) => CenterCard();
        }

        public override void OnViewActivated()
        {
            base.OnViewActivated();
            CenterCard();
        }

        private void CenterCard()
        {
            if (ClientSize.Width < 200) return;

            int cardW = Math.Min(640, Math.Max(420, ClientSize.Width - 48));
            int innerW = cardW - 72;
            _card.Width = cardW;
            _lblInfo.Width = innerW;
            _txtName.Width = innerW;
            _txtEmail.Width = innerW;
            _txtMsg.Width = innerW;

            int baseY = Math.Max(30, (ClientSize.Height - _card.Height) / 2);
            int totalH = baseY + _card.Height + 36;
            int maxScrollY = Math.Max(0, totalH - ClientSize.Height);
            int scrollY = Math.Clamp(-AutoScrollPosition.Y, 0, maxScrollY);

            _card.Location = new Point(
                Math.Max(24, (ClientSize.Width - _card.Width) / 2),
                baseY - scrollY);
            AutoScrollMinSize = new Size(0, totalH);
        }
    }
}
