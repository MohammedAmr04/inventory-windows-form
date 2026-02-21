using System;
using System.Drawing;
using System.Windows.Forms;
using System.Data;
using System.Data.SQLite;

namespace maktaba
{
    public partial class StoreControl : UserControl
    {
        TextBox txtBarcode, txtName, txtBuyPrice, txtSalePrice, txtWarningQty;
        NumericUpDown numQty;
        DataGridView dgvStore;
        int currentPage = 1;
        int pageSize = 15;
        Label lblPageNumber;
        TextBox searchName, searchBarcode;
        NumericUpDown minPrice, maxPrice;

        public StoreControl()
        {
            InitializeStoreUI();
            RefreshGrid();
        }

        private void InitializeStoreUI()
        {
            this.RightToLeft = RightToLeft.Yes;
            this.BackColor = Color.White;
            this.Dock = DockStyle.Fill;

            // --- 1. حاوية البحث ---
            FlowLayoutPanel pnlFilter = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 95,
                BackColor = Color.FromArgb(245, 245, 245),
                Padding = new Padding(20, 15, 20, 15),
                FlowDirection = FlowDirection.RightToLeft
            };
            searchName = CreateSearchInput("بحث بالاسم...");
            searchBarcode = CreateSearchInput("بحث بالباركود...");
            minPrice = new NumericUpDown { Maximum = 100000, Width = 80 };
            maxPrice = new NumericUpDown { Maximum = 1000000, Value = 1000000, Width = 80 };
            Button btnFilter = CreateLargeButton("تصفية 🔍", Color.FromArgb(45, 45, 48), Color.White);
            btnFilter.Click += (s, e) => { currentPage = 1; RefreshGrid(); };

            pnlFilter.Controls.AddRange(new Control[] { new Label { Text = "البحث:", AutoSize = true, Margin = new Padding(0, 12, 10, 0) }, searchName, searchBarcode, new Label { Text = "السعر:", AutoSize = true, Margin = new Padding(0, 12, 10, 0) }, minPrice, maxPrice, btnFilter });

            // --- 2. حاوية الإدخال ---
            FlowLayoutPanel pnlInputGrid = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 180,
                Padding = new Padding(20),
                BackColor = Color.White,
                FlowDirection = FlowDirection.RightToLeft
            };
            txtBarcode = CreateModernInput(pnlInputGrid, "الباركود", 150);
            txtName = CreateModernInput(pnlInputGrid, "اسم المنتج", 220);
            txtBuyPrice = CreateModernInput(pnlInputGrid, "سعر الشراء", 100);
            txtSalePrice = CreateModernInput(pnlInputGrid, "سعر البيع", 100);
            txtWarningQty = CreateModernInput(pnlInputGrid, "حد النواقص", 100);

            Panel pnlQty = new Panel { Width = 100, Height = 65, Margin = new Padding(10, 8, 10, 8) };
            Label lblQty = new Label { Text = "الكمية:", Dock = DockStyle.Top, Font = new Font("Segoe UI", 9, FontStyle.Bold), Height = 20 };
            numQty = new NumericUpDown { Dock = DockStyle.Bottom, Maximum = 10000, Value = 1, Font = new Font("Segoe UI", 12) };
            pnlQty.Controls.Add(numQty); pnlQty.Controls.Add(lblQty);
            pnlInputGrid.Controls.Add(pnlQty);

            Button btnSave = CreateLargeButton("حفظ المنتج +", Color.FromArgb(40, 167, 69), Color.White);
            btnSave.Margin = new Padding(20, 30, 20, 0);
            btnSave.Click += BtnSave_Click;
            pnlInputGrid.Controls.Add(btnSave);

