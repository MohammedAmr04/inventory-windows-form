public static class StyleHelper
{
    public static Color PrimaryColor = Color.FromArgb(33, 37, 41); // أسود شيك
    public static Color BackgroundColor = Color.White;
    public static Color AccentColor = Color.FromArgb(248, 249, 250); // رمادي فاتح جداً
    public static void ApplyButtonStyle(Button btn)
    {
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 1;
        btn.FlatAppearance.BorderColor = PrimaryColor;
        btn.BackColor = PrimaryColor;
        btn.ForeColor = Color.White;
        btn.Font = new Font("Segoe UI", 10, FontStyle.Bold);
        btn.Cursor = Cursors.Hand;
        btn.Height = 40;
    }
    public static void ApplyGridStyle(DataGridView dgv)
    {
        dgv.BackgroundColor = Color.White;
        dgv.BorderStyle = BorderStyle.None;
        dgv.RowHeadersVisible = false;
        dgv.AllowUserToResizeRows = false;
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

        // ضبط الـ Cells والـ Padding
        dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(232, 236, 239);
        dgv.DefaultCellStyle.SelectionForeColor = Color.Black;
        dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10);
        dgv.DefaultCellStyle.Padding = new Padding(10, 5, 10, 5); // مسافات جوه السيل

        dgv.RowTemplate.Height = 45; // توسيع الصفوف

        // ضبط الهيدر (العناوين)
        dgv.EnableHeadersVisualStyles = false;
        dgv.ColumnHeadersHeight = 50;
        dgv.ColumnHeadersDefaultCellStyle.BackColor = PrimaryColor;
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
    }
}