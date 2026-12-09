using Microsoft.AspNetCore.Mvc;
using QTKD.Api.Application.DTOs;
using QTKD.Api.Application.Services;

namespace QTKD.Api.Controllers;

[ApiController]
[Route("api/contracts")]
public class ContractsController : ControllerBase
{
    private readonly IContractService _contractService;

    public ContractsController(IContractService contractService)
    {
        _contractService = contractService;
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ContractDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var contract = await _contractService.GetContractByIdAsync(id, cancellationToken);
        if (contract is null)
        {
            return NotFound(new { message = $"Không tìm thấy hợp đồng với Id = {id}." });
        }

        return Ok(contract);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ContractDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ContractDetailDto>> Create(ContractRequest request, CancellationToken cancellationToken)
    {
        var contract = await _contractService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { contract.Id }, contract);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ContractDetailDto>> Update(int id, ContractRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _contractService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/submit")]
    [ProducesResponseType(typeof(ContractDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ContractDetailDto>> Submit(int id, CancellationToken cancellationToken)
    {
        return Ok(await _contractService.SubmitAsync(id, cancellationToken));
    }
}
