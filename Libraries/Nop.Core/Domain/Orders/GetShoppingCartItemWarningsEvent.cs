using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;

namespace Nop.Core.Domain.Orders;

/// <summary>
/// Event that allows plugins to add extra shopping cart item warnings
/// </summary>
public partial class GetShoppingCartItemWarningsEvent
{
    public GetShoppingCartItemWarningsEvent(
        Customer customer,
        ShoppingCartType shoppingCartType,
        Product product,
        int storeId,
        int shoppingCartItemId)
    {
        Customer = customer;
        ShoppingCartType = shoppingCartType;
        Product = product;
        StoreId = storeId;
        ShoppingCartItemId = shoppingCartItemId;
        Warnings = new List<string>();
    }

    public Customer Customer { get; }

    public ShoppingCartType ShoppingCartType { get; }

    public Product Product { get; }

    public int StoreId { get; }

    public int ShoppingCartItemId { get; }

    public IList<string> Warnings { get; }
}
