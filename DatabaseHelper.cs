using System.Data.SQLite;

namespace maktaba
{
    public static class DatabaseHelper
    {
        private static string connectionString = "Data Source=pos_system.db;Version=3;";

        public static void InitializeDatabase()
        {
            using (var connection = new SQLiteConnection(connectionString))
            {
                connection.Open();

                string sql = @"
                CREATE TABLE IF NOT EXISTS Products (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    Barcode TEXT UNIQUE,
                    ProductName TEXT NOT NULL,
                    BuyPrice REAL,
                    SalePrice REAL,
                    StockQty INTEGER,
                    WarningStock INTEGER,
                    ProductType INTEGER DEFAULT 0
                );

                CREATE TABLE IF NOT EXISTS Invoices (
                    InvoiceID INTEGER PRIMARY KEY AUTOINCREMENT,
                    InvoiceDate DATETIME DEFAULT CURRENT_TIMESTAMP,
                    TotalAmount REAL,
                    DailyProfit REAL 
                );

                CREATE TABLE IF NOT EXISTS InvoiceDetails (
                    ID INTEGER PRIMARY KEY AUTOINCREMENT,
                    InvoiceID INTEGER,
                    ProductID INTEGER,
                    Quantity INTEGER,
                    UnitPrice REAL,
                    FOREIGN KEY (InvoiceID) REFERENCES Invoices(InvoiceID),
                    FOREIGN KEY (ProductID) REFERENCES Products(ID) 
                );";

                using (var command = new SQLiteCommand(sql, connection))
                {
                    command.ExecuteNonQuery();
                }
            }
        }

        public static SQLiteConnection GetConnection()
        {
            var conn = new SQLiteConnection(connectionString);
            conn.Open();
            using (var cmd = new SQLiteCommand("PRAGMA journal_mode=WAL;", conn))
            {
                cmd.ExecuteNonQuery();
            }
            conn.Close();
            return conn;
        }
    }
}