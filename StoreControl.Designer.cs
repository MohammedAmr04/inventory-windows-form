using System;
using System.Drawing;
using System.Windows.Forms;
using System.Data;
using System.Data.SQLite;

namespace maktaba
{
    public partial class StoreControl : UserControl
    {
        TextBox txtBarcode, txtName, txtBuyPrice, txtSalePrice;
        NumericUpDown numQty;
        DataGridView dgvStore;

        public StoreControl()
        {
            InitializeStoreUI();
            RefreshGrid();
        }

        private void InitializeStoreUI()
        {
            this.RightToLeft = RightToLeft.Yes;
            this.BackColor = Color.White;

            // الحاوية العلوية بنظام الـ Flex (تلقائية الترتيب)
            FlowLayoutPanel pnlInputGrid = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 220,
                Padding = new Padding(20),
                BackColor = StyleHelper.AccentColor,
                FlowDirection = FlowDirection.RightToLeft
            };

            // إنشاء المدخلات باستخدام الـ Component الجاهز
            txtBarcode = CreateModernInput(pnlInputGrid, "الباركود", 250);
            txtName = CreateModernInput(pnlInputGrid, "اسم المنتج", 350);
            txtBuyPrice = CreateModernInput(pnlInputGrid, "سعر الشراء", 180);
            txtSalePrice = CreateModernInput(pnlInputGrid, "سعر البيع", 180);

            // حاوية الكمية (كجزء من الـ Grid)
            Panel pnlQty = new Panel { Width = 150, Height = 65, Margin = new Padding(10) };
            Label lblQty = new Label { Text = "الكمية:", Dock = DockStyle.Top, Height = 25 };
            numQty = new NumericUpDown { Dock = DockStyle.Bottom, Height = 30, Minimum = 1, Maximum = 10000 };
            pnlQty.Controls.AddRange(new Control[] { numQty, lblQty });
            pnlInputGrid.Controls.Add(pnlQty);

            // زر الحفظ
            Button btnSave = new Button { Text = "حفظ في المخزن", Width = 200, Margin = new Padding(10, 30, 10, 0) };
            StyleHelper.ApplyButtonStyle(btnSave);
            btnSave.Click += BtnSave_Click;
            pnlInputGrid.Controls.Add(btnSave);

            // الجدول بتنسيق الـ Padding والمظهر الكلاسيكي
            dgvStore = new DataGridView { Dock = DockStyle.Fill };
            StyleHelper.ApplyGridStyle(dgvStore);

            this.Controls.Add(dgvStore);
            this.Controls.Add(pnlInputGrid);
        }

        // الـ Reusable Component لإنشاء خانات الإدخال بشكل Grid
        private TextBox CreateModernInput(FlowLayoutPanel container, string labelText, int width)
        {
            Panel pnl = new Panel { Width = width, Height = 65, Margin = new Padding(10) };
            Label lbl = new Label { Text = labelText, Dock = DockStyle.Top, Height = 25, Font = new Font("Segoe UI", 9) };
            TextBox txt = new TextBox { Dock = DockStyle.Bottom, Font = new Font("Segoe UI", 11) };

            pnl.Controls.Add(txt);
            pnl.Controls.Add(lbl);
            container.Controls.Add(pnl);
            return txt;
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtBarcode.Text))
            {
                MessageBox.Show("يرجى إدخال اسم المنتج والباركود");
                return;
            }

            if (!double.TryParse(txtBuyPrice.Text, out double buyPrice) || !double.TryParse(txtSalePrice.Text, out double salePrice))
            {
                MessageBox.Show("يرجى إدخال أسعار صحيحة");
                return;
            }

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = @"INSERT INTO Products (Barcode, ProductName, BuyPrice, SalePrice, StockQty) 
                                   VALUES (@barcode, @name, @buy, @sale, @qty)
                                   ON CONFLICT(Barcode) DO UPDATE SET 
                                   StockQty = StockQty + excluded.StockQty,
                                   BuyPrice = excluded.BuyPrice,
                                   SalePrice = excluded.SalePrice;";

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@barcode", txtBarcode.Text);
                        cmd.Parameters.AddWithValue("@name", txtName.Text);
                        cmd.Parameters.AddWithValue("@buy", buyPrice);
                        cmd.Parameters.AddWithValue("@sale", salePrice);
                        cmd.Parameters.AddWithValue("@qty", (int)numQty.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
                RefreshGrid();
                ClearInputs();
                MessageBox.Show("تمت العملية بنجاح");
            }
            catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message); }
        }

        private void RefreshGrid()
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                string sql = "SELECT Barcode, ProductName, SalePrice, StockQty FROM Products ORDER BY ID DESC";
                using (var da = new SQLiteDataAdapter(sql, conn))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvStore.DataSource = dt;

                    dgvStore.Columns[0].HeaderText = "الباركود";
                    dgvStore.Columns[1].HeaderText = "اسم المنتج";
                    dgvStore.Columns[2].HeaderText = "سعر البيع";
                    dgvStore.Columns[3].HeaderText = "المخزون";
                }
            }
        }

        private void ClearInputs()
        {
            txtBarcode.Clear(); txtName.Clear();
            txtBuyPrice.Clear(); txtSalePrice.Clear();
            numQty.Value = 1; txtBarcode.Focus();
        }
    }
}