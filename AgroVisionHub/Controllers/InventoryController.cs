using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.Services.Agriculture;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

[Authorize]
public sealed class InventoryController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    InventoryService inventoryService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(InventoryIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var query = GetOwnedLots(ownerUserId);
        if (ModelState.IsValid)
        {
            if (model.PropertyId.HasValue)
            {
                query = query.Where(lot => lot.PropertyId == model.PropertyId.Value);
            }

            if (model.ProductId.HasValue)
            {
                query = query.Where(lot => lot.ProductId == model.ProductId.Value);
            }

            if (model.LowStockOnly)
            {
                query = query.Where(lot => lot.AvailableQuantity <= lot.MinimumQuantity);
            }

            if (model.NearExpiryOnly)
            {
                var today = DateOnly.FromDateTime(DateTime.Today);
                var nearExpiryLimit = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
                query = query.Where(lot =>
                    lot.ExpiresOn >= today && lot.ExpiresOn <= nearExpiryLimit);
            }
        }

        model.Properties = await GetOwnedProperties(ownerUserId);
        model.Products = await GetOwnedProducts(ownerUserId);
        model.StockLots = await ProjectLotItems(query)
            .OrderBy(item => item.PropertyName)
            .ThenBy(item => item.ProductName)
            .ThenBy(item => item.LotNumber)
            .ToListAsync();
        ViewData["StatusMessage"] = TempData["InventoryStatus"];
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Receive()
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var model = new StockLotReceiveViewModel();
        await PopulateReceiveOptionsAsync(model, ownerUserId);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Receive(StockLotReceiveViewModel input)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            await PopulateReceiveOptionsAsync(input, ownerUserId);
            return View(input);
        }

        var result = await inventoryService.ReceiveAsync(
            ownerUserId,
            input.PropertyId,
            input.ProductId,
            input.LotNumber,
            input.Quantity,
            input.MinimumQuantity,
            input.ExpiresOn,
            input.StorageLocation,
            input.Reason,
            HttpContext.RequestAborted);

        if (result.Status != InventoryMutationStatus.Succeeded || !result.StockLotId.HasValue)
        {
            ModelState.AddModelError(string.Empty, result.Status switch
            {
                InventoryMutationStatus.Conflict => "Já existe um lote com esses dados ou houve uma alteração simultânea.",
                InventoryMutationStatus.InvalidInput => "Confira os dados da entrada e tente novamente.",
                _ => "Não foi possível associar o produto e a propriedade selecionados à sua conta."
            });
            await PopulateReceiveOptionsAsync(input, ownerUserId);
            return View(input);
        }

        TempData["InventoryStatus"] = "A entrada foi registrada no histórico do lote.";
        return RedirectToAction(nameof(Details), new { id = result.StockLotId.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var lot = await ProjectLotDetails(ownerUserId)
            .SingleOrDefaultAsync(item => item.Id == id);
        if (lot is null)
        {
            return NotFound();
        }

        lot.Movements = (await dbContext.StockMovements
            .AsNoTracking()
            .Where(movement => movement.StockLotId == id
                && movement.OwnerUserId == ownerUserId)
            .Select(movement => new StockMovementListItemViewModel
            {
                Type = movement.Type,
                QuantityChange = movement.QuantityChange,
                BalanceAfter = movement.BalanceAfter,
                Reason = movement.Reason,
                OccurredAt = movement.OccurredAt,
                OperationId = movement.OperationId
            })
            .ToListAsync())
            .OrderByDescending(movement => movement.OccurredAt)
            .ToList();

        ViewData["StatusMessage"] = TempData["InventoryStatus"];
        return View(lot);
    }

    [HttpGet]
    public async Task<IActionResult> Move(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var lot = await ProjectLotItems(GetOwnedLots(ownerUserId))
            .SingleOrDefaultAsync(item => item.Id == id);
        if (lot is null)
        {
            return NotFound();
        }

        return View(new StockMovementCreateViewModel
        {
            StockLotId = lot.Id,
            ProductName = lot.ProductName,
            LotNumber = lot.LotNumber,
            UnitOfMeasure = lot.UnitOfMeasure,
            CurrentBalance = lot.AvailableQuantity
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(StockMovementCreateViewModel input)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var lot = await ProjectLotItems(GetOwnedLots(ownerUserId))
            .SingleOrDefaultAsync(item => item.Id == input.StockLotId);
        if (lot is null)
        {
            return NotFound();
        }

        input.ProductName = lot.ProductName;
        input.LotNumber = lot.LotNumber;
        input.UnitOfMeasure = lot.UnitOfMeasure;
        input.CurrentBalance = lot.AvailableQuantity;

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var result = await inventoryService.MoveAsync(
            ownerUserId,
            input.StockLotId,
            input.Type,
            input.Quantity,
            input.Reason,
            HttpContext.RequestAborted);
        if (result.Status != InventoryMutationStatus.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Status switch
            {
                InventoryMutationStatus.InsufficientStock =>
                    "A saída ou o ajuste deixaria o lote com saldo negativo.",
                InventoryMutationStatus.Conflict =>
                    "O lote foi alterado simultaneamente. Atualize os dados e tente novamente.",
                InventoryMutationStatus.InvalidInput =>
                    "O tipo ou a quantidade do movimento não é válido.",
                _ => "O lote não está disponível para esta operação."
            });
            return View(input);
        }

        TempData["InventoryStatus"] = "A movimentação foi registrada no histórico.";
        return RedirectToAction(nameof(Details), new { id = input.StockLotId });
    }

    [HttpGet]
    public async Task<IActionResult> EditLot(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var lot = await GetOwnedLots(ownerUserId)
            .SingleOrDefaultAsync(item => item.Id == id);
        return lot is null
            ? NotFound()
            : View(new StockLotEditViewModel
            {
                Id = lot.Id,
                MinimumQuantity = lot.MinimumQuantity,
                ExpiresOn = lot.ExpiresOn,
                StorageLocation = lot.StorageLocation
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditLot(int id, StockLotEditViewModel input)
    {
        if (id != input.Id)
        {
            return BadRequest();
        }

        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var lot = await GetOwnedLots(ownerUserId).SingleOrDefaultAsync(item => item.Id == id);
        if (lot is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        lot.MinimumQuantity = input.MinimumQuantity;
        lot.ExpiresOn = input.ExpiresOn;
        lot.StorageLocation = NormalizeOptional(input.StorageLocation);
        try
        {
            await dbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(string.Empty,
                "O lote foi alterado simultaneamente. Atualize a página antes de tentar novamente.");
            return View(input);
        }

        TempData["InventoryStatus"] = "Os dados de controle do lote foram atualizados.";
        return RedirectToAction(nameof(Details), new { id = lot.Id });
    }

    private IQueryable<StockLot> GetOwnedLots(string ownerUserId) =>
        dbContext.StockLots.Where(lot => lot.OwnerUserId == ownerUserId
            && lot.Property.OwnerUserId == ownerUserId);

    private IQueryable<StockLotListItemViewModel> ProjectLotItems(IQueryable<StockLot> query) =>
        query.AsNoTracking().Select(lot => new StockLotListItemViewModel
        {
            Id = lot.Id,
            PropertyId = lot.PropertyId,
            ProductId = lot.ProductId,
            PropertyName = lot.Property.Name,
            ProductName = lot.Product.Name,
            Category = lot.Product.Category,
            UnitOfMeasure = lot.Product.UnitOfMeasure,
            LotNumber = lot.LotNumber,
            AvailableQuantity = lot.AvailableQuantity,
            MinimumQuantity = lot.MinimumQuantity,
            ExpiresOn = lot.ExpiresOn,
            StorageLocation = lot.StorageLocation
        });

    private IQueryable<StockLotDetailsViewModel> ProjectLotDetails(string ownerUserId) =>
        GetOwnedLots(ownerUserId)
            .AsNoTracking()
            .Select(lot => new StockLotDetailsViewModel
            {
                Id = lot.Id,
                PropertyId = lot.PropertyId,
                ProductId = lot.ProductId,
                PropertyName = lot.Property.Name,
                ProductName = lot.Product.Name,
                Category = lot.Product.Category,
                UnitOfMeasure = lot.Product.UnitOfMeasure,
                LotNumber = lot.LotNumber,
                AvailableQuantity = lot.AvailableQuantity,
                MinimumQuantity = lot.MinimumQuantity,
                ExpiresOn = lot.ExpiresOn,
                StorageLocation = lot.StorageLocation
            });

    private async Task PopulateReceiveOptionsAsync(
        StockLotReceiveViewModel model,
        string ownerUserId)
    {
        model.Properties = await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId)
            .OrderBy(property => property.Name)
            .Select(property => new PropertyOptionViewModel
            {
                Id = property.Id,
                Name = property.Name
            })
            .ToListAsync();
        model.Products = await GetOwnedProducts(ownerUserId);
    }

    private async Task<IReadOnlyList<AgriculturalProductOptionViewModel>> GetOwnedProducts(
        string ownerUserId) =>
        await dbContext.AgriculturalProducts
            .AsNoTracking()
            .Where(product => product.OwnerUserId == ownerUserId)
            .OrderBy(product => product.Name)
            .Select(product => new AgriculturalProductOptionViewModel
            {
                Id = product.Id,
                Name = product.Name,
                UnitOfMeasure = product.UnitOfMeasure
            })
            .ToListAsync();

    private async Task<IReadOnlyList<PropertyOptionViewModel>> GetOwnedProperties(
        string ownerUserId) =>
        await dbContext.Properties
            .AsNoTracking()
            .Where(property => property.OwnerUserId == ownerUserId)
            .OrderBy(property => property.Name)
            .Select(property => new PropertyOptionViewModel
            {
                Id = property.Id,
                Name = property.Name
            })
            .ToListAsync();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
