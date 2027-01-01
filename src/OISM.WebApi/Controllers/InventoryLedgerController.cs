using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OISM.Application.Common.Constants;
using OISM.Application.Inventory.DTOs;
using OISM.Application.Inventory.Interfaces;
using OISM.Domain.Auth;
using OISM.Domain.Inventory;

namespace OISM.WebApi.Controllers;

/// <summary>
/// Read-only endpoint for inspecting the Append-Only Inventory Ledger (FR-INV-01, OISM-12).
/// Intentionally exposes ONLY GET; POST/PUT/PATCH/DELETE endpoints are strictly omitted.
/// RBAC: Owner (full + UnitCost), Staff (assigned branches only, UnitCost masked), Cashier (Forbidden).
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/inventory/ledger")]
public sealed class InventoryLedgerController : ControllerBase
{
    private readonly IInventoryLedgerRepository _ledgerRepository;
    private readonly IUserBranchScopeReader _branchScopeReader;

    public InventoryLedgerController(
        IInventoryLedgerRepository ledgerRepository,
        IUserBranchScopeReader branchScopeReader)
    {
        _ledgerRepository = ledgerRepository;
        _branchScopeReader = branchScopeReader;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<InventoryLedgerItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetLedger(
        [FromQuery] Guid? branchId,
        [FromQuery] Guid? skuId,
        [FromQuery] InventoryTransactionType? type,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
        {
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid date range",
                Detail = "'fromDate' cannot be later than 'toDate'."
            });
        }

        var roleClaim = User.FindFirst(ClaimTypes.Role)?.Value
            ?? User.FindFirst(OismClaimTypes.Role)?.Value
            ?? User.FindFirst("role")?.Value;

        if (!Enum.TryParse<UserRole>(roleClaim, ignoreCase: true, out var role))
            return Forbid();

        if (role == UserRole.Cashier)
            return Forbid();

        var isOwner = role == UserRole.Owner;
        IReadOnlyCollection<Guid>? allowedBranchIds = null;

        if (!isOwner)
        {
            var rawUserId = User.FindFirst(OismClaimTypes.UserId)?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? User.FindFirst("sub")?.Value;

            if (!Guid.TryParse(rawUserId, out var userId) || userId == Guid.Empty)
                return Forbid();

            var assignedBranches = await _branchScopeReader.GetAssignedBranchIdsAsync(userId, cancellationToken);

            if (branchId.HasValue && !assignedBranches.Contains(branchId.Value))
                return Forbid();

            allowedBranchIds = assignedBranches;
        }

        var query = new InventoryLedgerQuery(
            BranchId: branchId,
            SkuId: skuId,
            Type: type,
            FromDate: fromDate,
            ToDate: toDate,
            Page: page,
            PageSize: pageSize);

        var result = await _ledgerRepository.GetPagedAsync(
            query,
            includeUnitCost: isOwner,
            allowedBranchIds: allowedBranchIds,
            cancellationToken: cancellationToken);

        return Ok(result);
    }
}