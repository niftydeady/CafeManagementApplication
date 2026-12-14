using CafeApplication.UI;

namespace CafeApplication.Views
{
    public class ContactView : BasePageView
    {
        private readonly RoundedPanel _card;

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

            var lblInfo = new Label
            {
                Text = "Have a catering request, bean wholesale inquiry, or feedback? Send us a message directly.",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = ThemePalette.TextMuted,
                Location = new Point(36, 68),
                Size = new Size(560, 24)
            };

            var txtName = new TextBox { Location = new Point(36, 114), Size = new Size(560, 30), Font = new Font("Segoe UI", 10f), PlaceholderText = "Your Full Name" };
            var txtEmail = new TextBox { Location = new Point(36, 160), Size = new Size(560, 30), Font = new Font("Segoe UI", 10f), PlaceholderText = "Your Email Address" };
            var txtMsg = new TextBox { Location = new Point(36, 206), Size = new Size(560, 120), Font = new Font("Segoe UI", 10f), Multiline = true, PlaceholderText = "Write your message here..." };

            var btnSend = new RoundedButton
            {
                Text = "SEND MESSAGE",
                Location = new Point(36, 350),
                Size = new Size(180, 40),
                CornerRadius = 8,
                NormalBackColor = ThemePalette.EspressoDark,
                HoverBackColor = ThemePalette.CaramelTitle,
                ForeColor = Color.White
            };
            btnSend.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtMsg.Text))
                {
                    MessageBox.Show("Please enter your name and message.", "CafeBrew");
                    return;
                }
                MessageBox.Show("Thank you! Your message has been sent to the CafeBrew team.", "Message Sent");
                txtName.Clear();
                txtEmail.Clear();
                txtMsg.Clear();
            };

            _card.Controls.AddRange(new Control[] { lblTitle, lblInfo, txtName, txtEmail, txtMsg, btnSend });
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
            int baseY = Math.Max(30, (ClientSize.Height - _card.Height) / 2);
            _card.Location = new Point(
                Math.Max(24, (ClientSize.Width - _card.Width) / 2),
                baseY + AutoScrollPosition.Y);
            AutoScrollMinSize = new Size(0, baseY + _card.Height + 36);
        }
    }
}