            // --- 3. الجدول ---
            dgvStore = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                BackgroundColor = Color.White,
                RowTemplate = { Height = 70 },
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                EnableHeadersVisualStyles = false,
                BorderStyle = BorderStyle.None
            };
            dgvStore.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(45, 45, 48);
            dgvStore.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvStore.ColumnHeadersHeight = 40;

            AddActionColumns();

            // الأحداث الهامة للتلوين
            dgvStore.CellFormatting += DgvStore_CellFormatting;
            dgvStore.RowPrePaint += DgvStore_RowPrePaint;
            dgvStore.CellContentClick += DgvStore_CellContentClick;

            // --- 4. Pagination ---
            Panel pnlPagination = new Panel { Dock = DockStyle.Bottom, Height = 45, BackColor = Color.WhiteSmoke };
            lblPageNumber = new Label { Text = "صفحة 1", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            Button btnNext = new Button { Text = "التالي", Dock = DockStyle.Left, Width = 80 };
            Button btnPrev = new Button { Text = "السابق", Dock = DockStyle.Left, Width = 80 };
            btnNext.Click += (s, e) => { currentPage++; RefreshGrid(); };
            btnPrev.Click += (s, e) => { if (currentPage > 1) { currentPage--; RefreshGrid(); } };
            pnlPagination.Controls.AddRange(new Control[] { lblPageNumber, btnPrev, btnNext });

            this.Controls.Add(dgvStore);
            this.Controls.Add(pnlPagination);
            this.Controls.Add(pnlInputGrid);
            this.Controls.Add(pnlFilter);
        }

        // ==========================================
        // ✨ منطق التلوين المتقدم (Feedback Visuals)
        // ==========================================
        private void DgvStore_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var row = dgvStore.Rows[e.RowIndex];
            // سحب القيم مع التأكد أنها ليست فارغة
            int stock = row.Cells["الكمية"].Value != DBNull.Value ? Convert.ToInt32(row.Cells["الكمية"].Value) : 0;
            int warn = row.Cells["حد النواقص"].Value != DBNull.Value ? Convert.ToInt32(row.Cells["حد النواقص"].Value) : 0;

            if (stock <= warn)
            {
                // 1. تلوين الخلفية بالأصفر للسطر كله
                e.CellStyle.BackColor = Color.FromArgb(255, 255, 150); // أصفر واضح

                // 2. إذا كانت الخلية الحالية هي "حد النواقص"، اجعل الخط أحمر بولد
                if (dgvStore.Columns[e.ColumnIndex].HeaderText == "حد النواقص")
                {
                    e.CellStyle.ForeColor = Color.Red;
                    e.CellStyle.Font = new Font(dgvStore.Font, FontStyle.Bold);
                }
            }
        }

        // هذا الكود يمنع اللون الأزرق (Selection) من إخفاء اللون الأصفر في حالة النواقص
        private void DgvStore_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            var row = dgvStore.Rows[e.RowIndex];
            int stock = row.Cells["الكمية"].Value != DBNull.Value ? Convert.ToInt32(row.Cells["الكمية"].Value) : 0;
            int warn = row.Cells["حد النواقص"].Value != DBNull.Value ? Convert.ToInt32(row.Cells["حد النواقص"].Value) : 0;

            if (stock <= warn)
            {
                // جعل لون التحديد (Selection) شفاف أو نفس لون التنبيه عشان يفضل أصفر
                row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 255, 100);
                row.DefaultCellStyle.SelectionForeColor = Color.Black;
            }
            else
            {
                // اللون الطبيعي عند الاختيار للمنتجات العادية
                row.DefaultCellStyle.SelectionBackColor = SystemColors.Highlight;
                row.DefaultCellStyle.SelectionForeColor = Color.White;
            }
        }

        private void AddActionColumns()
        {
            dgvStore.Columns.Add(new DataGridViewButtonColumn { Name = "btnEdit", HeaderText = "تعديل", Text = "✎", UseColumnTextForButtonValue = true, Width = 50 });
            dgvStore.Columns.Add(new DataGridViewButtonColumn { Name = "btnDelete", HeaderText = "حذف", Text = "🗑", UseColumnTextForButtonValue = true, Width = 50 });
        }

        private void RefreshGrid()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    int offset = (currentPage - 1) * pageSize;
                    string sql = $@"SELECT Barcode AS [الباركود], ProductName AS [اسم المنتج], 
                                    BuyPrice AS [سعر الشراء], SalePrice AS [سعر البيع], 
                                    StockQty AS [الكمية], WarningStock AS [حد النواقص]
                                    FROM Products 
                                    WHERE (ProductName LIKE @name OR @name = '') 
                                    AND (Barcode LIKE @bar OR @bar = '') 
                                    AND (SalePrice BETWEEN @min AND @max) 
                                    ORDER BY ID DESC LIMIT @limit OFFSET @offset";

                    using (var da = new SQLiteDataAdapter(sql, conn))
                    {
                        da.SelectCommand.Parameters.AddWithValue("@name", "%" + searchName.Text + "%");
                        da.SelectCommand.Parameters.AddWithValue("@bar", "%" + searchBarcode.Text + "%");
                        da.SelectCommand.Parameters.AddWithValue("@min", (double)minPrice.Value);
                        da.SelectCommand.Parameters.AddWithValue("@max", (double)maxPrice.Value);
                        da.SelectCommand.Parameters.AddWithValue("@limit", pageSize);
                        da.SelectCommand.Parameters.AddWithValue("@offset", offset);
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgvStore.DataSource = dt;
                        lblPageNumber.Text = $"صفحة {currentPage}";
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message); }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Show("يرجى إدخال اسم المنتج ⚠️", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = @"INSERT INTO Products (Barcode, ProductName, BuyPrice, SalePrice, StockQty, WarningStock) 
                                   VALUES (@b, @n, @bp, @sp, @q, @w)
                                   ON CONFLICT(Barcode) DO UPDATE SET StockQty = StockQty + excluded.StockQty;";
                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@b", string.IsNullOrWhiteSpace(txtBarcode.Text) ? "2026" + new Random().Next(1000, 9999) : txtBarcode.Text);
                        cmd.Parameters.AddWithValue("@n", txtName.Text);
                        cmd.Parameters.AddWithValue("@bp", double.Parse(txtBuyPrice.Text ?? "0"));
                        cmd.Parameters.AddWithValue("@sp", double.Parse(txtSalePrice.Text ?? "0"));
                        cmd.Parameters.AddWithValue("@q", (int)numQty.Value);
                        cmd.Parameters.AddWithValue("@w", int.Parse(txtWarningQty.Text ?? "0"));
                        cmd.ExecuteNonQuery();
                    }
                }
                MessageBox.Show("تم الحفظ بنجاح ✅", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                RefreshGrid(); ClearInputs();
            }
            catch (Exception ex) { MessageBox.Show("خطأ: " + ex.Message); }
        }

        private void DgvStore_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvStore.Columns[e.ColumnIndex].Name == "btnDelete")
            {
                if (MessageBox.Show("حذف المنتج؟", "تأكيد", MessageBoxButtons.YesNo) == DialogResult.Yes)
                {
                    string barcode = dgvStore.Rows[e.RowIndex].Cells["الباركود"].Value.ToString();
                    using (var conn = DatabaseHelper.GetConnection())
                    {
                        conn.Open();
                        using (var cmd = new SQLiteCommand("DELETE FROM Products WHERE Barcode=@b", conn))
                        {
                            cmd.Parameters.AddWithValue("@b", barcode);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    MessageBox.Show("تم الحذف 🗑️", "نجاح", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    RefreshGrid();
                }
            }
        }

        // المساعدات لتنسيق المدخلات
        private TextBox CreateSearchInput(string p)
        {
            TextBox t = new TextBox { PlaceholderText = p, Width = 150, Font = new Font("Segoe UI", 10) };
            t.Height = 70; t.Margin = new Padding(10, 12, 10, 12);
            t.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { currentPage = 1; RefreshGrid(); e.SuppressKeyPress = true; } };
            return t;
        }

        private TextBox CreateModernInput(FlowLayoutPanel container, string labelText, int width)
        {
            Panel wrapper = new Panel { Width = width, Height = 65, Margin = new Padding(10, 5, 10, 5) };
            Label lbl = new Label { Text = labelText, Dock = DockStyle.Top, Font = new Font("Segoe UI", 9, FontStyle.Bold), Height = 20 };
            TextBox input = new TextBox { Dock = DockStyle.Bottom, Font = new Font("Segoe UI", 12), BorderStyle = BorderStyle.FixedSingle };
            wrapper.Controls.Add(input); wrapper.Controls.Add(lbl);
            container.Controls.Add(wrapper);
            return input;
        }

        private Button CreateLargeButton(string t, Color b, Color f) => new Button { Text = t, BackColor = b, ForeColor = f, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9, FontStyle.Bold), Cursor = Cursors.Hand, AutoSize = true, Padding = new Padding(10, 5, 10, 5) };
        private void ClearInputs() { txtBarcode.Clear(); txtName.Clear(); txtBuyPrice.Clear(); txtSalePrice.Clear(); txtWarningQty.Clear(); numQty.Value = 1; }
    }
}