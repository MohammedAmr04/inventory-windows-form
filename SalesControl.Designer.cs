using System;
using System.Drawing;
using System.Windows.Forms;
using System.Data;
using System.Data.SQLite;
using System.Drawing.Printing;
using System.Linq;

namespace maktaba
{
    public class SalesControl : UserControl
    {
        private TextBox txtBarcodeSearch, txtNameSearch, txtDiscount, txtPaid;
        private Label lblTotal, lblChange;
        private DataGridView dgvCart;
        private Button btnSave, btnPrint, btnSavePrint;

        public SalesControl()
        {
            InitializeSalesUI();
            SetupNameAutoComplete();
            RegisterEvents();
        }

        private void InitializeSalesUI()
        {
            this.RightToLeft = RightToLeft.Yes;
            this.BackColor = Color.White;
            this.Dock = DockStyle.Fill;

            TableLayoutPanel mainGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75f));
            mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25f));

            Panel leftPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            FlowLayoutPanel searchPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 80, FlowDirection = FlowDirection.RightToLeft };

            txtBarcodeSearch = CreateSearchInput(searchPanel, "الباركود (Enter)", 200);
            txtNameSearch = CreateSearchInput(searchPanel, "اسم المنتج (Enter)", 300);

            dgvCart = new DataGridView { Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0), AllowUserToAddRows = false };
            AddCartColumns();

            leftPanel.Controls.Add(dgvCart);
            leftPanel.Controls.Add(searchPanel);

            Panel rightPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(45, 45, 48), Padding = new Padding(15) };

            btnSavePrint = CreateSideButton(rightPanel, "حفظ وطباعة (F12)", Color.White, Color.Black);
            btnPrint = CreateSideButton(rightPanel, "طباعة فقط", Color.Gray, Color.White);
            btnSave = CreateSideButton(rightPanel, "حفظ (F5)", Color.SeaGreen, Color.White);

            lblChange = CreateStatusLabel(rightPanel, "الباقي: 0.00", 18, Color.White);
            txtPaid = CreateActionInput(rightPanel, "المدفوع");
            txtDiscount = CreateActionInput(rightPanel, "الخصم");
            lblTotal = CreateStatusLabel(rightPanel, "الإجمالي: 0.00", 24, Color.Gold);

            mainGrid.Controls.Add(leftPanel, 0, 0);
            mainGrid.Controls.Add(rightPanel, 1, 0);
            this.Controls.Add(mainGrid);
        }

        private void RegisterEvents()
        {
            // حدث البحث بالباركود
            txtBarcodeSearch.KeyDown += TxtBarcodeSearch_KeyDown;

            // حدث البحث بالاسم (حل مشكلة الـ Enter)
            txtNameSearch.KeyDown += TxtNameSearch_KeyDown;

            // تحديث الحسابات عند تغيير الخصم أو المدفوع
            txtDiscount.TextChanged += (s, e) => CalculateFinalTotal();
            txtPaid.TextChanged += (s, e) => CalculateFinalTotal();

            // أحداث الجدول (حذف أو تعديل كمية)
            dgvCart.CellContentClick += DgvCart_CellContentClick;
            dgvCart.CellValueChanged += (s, e) => {
                if (e.RowIndex >= 0 && dgvCart.Columns[e.ColumnIndex].Name == "qty")
                {
                    UpdateRowSubtotal(dgvCart.Rows[e.RowIndex]);
                    CalculateFinalTotal();
                }
            };

            // أحداث الزراير
            btnSave.Click += (s, e) => SaveInvoice(false);
            btnSavePrint.Click += (s, e) => SaveInvoice(true);
            btnPrint.Click += (s, e) => PrintInvoice();

            // اختصارات الكيبورد العامة
            this.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.F5) SaveInvoice(false);
                if (e.KeyCode == Keys.F12) SaveInvoice(true);
                if (e.KeyCode == Keys.Escape) ResetUI(); // زر Esc لمسح السلة والبدء من جديد
            };
        }

        #region Logic
        private void TxtNameSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !string.IsNullOrWhiteSpace(txtNameSearch.Text))
            {
                AddItemToCart(txtNameSearch.Text, false);
                txtNameSearch.Clear();
                e.SuppressKeyPress = true;
            }
        }

        private void AddItemToCart(string searchValue, bool isBarcode)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = isBarcode ? "SELECT * FROM Products WHERE Barcode = @val" : "SELECT * FROM Products WHERE ProductName = @val";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@val", searchValue);
                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string id = reader["ID"].ToString();
                                string name = reader["ProductName"].ToString();
                                double price = Convert.ToDouble(reader["SalePrice"]);

                                foreach (DataGridViewRow row in dgvCart.Rows)
                                {
                                    if (row.Cells["id"].Value?.ToString() == id)
                                    {
                                        row.Cells["qty"].Value = Convert.ToInt32(row.Cells["qty"].Value) + 1;
                                        UpdateRowSubtotal(row);
                                        CalculateFinalTotal();
                                        return;
                                    }
                                }
                                dgvCart.Rows.Add(id, name, price, 1, price);
                                CalculateFinalTotal();
                            }
                            else { MessageBox.Show("هذا الصنف غير موجود!"); }
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message); }
        }

        private void SaveInvoice(bool printAfterSave)
        {
            if (dgvCart.Rows.Count == 0) { MessageBox.Show("السلة فارغة!"); return; }

            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (var trans = conn.BeginTransaction())
                {
                    try
                    {
                        double finalTotal = Convert.ToDouble(lblTotal.Text);
                        double totalProfit = 0;

                        // 1. أولاً: إدخال الفاتورة الرئيسية والحصول على رقمها (ID)
                        string sqlInvoice = @"INSERT INTO Invoices (TotalAmount, DailyProfit, InvoiceDate) 
                                     VALUES (@total, @profit, datetime('now', 'localtime'));
                                     SELECT last_insert_rowid();";

                        long invoiceId;
                        using (var cmd = new SQLiteCommand(sqlInvoice, conn))
                        {
                            cmd.Parameters.AddWithValue("@total", finalTotal);
                            cmd.Parameters.AddWithValue("@profit", 0); // سنقوم بتحديثه بعد قليل
                            invoiceId = (long)cmd.ExecuteScalar();
                        }

                        // 2. ثانياً: إدخال تفاصيل الفاتورة وتحديث المخزن وحساب الربح
                        foreach (DataGridViewRow row in dgvCart.Rows)
                        {
                            int productId = Convert.ToInt32(row.Cells["id"].Value);
                            int qty = Convert.ToInt32(row.Cells["qty"].Value);
                            double unitPrice = Convert.ToDouble(row.Cells["price"].Value);

                            // إدخال التفاصيل
                            string sqlDetails = @"INSERT INTO InvoiceDetails (InvoiceID, ProductID, Quantity, UnitPrice) 
                                         VALUES (@invId, @pId, @qty, @price)";
                            using (var cmd = new SQLiteCommand(sqlDetails, conn))
                            {
                                cmd.Parameters.AddWithValue("@invId", invoiceId);
                                cmd.Parameters.AddWithValue("@pId", productId);
                                cmd.Parameters.AddWithValue("@qty", qty);
                                cmd.Parameters.AddWithValue("@price", unitPrice);
                                cmd.ExecuteNonQuery();
                            }

                            // خصم الكمية من المخزن وجلب سعر الشراء لحساب الربح
                            string sqlUpdateStock = @"UPDATE Products SET StockQty = StockQty - @qty WHERE ID = @id;
                                             SELECT BuyPrice FROM Products WHERE ID = @id;";
                            using (var cmd = new SQLiteCommand(sqlUpdateStock, conn))
                            {
                                cmd.Parameters.AddWithValue("@qty", qty);
                                cmd.Parameters.AddWithValue("@id", productId);
                                object buyPriceObj = cmd.ExecuteScalar();
                                double buyPrice = buyPriceObj != DBNull.Value ? Convert.ToDouble(buyPriceObj) : 0;

                                totalProfit += (unitPrice - buyPrice) * qty;
                            }
                        }

                        // 3. ثالثاً: تحديث إجمالي الربح في الفاتورة بعد خصم الخصم (اختياري)
                        double discount = 0; double.TryParse(txtDiscount.Text, out discount);
                        string sqlUpdateProfit = "UPDATE Invoices SET DailyProfit = @p WHERE InvoiceID = @id";
                        using (var cmd = new SQLiteCommand(sqlUpdateProfit, conn))
                        {
                            cmd.Parameters.AddWithValue("@p", totalProfit - discount);
                            cmd.Parameters.AddWithValue("@id", invoiceId);
                            cmd.ExecuteNonQuery();
                        }

                        trans.Commit();

                        if (printAfterSave) PrintInvoice();
                        MessageBox.Show("تم حفظ الفاتورة بنجاح رقم: " + invoiceId);
                        ResetUI();
                    }
                    catch (Exception ex)
                    {
                        trans.Rollback();
                        MessageBox.Show("خطأ أثناء الحفظ: " + ex.Message);
                    }
                }
            }
        }
        private void PrintInvoice()
        {
            if (dgvCart.Rows.Count == 0) return;

            PrintDocument pd = new PrintDocument();

            // فحص وجود طابعة
            if (PrinterSettings.InstalledPrinters.Count == 0)
            {
                MessageBox.Show("لا توجد طابعة مثبتة!");
                return;
            }

            pd.PrintPage += Pd_PrintPage;

            try { pd.Print(); }
            catch (Exception ex) { MessageBox.Show("خطأ طباعة: " + ex.Message); }
        }

        private void Pd_PrintPage(object sender, PrintPageEventArgs e)
        {
            Graphics g = e.Graphics;
            Font fTitle = new Font("Arial", 14, FontStyle.Bold);
            Font fHeader = new Font("Arial", 9, FontStyle.Bold);
            Font fBody = new Font("Arial", 9);
            float width = 280; float y = 20; float margin = 10;
            StringFormat center = new StringFormat { Alignment = StringAlignment.Center };

            g.DrawString("أسواق التوحيد", fTitle, Brushes.Black, new RectangleF(0, y, width, 25), center);
            y += 30;
            g.DrawString("التاريخ: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"), fBody, Brushes.Black, margin, y);
            y += 25;
            g.DrawLine(new Pen(Color.Black) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash }, margin, y, width - margin, y);
            y += 5;

            g.DrawString("عدد", fHeader, Brushes.Black, margin, y);
            g.DrawString("صنف", fHeader, Brushes.Black, 50, y);
            g.DrawString("سعر", fHeader, Brushes.Black, 180, y);
            g.DrawString("إجمالي", fHeader, Brushes.Black, 230, y);
            y += 20;

            foreach (DataGridViewRow row in dgvCart.Rows)
            {
                g.DrawString(row.Cells["qty"].Value.ToString(), fBody, Brushes.Black, margin, y);
                string n = row.Cells["name"].Value.ToString();
                g.DrawString(n.Length > 15 ? n.Substring(0, 15) : n, fBody, Brushes.Black, 50, y);
                g.DrawString(row.Cells["price"].Value.ToString(), fBody, Brushes.Black, 180, y);
                g.DrawString(row.Cells["subtotal"].Value.ToString(), fBody, Brushes.Black, 230, y);
                y += 20;
            }
            y += 10;
            g.DrawLine(Pens.Black, margin, y, width - margin, y);
            y += 10;
            g.DrawString("Total: " + lblTotal.Text, fTitle, Brushes.Black, margin, y);
            y += 30;
            g.DrawString("شكراً لزيارتكم", fHeader, Brushes.Black, new RectangleF(0, y, width, 20), center);
        }

        private void ResetUI()
        {
            dgvCart.Rows.Clear();
            txtDiscount.Text = "0";
            txtPaid.Text = "0";
            CalculateFinalTotal();
            txtBarcodeSearch.Focus();
        }
        #endregion

        #region Helpers
        private void AddCartColumns()
        {
            dgvCart.Columns.Add("id", "ID"); dgvCart.Columns["id"].Visible = false;
            dgvCart.Columns.Add("name", "المنتج"); dgvCart.Columns["name"].Width = 200;
            dgvCart.Columns.Add("price", "السعر");
            dgvCart.Columns.Add("qty", "الكمية");
            dgvCart.Columns.Add("subtotal", "الإجمالي");

            var btnDel = new DataGridViewButtonColumn { Name = "btnDelete", HeaderText = "حذف", Text = "X", UseColumnTextForButtonValue = true, Width = 40, FlatStyle = FlatStyle.Flat };
            btnDel.DefaultCellStyle.ForeColor = Color.Red;
            dgvCart.Columns.Add(btnDel);
        }

        private TextBox CreateSearchInput(FlowLayoutPanel p, string h, int w)
        {
            Panel g = new Panel { Width = w, Height = 60 };
            Label l = new Label { Text = h, Dock = DockStyle.Top, Height = 20 };
            TextBox t = new TextBox { Dock = DockStyle.Bottom, Font = new Font("Segoe UI", 12) };
            g.Controls.Add(t); g.Controls.Add(l); p.Controls.Add(g);
            return t;
        }

        private Label CreateStatusLabel(Panel p, string t, int s, Color c)
        {
            Label l = new Label { Text = t, Dock = DockStyle.Top, Height = 45, ForeColor = c, Font = new Font("Segoe UI", s, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };
            p.Controls.Add(l); return l;
        }

        private TextBox CreateActionInput(Panel p, string h)
        {
            Label l = new Label { Text = h, Dock = DockStyle.Top, ForeColor = Color.White };
            TextBox t = new TextBox { Dock = DockStyle.Top, Font = new Font("Segoe UI", 12), Text = "0", Margin = new Padding(0, 0, 0, 10) };
            p.Controls.Add(t); p.Controls.Add(l); return t;
        }

        private Button CreateSideButton(Panel p, string t, Color b, Color f = default)
        {
            Button btn = new Button { Text = t, Dock = DockStyle.Bottom, Height = 45, BackColor = b, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 5, 0, 0), Cursor = Cursors.Hand };
            if (f != default) btn.ForeColor = f;
            p.Controls.Add(btn); return btn;
        }

        private void TxtBarcodeSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && !string.IsNullOrWhiteSpace(txtBarcodeSearch.Text))
            {
                AddItemToCart(txtBarcodeSearch.Text, true);
                txtBarcodeSearch.Clear();
                e.SuppressKeyPress = true;
            }
        }

        private void DgvCart_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && dgvCart.Columns[e.ColumnIndex].Name == "btnDelete")
            {
                dgvCart.Rows.RemoveAt(e.RowIndex);
                CalculateFinalTotal();
            }
        }

        private void UpdateRowSubtotal(DataGridViewRow row)
        {
            if (row.Cells["price"].Value != null && row.Cells["qty"].Value != null)
            {
                double p = Convert.ToDouble(row.Cells["price"].Value);
                int q = Convert.ToInt32(row.Cells["qty"].Value);
                row.Cells["subtotal"].Value = p * q;
            }
        }

        private void CalculateFinalTotal()
        {
            double total = 0;
            foreach (DataGridViewRow r in dgvCart.Rows) total += Convert.ToDouble(r.Cells["subtotal"].Value ?? 0);
            double disc = 0; double.TryParse(txtDiscount.Text, out disc);
            double final = Math.Max(0, total - disc);
            lblTotal.Text = final.ToString("N2");
            double paid = 0; double.TryParse(txtPaid.Text, out paid);
            lblChange.Text = (paid - final).ToString("N2");
        }

        private void SetupNameAutoComplete()
        {
            try
            {
                var source = new AutoCompleteStringCollection();
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    using (var cmd = new SQLiteCommand("SELECT ProductName FROM Products", conn))
                    using (var r = cmd.ExecuteReader()) { while (r.Read()) source.Add(r[0].ToString()); }
                }
                txtNameSearch.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
                txtNameSearch.AutoCompleteSource = AutoCompleteSource.CustomSource;
                txtNameSearch.AutoCompleteCustomSource = source;
            }
            catch { }
        }
        #endregion
    }
}