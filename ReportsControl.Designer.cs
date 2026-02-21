using System;
using System.Drawing;
using System.Windows.Forms;
using System.Data;
using System.Data.SQLite;

namespace maktaba
{
    public class ReportsControl : UserControl
    {
        DataGridView dgvReports;
        Label lblTotalSales, lblTotalProfit, lblInvoicesCount;
        DateTimePicker dtpFrom, dtpTo;

        public ReportsControl()
        {
            InitializeReportsUI();
        }

        private void InitializeReportsUI()
        {
            this.RightToLeft = RightToLeft.Yes;
            this.BackColor = Color.White;
            this.Dock = DockStyle.Fill;

            // 1. الجزء العلوي (الفلتر)
            FlowLayoutPanel pnlFilter = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 70,
                Padding = new Padding(10),
                BackColor = StyleHelper.AccentColor
            };

            dtpFrom = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 150 };
            dtpTo = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 150 };
            Button btnShow = new Button { Text = "عرض التقارير", Width = 120 };
            StyleHelper.ApplyButtonStyle(btnShow);
            btnShow.Click += (s, e) => LoadReportData();

            pnlFilter.Controls.AddRange(new Control[] { new Label { Text = "من:" }, dtpFrom, new Label { Text = "إلى:" }, dtpTo, btnShow });

            // 2. كروت الملخص (Cards)
            TableLayoutPanel pnlCards = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 120,
                ColumnCount = 3,
                RowCount = 1
            };
            pnlCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            pnlCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            pnlCards.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));

            lblTotalSales = CreateCard(pnlCards, "إجمالي المبيعات", 0);
            lblTotalProfit = CreateCard(pnlCards, "صافي الأرباح", 1);
            lblInvoicesCount = CreateCard(pnlCards, "عدد العمليات", 2);

            // 3. الجدول
            dgvReports = new DataGridView { Dock = DockStyle.Fill };
            StyleHelper.ApplyGridStyle(dgvReports);

            this.Controls.Add(dgvReports);
            this.Controls.Add(pnlCards);
            this.Controls.Add(pnlFilter);
        }

        private Label CreateCard(TableLayoutPanel parent, string title, int column)
        {
            Panel pnl = new Panel { Dock = DockStyle.Fill, Margin = new Padding(10), BackColor = StyleHelper.PrimaryColor };
            Label lblTitle = new Label { Text = title, Dock = DockStyle.Top, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Height = 30 };
            Label lblVal = new Label { Text = "0.00", Dock = DockStyle.Fill, ForeColor = Color.Gold, Font = new Font("Segoe UI", 16, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter };

            pnl.Controls.Add(lblVal);
            pnl.Controls.Add(lblTitle);
            parent.Controls.Add(pnl, column, 0);
            return lblVal;
        }
        private void LoadReportData()
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();

                // الربط بين تفاصيل الفاتورة وجدول المنتجات وجدول الفواتير الرئيسي
                string sql = @"
            SELECT 
                p.ProductName AS 'المنتج', 
                id.Quantity AS 'الكمية', 
                id.UnitPrice AS 'سعر البيع', 
                ((id.UnitPrice - p.BuyPrice) * id.Quantity) AS 'الربح',
                i.InvoiceDate AS 'التاريخ'
            FROM InvoiceDetails id
            JOIN Products p ON id.ProductID = p.ID
            JOIN Invoices i ON id.InvoiceID = i.InvoiceID
            WHERE i.InvoiceDate BETWEEN @from AND @to";

                using (var da = new SQLiteDataAdapter(sql, conn))
                {
                    // ضبط التواريخ لتشمل اليوم بالكامل
                    da.SelectCommand.Parameters.AddWithValue("@from", dtpFrom.Value.Date);
                    da.SelectCommand.Parameters.AddWithValue("@to", dtpTo.Value.Date.AddDays(1).AddSeconds(-1));

                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvReports.DataSource = dt;

                    double totalSales = 0;
                    double totalProfit = 0;

                    foreach (DataRow row in dt.Rows)
                    {
                        totalSales += Convert.ToDouble(row["الكمية"]) * Convert.ToDouble(row["سعر البيع"]);
                        totalProfit += Convert.ToDouble(row["الربح"]);
                    }

                    lblTotalSales.Text = totalSales.ToString("N2");
                    lblTotalProfit.Text = totalProfit.ToString("N2");
                    lblInvoicesCount.Text = dt.Rows.Count.ToString();
                }
            }
        }

        private void InitializeComponent()
        {

        }
    }
}