using Microsoft.AspNetCore.Mvc;
using SandwichOrders.Api.Application;
using SandwichOrders.Api.Domain;

namespace SandwichOrders.Api.Api;

public sealed record CreateOrderItemRequest(Guid MenuItemId, int Quantity);
public sealed record CreateOrderRequest(Guid StoreId, string? Email, string? Fulfillment,
    string? PaymentMethod, List<CreateOrderItemRequest?>? Items);

[ApiController]
[Route("api/orders")]
public sealed class OrdersController(OrderApplicationService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (request.Items?.Any(item => item is null) == true)
            return BadRequest(new { error = "Позиция корзины не может быть null." });

        var input = new OrderInput(request.StoreId, request.Email?.Trim() ?? "",
            request.Fulfillment ?? "", request.PaymentMethod ?? "",
            request.Items?.Select(item => new RequestedItem(item!.MenuItemId, item.Quantity))
                .ToArray() ?? []);
        try
        {
            var result = await service.CreateAsync(input, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (OrderValidationException error)
        {
            return BadRequest(new { error = error.Message });
        }
    }
}
