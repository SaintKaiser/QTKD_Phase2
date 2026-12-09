using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Application.DTOs;
using QTKD.Api.Application.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/price-lists")]
public class PriceListsController(IPricingService pricingService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PriceListDto>>> GetAll(CancellationToken cancellationToken)
    {
        return Ok(await pricingService.GetPriceListsAsync(cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PriceListDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await pricingService.GetPriceListAsync(id, cancellationToken));
    }

    [HttpPost]
    [ProducesResponseType(typeof(PriceListDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PriceListDto>> Create(PriceListRequest request, CancellationToken cancellationToken)
    {
        var priceList = await pricingService.CreatePriceListAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { priceList.Id }, priceList);
    }

    [HttpGet("{id:int}/items")]
    public async Task<ActionResult<IReadOnlyList<PriceItemDto>>> GetItems(int id, CancellationToken cancellationToken)
    {
        return Ok(await pricingService.GetItemsAsync(id, cancellationToken));
    }

    [HttpGet("{id:int}/items/{itemId:int}")]
    public async Task<ActionResult<PriceItemDto>> GetItem(int id, int itemId, CancellationToken cancellationToken)
    {
        return Ok(await pricingService.GetItemAsync(id, itemId, cancellationToken));
    }

    [HttpPost("{id:int}/items")]
    [ProducesResponseType(typeof(PriceItemDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PriceItemDto>> AddItem(int id, PriceItemRequest request, CancellationToken cancellationToken)
    {
        var item = await pricingService.AddItemAsync(id, request, cancellationToken);
        return CreatedAtAction(nameof(GetItem), new { id, itemId = item.Id }, item);
    }
}
