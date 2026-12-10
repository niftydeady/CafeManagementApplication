using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace CafeTest3
{
    public partial class Homepage : Form
    {
        private const string EmailPlaceholder = "Enter your email address...";

        private MenuPage menuPage;
        private Label currentActiveTab;
        private TextBox txtNewsletterEmail;

        // Cached fonts for active/inactive nav tabs (avoids GDI font handle leaks)
        private Font navNormalFont;
        private Font navActiveFont;

        // Pre-scaled background image cache for smooth scrolling
        private sealed class BakedPanelEntry
        {
            public Image SourceImage { get; }
            public Panel Overlay { get; }
            public Color? SolidTint { get; }
            public bool ApplyHeroGradient { get; }
            public bool ApplyCardVignette { get; }

            public BakedPanelEntry(
                Image sourceImage,
                Panel overlay,
                Color? solidTint,
                bool applyHeroGradient,
                bool applyCardVignette)
            {
                SourceImage = sourceImage;
                Overlay = overlay;
                SolidTint = solidTint;
                ApplyHeroGradient = applyHeroGradient;
                ApplyCardVignette = applyCardVignette;
            }
        }

        private readonly Dictionary<Panel, BakedPanelEntry> _bakedPanels = new Dictionary<Panel, BakedPanelEntry>();
        private readonly Dictionary<Panel, Bitmap> _activeBitmaps = new Dictionary<Panel, Bitmap>();
        private FormWindowState _lastWindowState;

        // Smooths scrolling across child controls.
        // If any custom control (like RoundedButton) flickers, comment out this property.
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
                return cp;
            }
        }

        public Homepage()
        {
            InitializeComponent();

            navNormalFont = new Font(lblHome.Font, FontStyle.Bold);
            navActiveFont = new Font(lblHome.Font, FontStyle.Bold | FontStyle.Underline);

            ApplyPerformanceAndLayoutFixes();
            ApplyDesignPolishAndWiring();
            SetActiveTab(lblHome);
        }

        private void ApplyPerformanceAndLayoutFixes()
        {
            _lastWindowState = WindowState;

            // 1. Fix container docking and column layouts
            SuspendLayout();
            pnlPageContainer.SuspendLayout();
            pnlHomeContent.SuspendLayout();

            pnlPageContainer.Anchor = AnchorStyles.None;
            pnlPageContainer.Dock = DockStyle.Fill;
            pnlPageContainer.BringToFront(); // Stays cleanly below panelNavigation (Dock = Top)

            // Fix tblExploreOurMenu1 (4 equal 25% columns, removes blank column 3)
            tblExploreOurMenu1.SuspendLayout();
            tblExploreOurMenu1.Anchor = AnchorStyles.Top;
            tblExploreOurMenu1.SetColumn(pnlTableMenu1, 0);
            tblExploreOurMenu1.SetColumn(pnlTableMenu2, 1);
            tblExploreOurMenu1.SetColumn(pnlTableMenu3, 2);
            tblExploreOurMenu1.SetColumn(pnlTableMenu4, 3);
            SetEqualColumns(tblExploreOurMenu1, 4);
            tblExploreOurMenu1.ResumeLayout(true);

            // Equal columns for newsletter highlights and footer
            tblNewsLetter.Anchor = AnchorStyles.Top;
            SetEqualColumns(tblNewsLetter, 4);

            tblFooter.Anchor = AnchorStyles.Top;
            SetEqualColumns(tblFooter, 4);

            // Subtle warm tone shift on Menu section so it naturally separates from Our Story
            pnlHomeMenu.BackColor = Color.FromArgb(247, 242, 235);

            // Make menu card overlays fill their cards cleanly
            Panel[] menuOverlays = { pnlTabMenuOverlay1, pnlTabMenuOverlay2, pnlTabMenuOverlay3, pnlTabMenuOverlay4 };
            foreach (Panel overlay in menuOverlays)
            {
                if (overlay != null)
                {
                    overlay.Dock = DockStyle.Fill;
                }
            }

            pnlHomeContent.ResumeLayout(true);
            pnlPageContainer.ResumeLayout(true);
            ResumeLayout(true);

            // 2. Enable DoubleBuffered on all panels, tables, and picture boxes
            EnableDoubleBufferingRecursive(this);

            // 3. Register background panels (bakes hero gradient & smooth card vignettes once)
            RegisterBakedPanel(pnlHero, overlay: null, applyHeroGradient: true, applyCardVignette: false);
            RegisterBakedPanel(pnlBGNewsLeafDesign, overlay: null, applyHeroGradient: false, applyCardVignette: false);
            RegisterBakedPanel(pnlTableMenu1, pnlTabMenuOverlay1, applyHeroGradient: false, applyCardVignette: true);
            RegisterBakedPanel(pnlTableMenu2, pnlTabMenuOverlay2, applyHeroGradient: false, applyCardVignette: true);
            RegisterBakedPanel(pnlTableMenu3, pnlTabMenuOverlay3, applyHeroGradient: false, applyCardVignette: true);
            RegisterBakedPanel(pnlTableMenu4, pnlTabMenuOverlay4, applyHeroGradient: false, applyCardVignette: true);

            // 4. Layout, center, and bake once loaded and whenever resized/maximized
            Load += (_, _) => RefreshLayoutAndImages();

            ResizeEnd += (_, _) => RefreshLayoutAndImages();

            SizeChanged += (_, _) =>
            {
                LayoutNavigationBar();

                if (WindowState != _lastWindowState)
                {
                    _lastWindowState = WindowState;
                    RefreshLayoutAndImages();
                }
            };

            FormClosed += (_, _) =>
            {
                DisposeBakedImages();
                navNormalFont?.Dispose();
                navActiveFont?.Dispose();
            };
        }

        private void ApplyDesignPolishAndWiring()
        {
            // Natural hand cursors across all interactive buttons and icons
            Control[] clickableControls =
            {
                MainLogo, lblLogoName, shoppingBagIcon,
                roundedBtnOrderNow, appCloseBtn,
                roundedBtnOrderNowTwo, roundedBtnViewMore,
                roundedBtnLearnMore, roundedBtnSubscribe,
                roundedbtnViewLocations,
                lblFooterLinkAboutUs, lblLinkFooterMenu,
                lblFooterLinkLocations, lblFooterLinkOrderOnline, lblFooterLinkContact
            };

            foreach (Control ctrl in clickableControls)
            {
                if (ctrl != null)
                {
                    ctrl.Cursor = Cursors.Hand;
                }
            }

            // Fill in missing button & icon actions so every CTA feels alive
            roundedBtnViewMore.Click += (_, _) => NavigateToMenu();
            roundedBtnLearnMore.Click += lblAboutUs_Click;
            shoppingBagIcon.Click += (_, _) => NavigateToMenu();
            roundedBtnSubscribe.Click += RoundedBtnSubscribe_Click;

            // Make all 4 menu cards + their labels clickable with subtle hover feedback
            WireMenuCard(pnlTableMenu1, pnlTabMenuOverlay1);
            WireMenuCard(pnlTableMenu2, pnlTabMenuOverlay2);
            WireMenuCard(pnlTableMenu3, pnlTabMenuOverlay3);
            WireMenuCard(pnlTableMenu4, pnlTabMenuOverlay4);

            // Turn roundedBtnEnterEmail into a real, typeable rounded email input
            SetupNewsletterInput();

            // Subtle hover highlight on primary buttons
            WireButtonHover(roundedBtnOrderNow, Color.FromArgb(209, 192, 172), Color.FromArgb(228, 214, 196));
            WireButtonHover(roundedBtnOrderNowTwo, Color.FromArgb(209, 192, 172), Color.FromArgb(228, 214, 196));
            WireButtonHover(roundedBtnLearnMore, Color.FromArgb(34, 24, 18), Color.FromArgb(62, 45, 34));
            WireButtonHover(roundedBtnViewMore, Color.Transparent, Color.FromArgb(60, 209, 192, 172));
            WireButtonHover(appCloseBtn, Color.Tan, Color.FromArgb(196, 154, 108));
        }

        private void SetupNewsletterInput()
        {
            if (roundedBtnEnterEmail == null || roundedBtnEnterEmail.Parent == null)
            {
                return;
            }

            Color inputBg = roundedBtnEnterEmail.BackColor.A == 255
                ? roundedBtnEnterEmail.BackColor
                : Color.FromArgb(248, 244, 238);

            roundedBtnEnterEmail.BackColor = inputBg;
            roundedBtnEnterEmail.Text = string.Empty;
            roundedBtnEnterEmail.TabStop = false;
            roundedBtnEnterEmail.Cursor = Cursors.IBeam;

            txtNewsletterEmail = new TextBox
            {
                BorderStyle = BorderStyle.None,
                BackColor = inputBg,
                ForeColor = Color.FromArgb(120, 105, 92),
                Font = new Font("Segoe UI", 10F, FontStyle.Regular),
                Text = EmailPlaceholder
            };

            txtNewsletterEmail.Enter += (_, _) =>
            {
                if (txtNewsletterEmail.Text == EmailPlaceholder)
                {
                    txtNewsletterEmail.Text = string.Empty;
                    txtNewsletterEmail.ForeColor = Color.FromArgb(34, 24, 18);
                }
            };

            txtNewsletterEmail.Leave += (_, _) =>
            {
                if (string.IsNullOrWhiteSpace(txtNewsletterEmail.Text))
                {
                    txtNewsletterEmail.Text = EmailPlaceholder;
                    txtNewsletterEmail.ForeColor = Color.FromArgb(120, 105, 92);
                }
            };

            txtNewsletterEmail.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    RoundedBtnSubscribe_Click(roundedBtnSubscribe, EventArgs.Empty);
                }
            };

            roundedBtnEnterEmail.Click += (_, _) => txtNewsletterEmail.Focus();
            roundedBtnEnterEmail.Parent.Controls.Add(txtNewsletterEmail);
            txtNewsletterEmail.BringToFront();
        }

        private void SyncNewsletterInputBounds()
        {
            if (txtNewsletterEmail == null || roundedBtnEnterEmail == null)
            {
                return;
            }

            int padX = 14;
            int textHeight = txtNewsletterEmail.PreferredHeight;
            txtNewsletterEmail.SetBounds(
                roundedBtnEnterEmail.Left + padX,
                roundedBtnEnterEmail.Top + Math.Max(2, (roundedBtnEnterEmail.Height - textHeight) / 2),
                Math.Max(60, roundedBtnEnterEmail.Width - (padX * 2)),
                textHeight);
            txtNewsletterEmail.BringToFront();
        }

        private void RoundedBtnSubscribe_Click(object sender, EventArgs e)
        {
            string email = txtNewsletterEmail?.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(email) || email == EmailPlaceholder || !email.Contains("@") || !email.Contains("."))
            {
                MessageBox.Show(
                    "Please enter a valid email address to subscribe to CafeBrew updates.",
                    "Newsletter",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                txtNewsletterEmail?.Focus();
                return;
            }

            MessageBox.Show(
                $"Thanks for subscribing, {email}! Watch your inbox for fresh roasts and seasonal offers.",
                "Subscribed to CafeBrew",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);

            if (txtNewsletterEmail != null)
            {
                txtNewsletterEmail.Text = EmailPlaceholder;
                txtNewsletterEmail.ForeColor = Color.FromArgb(120, 105, 92);
            }
        }

        private void WireMenuCard(Panel card, Panel overlay)
        {
            if (card == null)
            {
                return;
            }

            Label viewAllLabel = overlay?.Controls
                .OfType<Label>()
                .FirstOrDefault(l => l.Text.IndexOf("view", StringComparison.OrdinalIgnoreCase) >= 0);

            void OnEnter(object s, EventArgs e)
            {
                if (viewAllLabel != null)
                {
                    viewAllLabel.ForeColor = Color.White;
                }
            }

            void OnLeave(object s, EventArgs e)
            {
                if (viewAllLabel != null && !card.ClientRectangle.Contains(card.PointToClient(Cursor.Position)))
                {
                    viewAllLabel.ForeColor = Color.FromArgb(209, 192, 172);
                }
            }

            void OnClick(object s, EventArgs e) => NavigateToMenu();

            card.Cursor = Cursors.Hand;
            card.Click += OnClick;
            card.MouseEnter += OnEnter;
            card.MouseLeave += OnLeave;

            if (overlay != null)
            {
                overlay.Cursor = Cursors.Hand;
                overlay.Click += OnClick;
                overlay.MouseEnter += OnEnter;
                overlay.MouseLeave += OnLeave;

                foreach (Control child in overlay.Controls)
                {
                    child.Cursor = Cursors.Hand;
                    child.Click += OnClick;
                    child.MouseEnter += OnEnter;
                    child.MouseLeave += OnLeave;
                }
            }
        }

        private static void WireButtonHover(Button btn, Color normalColor, Color hoverColor)
        {
            if (btn == null)
            {
                return;
            }

            btn.MouseEnter += (_, _) => btn.BackColor = hoverColor;
            btn.MouseLeave += (_, _) => btn.BackColor = normalColor;
        }

        private void RefreshLayoutAndImages()
        {
            SuspendLayout();
            pnlHomeContent.SuspendLayout();

            SyncContentWidth();
            StackSectionsSeamlessly();
            CenterAllDesigns();

            pnlHomeContent.ResumeLayout(true);
            ResumeLayout(true);

            RebuildBakedImages();
        }

        private void SyncContentWidth()
        {
            int targetWidth = pnlPageContainer.ClientSize.Width;
            if (pnlPageContainer.VerticalScroll.Visible)
            {
                targetWidth -= SystemInformation.VerticalScrollBarWidth;
            }

            if (targetWidth <= 0)
            {
                return;
            }

            if (pnlHomeContent.Width != targetWidth)
            {
                pnlHomeContent.Width = targetWidth;
            }

            foreach (Control section in pnlHomeContent.Controls)
            {
                if (section is Panel)
                {
                    section.Left = 0;
                    section.Width = targetWidth;
                }
            }

            if (menuPage != null && menuPage.Width != targetWidth)
            {
                menuPage.Width = targetWidth;
            }
        }

        // Eliminates vertical gaps, overlaps, and trailing dead scroll space between page sections
        private void StackSectionsSeamlessly()
        {
            Panel[] orderedSections = { pnlHero, pnlStory, pnlHomeMenu, pnlNewsLetter, pnlFooter };
            int currentY = 0;

            foreach (Panel section in orderedSections)
            {
                if (section != null && section.Visible)
                {
                    section.Top = currentY;
                    currentY += section.Height;
                }
            }

            if (currentY > 0)
            {
                pnlHomeContent.Height = currentY;
            }
        }

        private void CenterAllDesigns()
        {
            // 1. Top Navigation Bar (vertically aligned & evenly spaced)
            LayoutNavigationBar();

            // 2. Hero Section (centered horizontally AND vertically to remove dead bottom gap)
            CenterControlsByRow(pnlHero);
            CenterContentVertically(pnlHero);

            // 3. Our Story Section (fixes text overlap, aligns text vertically with photo, centers group)
            PolishStorySection();

            // 4. Explore Our Menu Section (balanced heading + 4-card grid spacing)
            PolishHomeMenuSection();

            // 5. Newsletter & Features Section
            if (pnlBGNewsLeafDesign != null && pnlBGNewsLeafDesign.Parent != null)
            {
                pnlBGNewsLeafDesign.Left = 0;
                pnlBGNewsLeafDesign.Width = pnlBGNewsLeafDesign.Parent.ClientSize.Width;
                CenterControlsByRow(pnlBGNewsLeafDesign, typeof(TableLayoutPanel), typeof(TextBox));
                SyncNewsletterInputBounds();
            }

            CenterTableInParent(tblNewsLetter, maxWidth: 1080, horizontalPadding: 80);
            CenterControlsByRow(pnlTabNewsLetterOverlay1);
            CenterControlsByRow(pnlTabNewsLetterOverlay2);
            CenterControlsByRow(pnlTabNewsLetterOverlay3);
            CenterControlsByRow(pnlTabNewsLetterOverlay4);

            // 6. Footer Section
            CenterTableInParent(tblFooter, maxWidth: 1140, horizontalPadding: 60);
            CenterControlsByRow(pnlFooter1);
            CenterControlsByRow(pnlFooter2);
            CenterControlsByRow(pnlFooter3);
            CenterControlsByRow(pnlFooter4);
        }

        private void LayoutNavigationBar()
        {
            if (panelNavigation == null)
            {
                return;
            }

            int navHeight = panelNavigation.ClientSize.Height;
            int navWidth = panelNavigation.ClientSize.Width;

            // Adjust this value to move all ribbon buttons/links further down (higher = lower)
            const int verticalOffset = 6;

            int GetTop(Control ctrl, int offset) =>
                Math.Max(0, Math.Min(navHeight - ctrl.Height, ((navHeight - ctrl.Height) / 2) + offset));

            // Left cluster: Logo + Brand Name
            MainLogo.Left = 14;
            MainLogo.Top = (navHeight - MainLogo.Height) / 2;

            lblLogoName.Left = MainLogo.Right + 6;
            lblLogoName.Top = GetTop(lblLogoName, verticalOffset);

            // Right cluster: Order Now, Bag Icon, Exit button
            int rightCursor = navWidth - 18;

            appCloseBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            appCloseBtn.Left = rightCursor - appCloseBtn.Width;
            appCloseBtn.Top = GetTop(appCloseBtn, verticalOffset);
            rightCursor = appCloseBtn.Left - 14;

            shoppingBagIcon.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            shoppingBagIcon.Left = rightCursor - shoppingBagIcon.Width;
            shoppingBagIcon.Top = GetTop(shoppingBagIcon, verticalOffset);
            rightCursor = shoppingBagIcon.Left - 14;

            roundedBtnOrderNow.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            roundedBtnOrderNow.Left = rightCursor - roundedBtnOrderNow.Width;
            roundedBtnOrderNow.Top = GetTop(roundedBtnOrderNow, verticalOffset);

            // Center cluster: Nav links (GrowAndShrink fixes the 90px Designer height bug)
            if (flowLayoutPanelNavigation != null)
            {
                flowLayoutPanelNavigation.SuspendLayout();
                flowLayoutPanelNavigation.WrapContents = false;
                flowLayoutPanelNavigation.AutoSize = true;
                flowLayoutPanelNavigation.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                flowLayoutPanelNavigation.Padding = Padding.Empty;
                flowLayoutPanelNavigation.ResumeLayout(true);

                Size preferred = flowLayoutPanelNavigation.GetPreferredSize(Size.Empty);
                flowLayoutPanelNavigation.Size = preferred;

                int leftBound = lblLogoName.Right + 20;
                int rightBound = roundedBtnOrderNow.Left - 20;
                int linksWidth = flowLayoutPanelNavigation.Width;

                int idealLeft = (navWidth - linksWidth) / 2;
                if (idealLeft < leftBound || idealLeft + linksWidth > rightBound)
                {
                    int available = rightBound - leftBound;
                    idealLeft = leftBound + Math.Max(0, (available - linksWidth) / 2);
                }

                flowLayoutPanelNavigation.Anchor = AnchorStyles.Top;
                flowLayoutPanelNavigation.Left = idealLeft;
                flowLayoutPanelNavigation.Top = GetTop(flowLayoutPanelNavigation, verticalOffset);
            }
        }

        private void PolishStorySection()
        {
            if (pnlStory == null || picStoryBox == null)
            {
                return;
            }

            const int columnGap = 48;

            // Arrange right-column text with clean vertical rhythm (eliminates lblSubStory2/button overlap)
            int textX = picStoryBox.Right + columnGap;
            lblOurStory.Left = textX;
            lblSubStory.Left = textX;
            lblSubStory2.Left = textX;
            roundedBtnLearnMore.Left = textX;

            lblOurStory.Top = 0;
            lblSubStory.Top = lblOurStory.Bottom + 10;
            lblSubStory2.Top = lblSubStory.Bottom + 14;
            roundedBtnLearnMore.Top = lblSubStory2.Bottom + 16;

            // Vertically center both the photo and the text stack inside pnlStory
            picStoryBox.Top = Math.Max(20, (pnlStory.ClientSize.Height - picStoryBox.Height) / 2);

            int textBlockHeight = roundedBtnLearnMore.Bottom - lblOurStory.Top;
            int textStartY = Math.Max(20, (pnlStory.ClientSize.Height - textBlockHeight) / 2);

            lblOurStory.Top += textStartY;
            lblSubStory.Top += textStartY;
            lblSubStory2.Top += textStartY;
            roundedBtnLearnMore.Top += textStartY;

            // Horizontally center the entire photo + story block
            CenterControlGroup(pnlStory);
        }

        private void PolishHomeMenuSection()
        {
            if (pnlHomeMenu == null)
            {
                return;
            }

            CenterSingleControl(lblHomeMenu, pnlHomeMenu);
            lblHomeMenu.Top = 28;

            CenterTableInParent(tblExploreOurMenu1, maxWidth: 1080, horizontalPadding: 80);
            tblExploreOurMenu1.Top = lblHomeMenu.Bottom + 18;

            // Keep balanced bottom breathing room below the cards
            int desiredMenuHeight = tblExploreOurMenu1.Bottom + 36;
            if (pnlHomeMenu.Height < desiredMenuHeight)
            {
                pnlHomeMenu.Height = desiredMenuHeight;
                StackSectionsSeamlessly();
            }

            PositionMenuCardLabels(pnlTabMenuOverlay1);
            PositionMenuCardLabels(pnlTabMenuOverlay2);
            PositionMenuCardLabels(pnlTabMenuOverlay3);
            PositionMenuCardLabels(pnlTabMenuOverlay4);
        }

        private static void PositionMenuCardLabels(Panel overlay)
        {
            if (overlay == null)
            {
                return;
            }

            int width = overlay.ClientSize.Width;
            int height = overlay.ClientSize.Height;

            Label viewAllLabel = null;
            Label titleLabel = null;

            foreach (Label lbl in overlay.Controls.OfType<Label>())
            {
                if (lbl.Text.IndexOf("view", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    viewAllLabel = lbl;
                }
                else
                {
                    titleLabel = lbl;
                }
            }

            if (viewAllLabel != null)
            {
                viewAllLabel.AutoSize = false;
                viewAllLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                viewAllLabel.SetBounds(0, Math.Max(0, height - 38), width, 24);
                viewAllLabel.TextAlign = ContentAlignment.MiddleCenter;
            }

            if (titleLabel != null)
            {
                titleLabel.AutoSize = false;
                titleLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                titleLabel.SetBounds(0, Math.Max(0, height - 68), width, 28);
                titleLabel.TextAlign = ContentAlignment.MiddleCenter;
            }
        }

        private static void CenterContentVertically(Control container)
        {
            if (container == null || container.Controls.Count == 0)
            {
                return;
            }

            List<Control> children = container.Controls
                .Cast<Control>()
                .Where(c => c.Visible && c.Dock == DockStyle.None)
                .ToList();

            if (children.Count == 0)
            {
                return;
            }

            int minTop = children.Min(c => c.Top);
            int maxBottom = children.Max(c => c.Bottom);
            int contentHeight = maxBottom - minTop;
            int targetTop = Math.Max(20, (container.ClientSize.Height - contentHeight) / 2);
            int deltaY = targetTop - minTop;

            foreach (Control child in children)
            {
                child.Top += deltaY;
            }
        }

        private static void CenterSingleControl(Control control, Control parent)
        {
            if (control == null || parent == null)
            {
                return;
            }

            control.Anchor = AnchorStyles.Top;
            if (control is Label lbl)
            {
                lbl.TextAlign = ContentAlignment.MiddleCenter;
            }

            control.Left = Math.Max(0, (parent.ClientSize.Width - control.Width) / 2);
        }

        private static void CenterTableInParent(TableLayoutPanel table, int maxWidth, int horizontalPadding)
        {
            if (table == null || table.Parent == null)
            {
                return;
            }

            int parentWidth = table.Parent.ClientSize.Width;
            int targetWidth = Math.Min(maxWidth, Math.Max(400, parentWidth - horizontalPadding));
            table.Anchor = AnchorStyles.Top;
            table.Width = Math.Min(targetWidth, parentWidth);
            table.Left = Math.Max(0, (parentWidth - table.Width) / 2);
        }

        private static void CenterControlGroup(Control container)
        {
            if (container == null || container.Controls.Count == 0)
            {
                return;
            }

            List<Control> children = container.Controls.Cast<Control>().Where(c => c.Visible).ToList();
            if (children.Count == 0)
            {
                return;
            }

            int minLeft = children.Min(c => c.Left);
            int maxRight = children.Max(c => c.Right);
            int groupWidth = maxRight - minLeft;
            int targetStart = Math.Max(16, (container.ClientSize.Width - groupWidth) / 2);
            int deltaX = targetStart - minLeft;

            foreach (Control child in children)
            {
                child.Anchor = AnchorStyles.Top;
                child.Left += deltaX;
            }
        }

        private static void CenterControlsByRow(Control container, params Type[] skipTypes)
        {
            if (container == null || container.Controls.Count == 0)
            {
                return;
            }

            List<Control> children = container.Controls
                .Cast<Control>()
                .Where(c => c.Visible && c.Dock == DockStyle.None && !skipTypes.Any(t => t.IsInstanceOfType(c)))
                .OrderBy(c => c.Top)
                .ThenBy(c => c.Left)
                .ToList();

            var rows = new List<List<Control>>();

            foreach (Control ctrl in children)
            {
                List<Control> matchingRow = null;

                foreach (List<Control> row in rows)
                {
                    bool sharesVerticalBand = row.Any(other =>
                    {
                        int overlapY = Math.Min(ctrl.Bottom, other.Bottom) - Math.Max(ctrl.Top, other.Top);
                        int minHeight = Math.Max(1, Math.Min(ctrl.Height, other.Height));
                        bool distinctHorizontally = ctrl.Right <= other.Left + 4 || other.Right <= ctrl.Left + 4;
                        return overlapY > minHeight / 3 && distinctHorizontally;
                    });

                    if (sharesVerticalBand)
                    {
                        matchingRow = row;
                        break;
                    }
                }

                if (matchingRow != null)
                {
                    matchingRow.Add(ctrl);
                }
                else
                {
                    rows.Add(new List<Control> { ctrl });
                }
            }

            int containerWidth = container.ClientSize.Width;

            foreach (List<Control> row in rows)
            {
                if (row.Count == 1 && row[0] is Label singleLabel)
                {
                    singleLabel.TextAlign = ContentAlignment.MiddleCenter;
                    if (!singleLabel.AutoSize && singleLabel.Width > containerWidth - 16)
                    {
                        singleLabel.Width = Math.Max(50, containerWidth - 16);
                    }
                }

                int rowMinLeft = row.Min(c => c.Left);
                int rowMaxRight = row.Max(c => c.Right);
                int rowWidth = rowMaxRight - rowMinLeft;
                int targetStart = Math.Max(0, (containerWidth - rowWidth) / 2);
                int deltaX = targetStart - rowMinLeft;

                foreach (Control ctrl in row)
                {
                    ctrl.Anchor = AnchorStyles.Top;
                    ctrl.Left += deltaX;
                }
            }
        }

        private static void SetEqualColumns(TableLayoutPanel table, int columnCount)
        {
            if (table == null)
            {
                return;
            }

            table.ColumnCount = columnCount;
            table.ColumnStyles.Clear();
            float percent = 100F / columnCount;

            for (int i = 0; i < columnCount; i++)
            {
                table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, percent));
            }
        }

        private void RegisterBakedPanel(Panel panel, Panel overlay, bool applyHeroGradient, bool applyCardVignette)
        {
            if (panel == null || panel.BackgroundImage == null)
            {
                return;
            }

            Color? solidTint = null;
            if (overlay != null && overlay.BackColor.A > 0 && overlay.BackColor.A < 255)
            {
                solidTint = overlay.BackColor;
                overlay.BackColor = Color.Transparent; // Removes expensive per-frame alpha blending
            }

            _bakedPanels[panel] = new BakedPanelEntry(
                panel.BackgroundImage,
                overlay,
                solidTint,
                applyHeroGradient,
                applyCardVignette);
        }

        private void RebuildBakedImages()
        {
            foreach (KeyValuePair<Panel, BakedPanelEntry> pair in _bakedPanels)
            {
                Panel panel = pair.Key;
                BakedPanelEntry entry = pair.Value;

                Size targetSize = panel.ClientSize;
                if (targetSize.Width <= 0 || targetSize.Height <= 0)
                {
                    continue;
                }

                if (_activeBitmaps.TryGetValue(panel, out Bitmap existing) && existing.Size == targetSize)
                {
                    continue;
                }

                Rectangle? tintBounds = entry.Overlay != null ? entry.Overlay.Bounds : (Rectangle?)null;
                Bitmap baked = CreatePreScaledBitmap(
                    entry.SourceImage,
                    targetSize,
                    entry.SolidTint,
                    tintBounds,
                    entry.ApplyHeroGradient,
                    entry.ApplyCardVignette);

                panel.BackgroundImageLayout = ImageLayout.None;
                panel.BackgroundImage = baked;

                if (_activeBitmaps.TryGetValue(panel, out Bitmap oldBmp))
                {
                    oldBmp.Dispose();
                }

                _activeBitmaps[panel] = baked;
            }
        }

        private void DisposeBakedImages()
        {
            foreach (Bitmap bmp in _activeBitmaps.Values)
            {
                bmp.Dispose();
            }

            _activeBitmaps.Clear();
        }

        private static Bitmap CreatePreScaledBitmap(
            Image source,
            Size targetSize,
            Color? solidTint,
            Rectangle? tintBounds,
            bool applyHeroGradient,
            bool applyCardVignette)
        {
            // Format32bppPArgb is the fastest pixel format for WinForms GDI+ blitting
            var bmp = new Bitmap(targetSize.Width, targetSize.Height, PixelFormat.Format32bppPArgb);
            var fullRect = new Rectangle(Point.Empty, targetSize);

            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.CompositingQuality = CompositingQuality.HighSpeed;

                // Cover-crop scaling prevents photos from looking stretched or squished
                Rectangle srcRect = GetCoverSourceRectangle(source.Size, targetSize);
                g.DrawImage(source, fullRect, srcRect, GraphicsUnit.Pixel);

                if (applyHeroGradient)
                {
                    using (var gradientBrush = new LinearGradientBrush(fullRect, Color.Transparent, Color.Transparent, 0f))
                    {
                        gradientBrush.InterpolationColors = new ColorBlend
                        {
                            Colors = new[]
                            {
                                Color.FromArgb(105, 20, 14, 10),
                                Color.FromArgb(175, 20, 14, 10),
                                Color.FromArgb(105, 20, 14, 10)
                            },
                            Positions = new[] { 0f, 0.5f, 1f }
                        };

                        g.FillRectangle(gradientBrush, fullRect);
                    }
                }

                if (applyCardVignette)
                {
                    // Natural bottom-weighted gradient lets food/coffee photography shine at top while text stays crisp
                    using (var cardBrush = new LinearGradientBrush(fullRect, Color.Transparent, Color.Transparent, 90f))
                    {
                        cardBrush.InterpolationColors = new ColorBlend
                        {
                            Colors = new[]
                            {
                                Color.FromArgb(25, 20, 14, 10),
                                Color.FromArgb(75, 20, 14, 10),
                                Color.FromArgb(215, 20, 14, 10)
                            },
                            Positions = new[] { 0f, 0.55f, 1f }
                        };

                        g.FillRectangle(cardBrush, fullRect);
                    }
                }
                else if (solidTint.HasValue)
                {
                    Rectangle rect = tintBounds ?? fullRect;
                    using (var tintBrush = new SolidBrush(solidTint.Value))
                    {
                        g.FillRectangle(tintBrush, rect);
                    }
                }
            }

            return bmp;
        }

        // Aspect-ratio-preserving "cover" crop (like CSS background-size: cover)
        private static Rectangle GetCoverSourceRectangle(Size sourceSize, Size targetSize)
        {
            float sourceRatio = (float)sourceSize.Width / sourceSize.Height;
            float targetRatio = (float)targetSize.Width / targetSize.Height;

            if (sourceRatio > targetRatio)
            {
                int cropWidth = (int)Math.Round(sourceSize.Height * targetRatio);
                int x = (sourceSize.Width - cropWidth) / 2;
                return new Rectangle(x, 0, cropWidth, sourceSize.Height);
            }
            else
            {
                int cropHeight = (int)Math.Round(sourceSize.Width / targetRatio);
                int y = (sourceSize.Height - cropHeight) / 2;
                return new Rectangle(0, y, sourceSize.Width, cropHeight);
            }
        }

        private static void EnableDoubleBufferingRecursive(Control root)
        {
            PropertyInfo doubleBufferProp = typeof(Control).GetProperty(
                "DoubleBuffered",
                BindingFlags.Instance | BindingFlags.NonPublic);

            if (doubleBufferProp == null)
            {
                return;
            }

            var stack = new Stack<Control>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                Control current = stack.Pop();

                if (current is Panel || current is TableLayoutPanel || current is FlowLayoutPanel || current is PictureBox)
                {
                    doubleBufferProp.SetValue(current, true, null);
                }

                foreach (Control child in current.Controls)
                {
                    stack.Push(child);
                }
            }
        }

        private void NavigateToHome()
        {
            SetActiveTab(lblHome);

            if (menuPage != null)
                menuPage.Visible = false;

            pnlHomeContent.Visible = true;
            pnlPageContainer.AutoScrollPosition = new Point(0, 0);
        }

        private void NavigateToMenu()
        {
            SetActiveTab(lblMENU);

            pnlHomeContent.Visible = false;

            if (menuPage == null)
            {
                menuPage = new MenuPage
                {
                    Width = pnlPageContainer.ClientSize.Width,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                EnableDoubleBufferingRecursive(menuPage);
                pnlPageContainer.Controls.Add(menuPage);
            }

            menuPage.Visible = true;
            menuPage.BringToFront();
            pnlPageContainer.AutoScrollPosition = new Point(0, 0);
        }

        private void SetActiveTab(Label activeLabel)
        {
            currentActiveTab = activeLabel;
            Label[] navLabels = { lblHome, lblAboutUs, lblMENU, lblLocations, lblContact, lblOrderOnline };
            foreach (Label lbl in navLabels)
            {
                lbl.ForeColor = Color.FromArgb(209, 192, 172);
                lbl.Font = navNormalFont;
            }

            activeLabel.ForeColor = Color.White;
            activeLabel.Font = navActiveFont;
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
            NavigateToHome();
        }

        private void lblLogoName_Click(object sender, EventArgs e)
        {
            NavigateToHome();
        }

        private void flowLayoutPanel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void panelNavigation_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblContact_Click(object sender, EventArgs e)
        {
            Contact Contact = new Contact();
            Contact.ShowDialog();
        }

        private void lblHome_Click(object sender, EventArgs e)
        {
            NavigateToHome();
        }

        private void lblOrderOnline_Click(object sender, EventArgs e)
        {
            NavigateToMenu();
        }

        private void roundedBtnOrderNow_Click(object sender, EventArgs e)
        {
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void lblHeadline_Click(object sender, EventArgs e)
        {

        }

        private void lblSubHead_Click(object sender, EventArgs e)
        {

        }

        private void pnlHero_Paint(object sender, PaintEventArgs e)
        {
            // Gradient is pre-baked into pnlHero.BackgroundImage for lag-free scrolling.
        }

        private void lblOurStory_Click(object sender, EventArgs e)
        {

        }

        private void lblSubStory_Click(object sender, EventArgs e)
        {

        }

        private void pnlPageContainer_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblHomeMenu_Click(object sender, EventArgs e)
        {

        }

        private void pnlTableMenu2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblTabViewAll1_Click(object sender, EventArgs e)
        {
            NavigateToMenu();
        }

        private void pnlHomeMenu_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblTblNewsSub1_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void lbltblFreshIngredients_Click(object sender, EventArgs e)
        {

        }

        private void lblFooterSubtitle_Click(object sender, EventArgs e)
        {

        }

        private void lblFooterFindSub_Click(object sender, EventArgs e)
        {

        }

        private void lblAboutUs_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblAboutUs_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl && lbl != currentActiveTab)
                lbl.ForeColor = Color.FromArgb(209, 192, 172);
        }

        private void appCloseBtn_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "Are you sure you want to exit CafeBrew?", "Confirm Exit",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        private void lblAboutUs_Click(object sender, EventArgs e)
        {
            About_us AboutUs = new About_us();
            AboutUs.ShowDialog();
        }

        private void lblLocations_Click(object sender, EventArgs e)
        {
            Location Location = new Location();
            Location.ShowDialog();
        }

        private void roundedBtnOrderNowTwo_Click(object sender, EventArgs e)
        {
            LoginForm loginForm = new LoginForm();
            loginForm.ShowDialog();
        }

        private void lblFooterLinkAboutUs_Click(object sender, EventArgs e)
        {
            About_us AboutUs = new About_us();
            AboutUs.ShowDialog();
        }

        private void lblLinkFooterMenu_Click(object sender, EventArgs e)
        {
            NavigateToMenu();
        }

        private void lblFooterLinkLocations_Click(object sender, EventArgs e)
        {
            Location Location = new Location();
            Location.ShowDialog();
        }

        private void lblFooterLinkContact_Click(object sender, EventArgs e)
        {
            Contact Contact = new Contact();
            Contact.ShowDialog();
        }

        private void lblFooterLinkOrderOnline_Click(object sender, EventArgs e)
        {
            NavigateToMenu();
        }

        private void lblFooterLinkAboutUs_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }

        private void lblFooterLinkAboutUs_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblLinkFooterMenu_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }

        private void lblLinkFooterMenu_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblFooterLinkLocations_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }

        private void lblFooterLinkLocations_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblFooterLinkOrderOnline_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }

        private void lblFooterLinkOrderOnline_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void lblFooterLinkContact_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.SkyBlue;
        }

        private void lblFooterLinkContact_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Label lbl)
                lbl.ForeColor = Color.White;
        }

        private void roundedbtnViewLocations_Click(object sender, EventArgs e)
        {
            Location Location = new Location();
            Location.ShowDialog();
        }

        private void lblMENU_Click(object sender, EventArgs e)
        {
            NavigateToMenu();
        }
    }
}
