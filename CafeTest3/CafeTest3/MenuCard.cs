using System;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;

namespace CafeTest3
{
    public partial class MenuCard : UserControl
    {
        public event EventHandler AddToBagClicked;

        public MenuCard()
        {
            InitializeComponent();

            // Forward click events so clicking "ADD TO BAG +" notifies the MenuPage
            lblAddToBag.Click += (s, e) => AddToBagClicked?.Invoke(this, e);
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ItemName
        {
            get => lblItemName.Text;
            set => lblItemName.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ItemPrice
        {
            get => lblPrice.Text;
            set => lblPrice.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ItemDescription
        {
            get => lblItemDescription.Text;
            set => lblItemDescription.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ItemTag
        {
            get => lblItemTag.Text;
            set => lblItemTag.Text = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Image ItemImage
        {
            get => picBoxItemImage.Image;
            set => picBoxItemImage.Image = value;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string BadgeText
        {
            get => lblItemBadge.Text;
            set
            {
                lblItemBadge.Text = value;
                lblItemBadge.Visible = !string.IsNullOrWhiteSpace(value);
            }
        }
    }
}