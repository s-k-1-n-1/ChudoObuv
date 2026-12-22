namespace ChudoObuv;

public class Product
{
    public int Id;
    public string Category;
    public string Production;
    public string Name;
    public string ImageName;
    public string Description;
    public string Composition;
    public decimal Price;
    public int TotalQuantity;
    public bool HasDiscount;

    public string Title
    {
        get { return Production + " | " + Name; }
    }

    public decimal FinalPrice
    {
        get
        {
            if (HasDiscount)
            {
                return Math.Round(Price * 0.75m, 2);
            }
            return Price;
        }
    }

    public static List<Product> LoadAll()
    {
        // Границы предыдущего календарного месяца относительно сегодняшней даты
        DateTime currentMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateTime previousMonth = currentMonth.AddMonths(-1);
        string sql = @"
            SELECT p.ProductId, c.Name AS Category, m.Name AS Production, p.Name, p.ImageName,
                   p.Description, p.Composition, p.Price,
                   (SELECT IFNULL(SUM(s.Quantity), 0) FROM StockItems s WHERE s.ProductId = p.ProductId) AS TotalQuantity,
                   (SELECT COUNT(*) FROM OrderItems i
                    JOIN Orders o ON o.OrderId = i.OrderId
                    JOIN StockItems s ON s.StockItemId = i.StockItemId
                    WHERE s.ProductId = p.ProductId AND o.OrderDate >= @dateFrom AND o.OrderDate < @dateTo) AS OrderCount
            FROM Products p
            JOIN Productions m ON m.ProductionId = p.ProductionId
            JOIN Subcategories sc ON sc.SubcategoryId = p.SubcategoryId
            JOIN Categories c ON c.CategoryId = sc.CategoryId
            ORDER BY p.ProductId";
        List<Dictionary<string, object>> rows = Database.Select(sql,
            ("@dateFrom", previousMonth.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)),
            ("@dateTo", currentMonth.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)));
        List<Product> products = new List<Product>();
        foreach (Dictionary<string, object> row in rows)
        {
            Product product = new Product();
            product.Id = Convert.ToInt32(row["ProductId"]);
            product.Category = row["Category"].ToString();
            product.Production = row["Production"].ToString();
            product.Name = row["Name"].ToString();
            product.ImageName = row["ImageName"].ToString();
            product.Description = row["Description"].ToString();
            product.Composition = row["Composition"].ToString();
            product.Price = Convert.ToDecimal(row["Price"]);
            product.TotalQuantity = Convert.ToInt32(row["TotalQuantity"]);
            // Скидка 25%, если в прошлом месяце товар не заказывали
            product.HasDiscount = Convert.ToInt32(row["OrderCount"]) == 0;
            products.Add(product);
        }
        return products;
    }
}
