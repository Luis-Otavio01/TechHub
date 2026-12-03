using AgroVisionHub.Data;
using AgroVisionHub.Identity;
using AgroVisionHub.Models.Entities;
using AgroVisionHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgroVisionHub.Controllers;

[Authorize]
public sealed class AgriculturalProductsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(AgriculturalProductIndexViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var query = dbContext.AgriculturalProducts
            .AsNoTracking()
            .Where(product => product.OwnerUserId == ownerUserId);
        if (ModelState.IsValid && model.Category.HasValue
            && Enum.IsDefined(model.Category.Value))
        {
            query = query.Where(product => product.Category == model.Category.Value);
        }

        model.Products = await query
            .OrderBy(product => product.Name)
            .Select(product => new AgriculturalProductListItemViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Manufacturer = product.Manufacturer,
                Category = product.Category,
                UnitOfMeasure = product.UnitOfMeasure,
                ActiveIngredient = product.ActiveIngredient,
                StockLotCount = product.StockLots.Count()
            })
            .ToListAsync();

        return View(model);
    }

    [HttpGet]
    public IActionResult Create() => View(new AgriculturalProductCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AgriculturalProductCreateViewModel input)
    {
        if (!ModelState.IsValid)
        {
            return View(input);
        }

        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var product = new AgriculturalProduct
        {
            Name = input.Name.Trim(),
            Manufacturer = NormalizeOptional(input.Manufacturer),
            Category = input.Category,
            UnitOfMeasure = input.UnitOfMeasure.Trim(),
            Description = NormalizeOptional(input.Description),
            ActiveIngredient = NormalizeOptional(input.ActiveIngredient),
            OwnerUserId = ownerUserId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        dbContext.AgriculturalProducts.Add(product);
        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = product.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var product = await dbContext.AgriculturalProducts
            .AsNoTracking()
            .Where(item => item.Id == id && item.OwnerUserId == ownerUserId)
            .Select(item => new AgriculturalProductDetailsViewModel
            {
                Id = item.Id,
                Name = item.Name,
                Manufacturer = item.Manufacturer,
                Category = item.Category,
                UnitOfMeasure = item.UnitOfMeasure,
                Description = item.Description,
                ActiveIngredient = item.ActiveIngredient
            })
            .SingleOrDefaultAsync();
        if (product is null)
        {
            return NotFound();
        }

        product.StockLots = await GetOwnedStockLots(ownerUserId)
            .Where(lot => lot.ProductId == id)
            .OrderBy(lot => lot.PropertyName)
            .ThenBy(lot => lot.LotNumber)
            .ToListAsync();

        return View(product);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        var product = await dbContext.AgriculturalProducts
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == id && item.OwnerUserId == ownerUserId);
        return product is null
            ? NotFound()
            : View(new AgriculturalProductEditViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Manufacturer = product.Manufacturer,
                Category = product.Category,
                UnitOfMeasure = product.UnitOfMeasure,
                Description = product.Description,
                ActiveIngredient = product.ActiveIngredient
            });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AgriculturalProductEditViewModel input)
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

        var product = await dbContext.AgriculturalProducts
            .SingleOrDefaultAsync(item => item.Id == id && item.OwnerUserId == ownerUserId);
        if (product is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(input);
        }

        product.Name = input.Name.Trim();
        product.Manufacturer = NormalizeOptional(input.Manufacturer);
        product.Category = input.Category;
        product.UnitOfMeasure = input.UnitOfMeasure.Trim();
        product.Description = NormalizeOptional(input.Description);
        product.ActiveIngredient = NormalizeOptional(input.ActiveIngredient);
        product.UpdatedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = product.Id });
    }

    private IQueryable<StockLotListItemViewModel> GetOwnedStockLots(string ownerUserId) =>
        dbContext.StockLots
            .AsNoTracking()
            .Where(lot => lot.OwnerUserId == ownerUserId
                && lot.Property.OwnerUserId == ownerUserId)
            .Select(lot => new StockLotListItemViewModel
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

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
