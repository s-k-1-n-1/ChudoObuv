namespace ChudoObuv;

public class CartItem
{
    public int StockItemId;
    public string ProductTitle;
    public double Size;
    public int Quantity;
    public decimal Price;
}

// Данные о вошедшем пользователе и его неподтверждённом заказе
public static class Session
{
    public static int UserId;
    public static string FullName;
    public static string Role;
    public static List<CartItem> Cart = new List<CartItem>();

    public static bool IsGuest
    {
        get { return Role == "Гость"; }
    }

    public static bool IsAdministrator
    {
        get { return Role == "Администратор"; }
    }

    public static bool CanManageOrders
    {
        get { return Role == "Менеджер" || Role == "Администратор"; }
    }

    public static void Start(int userId, string fullName, string role)
    {
        UserId = userId;
        FullName = fullName;
        Role = role;
        Cart.Clear();
    }

    public static int QuantityInCart(int stockItemId)
    {
        return Cart.Where(item => item.StockItemId == stockItemId).Sum(item => item.Quantity);
    }
}
