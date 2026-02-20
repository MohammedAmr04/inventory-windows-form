using System;
using System.Drawing;
using System.Windows.Forms;

namespace maktaba
{
    public partial class Form1 : Form
    {
        TabControl mainTabControl;
        private void InitializeComponent()
        {
            SuspendLayout();
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1067, 450);
            Name = "Form1";
            Text = "Form1";
            Load += Form1_Load;
            ResumeLayout(false);
        }

        public Form1()
        {
            InitializeComponent();
            SetupMainUI();
            this.KeyPreview = true;
        }

        private void SetupMainUI()
        {
            this.Text = "نظام إدارة المكتبة الاحترافي";
            this.Size = new Size(1000, 700);
            this.RightToLeft = RightToLeft.Yes;
            this.RightToLeftLayout = true;

            mainTabControl = new TabControl();
            mainTabControl.Dock = DockStyle.Fill;
            mainTabControl.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            
            TabPage tabStore = new TabPage("المخزن وتوريد البضاعة");
            TabPage tabSales = new TabPage("شاشة البيع والفواتير");
            TabPage tabReports = new TabPage("تقارير اليومية");

            StoreControl storeUI = new StoreControl();
            storeUI.Dock = DockStyle.Fill;
            tabStore.Controls.Add(storeUI);

            SalesControl salesUI = new SalesControl();
            salesUI.Dock = DockStyle.Fill;
            tabSales.Controls.Add(salesUI);

            ReportsControl reportsUI = new ReportsControl();
            reportsUI.Dock = DockStyle.Fill;
            tabReports.Controls.Add(reportsUI);

            mainTabControl.TabPages.Add(tabStore);
            mainTabControl.TabPages.Add(tabSales);
            mainTabControl.TabPages.Add(tabReports);

            this.Controls.Add(mainTabControl);
        }
    }
}