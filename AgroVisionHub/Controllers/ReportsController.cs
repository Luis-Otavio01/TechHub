using System.Globalization;
using System.Text;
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
public sealed class ReportsController(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager) : Controller
{
    private const int MaximumReportRows = 10_000;

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Operations(AgriculturalOperationsReportViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest("Os filtros informados são inválidos.");
        }

        var invalidFilter = await ValidateFiltersAsync(ownerUserId, model);
        if (invalidFilter is not null)
        {
            return invalidFilter;
        }

        await PopulateOptionsAsync(model, ownerUserId);
        var rows = await CreateOperationsQuery(ownerUserId, model)
            .OrderByDescending(operation => operation.OperationDate)
            .ThenByDescending(operation => operation.Id)
            .Select(ProjectReportItem)
            .Take(MaximumReportRows + 1)
            .ToListAsync();

        model.RecordLimitExceeded = rows.Count > MaximumReportRows;
        model.Operations = rows.Take(MaximumReportRows).ToList();
        return View(model);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> OperationsCsv(
        int? propertyId = null,
        int? fieldId = null,
        DateOnly? startDate = null,
        DateOnly? endDate = null)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest("Os filtros informados são inválidos.");
        }

        var filter = new AgriculturalOperationsReportViewModel
        {
            PropertyId = propertyId,
            FieldId = fieldId,
            StartDate = startDate,
            EndDate = endDate
        };
        var invalidFilter = await ValidateFiltersAsync(ownerUserId, filter);
        if (invalidFilter is not null)
        {
            return invalidFilter;
        }

        var rows = await CreateOperationsQuery(ownerUserId, filter)
            .OrderByDescending(operation => operation.OperationDate)
            .ThenByDescending(operation => operation.Id)
            .Select(ProjectReportItem)
            .Take(MaximumReportRows + 1)
            .ToListAsync();
        if (rows.Count > MaximumReportRows)
        {
            return BadRequest(
                $"O relatório excede {MaximumReportRows} registros. Aplique filtros mais específicos.");
        }

        var csv = new StringBuilder();
        AppendCsvRow(csv,
        [
            "ID",
            "Data",
            "Propriedade",
            "Talhão",
            "Produto",
            "Lote",
            "Quantidade",
            "Unidade",
            "Área tratada (ha)",
            "Dose/ha",
            "Trator",
            "Implemento",
            "Operador",
            "Situação",
            "Observações"
        ]);

        foreach (var row in rows)
        {
            AppendCsvRow(csv,
            [
                row.Id.ToString(CultureInfo.InvariantCulture),
                row.OperationDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                row.PropertyName,
                row.FieldName,
                row.ProductName,
                row.LotNumber,
                row.QuantityUsed.ToString(CultureInfo.InvariantCulture),
                row.UnitOfMeasure,
                row.AreaTreatedHectares.ToString(CultureInfo.InvariantCulture),
                row.DosePerHectare?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
                row.TractorName ?? string.Empty,
                row.ImplementName ?? string.Empty,
                row.OperatorName,
                GetStatusLabel(row.Status),
                row.Notes ?? string.Empty
            ]);
        }

        var encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        var contents = encoding.GetPreamble().Concat(encoding.GetBytes(csv.ToString())).ToArray();
        var fileName = $"agrovision-operacoes-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";
        return File(contents, "text/csv; charset=utf-8", fileName);
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> OperationsPrint(AgriculturalOperationsReportViewModel model)
    {
        var ownerUserId = userManager.GetUserId(User);
        if (ownerUserId is null)
        {
            return Challenge();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest("Os filtros informados são inválidos.");
        }

        var invalidFilter = await ValidateFiltersAsync(ownerUserId, model);
        if (invalidFilter is not null)
        {
            return invalidFilter;
        }

        await PopulateOptionsAsync(model, ownerUserId);
        var rows = await CreateOperationsQuery(ownerUserId, model)
            .OrderByDescending(operation => operation.OperationDate)
            .ThenByDescending(operation => operation.Id)
            .Select(ProjectReportItem)
            .Take(MaximumReportRows + 1)
            .ToListAsync();
        if (rows.Count > MaximumReportRows)
        {
            return BadRequest(
                $"O relatório excede {MaximumReportRows} registros. Aplique filtros mais específicos.");
        }

        model.Operations = rows;
        return View("OperationsPrint", model);
    }

    private async Task<IActionResult?> ValidateFiltersAsync(
        string ownerUserId,
        AgriculturalOperationsReportViewModel model)
    {
        if (model.StartDate.HasValue
            && model.EndDate.HasValue
            && model.StartDate > model.EndDate)
        {
            return BadRequest("A data inicial não pode ser posterior à data final.");
        }

        if (model.PropertyId.HasValue
            && !await dbContext.Properties.AnyAsync(property =>
                property.Id == model.PropertyId.Value
                && property.OwnerUserId == ownerUserId))
        {
            return NotFound();
        }

        if (model.FieldId.HasValue
            && !await dbContext.Fields.AnyAsync(field =>
                field.Id == model.FieldId.Value
                && field.Property.OwnerUserId == ownerUserId
                && (!model.PropertyId.HasValue
                    || field.PropertyId == model.PropertyId.Value)))
        {
            return NotFound();
        }

        return null;
    }

    private IQueryable<AgriculturalOperation> CreateOperationsQuery(
        string ownerUserId,
        AgriculturalOperationsReportViewModel filter)
    {
        var query = dbContext.AgriculturalOperations
            .AsNoTracking()
            .Where(operation => operation.OwnerUserId == ownerUserId
                && operation.Property.OwnerUserId == ownerUserId);

        if (filter.PropertyId.HasValue)
        {
            query = query.Where(operation => operation.PropertyId == filter.PropertyId.Value);
        }

        if (filter.FieldId.HasValue)
        {
            query = query.Where(operation => operation.FieldId == filter.FieldId.Value);
        }

        if (filter.StartDate.HasValue)
        {
            query = query.Where(operation => operation.OperationDate >= filter.StartDate.Value);
        }

        if (filter.EndDate.HasValue)
        {
            query = query.Where(operation => operation.OperationDate <= filter.EndDate.Value);
        }

        return query;
    }

    private async Task PopulateOptionsAsync(
        AgriculturalOperationsReportViewModel model,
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

        model.Fields = await dbContext.Fields
            .AsNoTracking()
            .Where(field => field.Property.OwnerUserId == ownerUserId
                && (!model.PropertyId.HasValue
                    || field.PropertyId == model.PropertyId.Value))
            .OrderBy(field => field.Property.Name)
            .ThenBy(field => field.Name)
            .Select(field => new FieldOptionViewModel
            {
                Id = field.Id,
                PropertyId = field.PropertyId,
                Name = field.Name,
                PropertyName = field.Property.Name
            })
            .ToListAsync();
    }

    private static readonly System.Linq.Expressions.Expression<
        Func<AgriculturalOperation, AgriculturalOperationReportItemViewModel>> ProjectReportItem =
        operation => new AgriculturalOperationReportItemViewModel
        {
            Id = operation.Id,
            OperationDate = operation.OperationDate,
            PropertyName = operation.Property.Name,
            FieldName = operation.Field.Name,
            ProductName = operation.Product.Name,
            UnitOfMeasure = operation.Product.UnitOfMeasure,
            LotNumber = operation.StockLot.LotNumber,
            QuantityUsed = operation.QuantityUsed,
            AreaTreatedHectares = operation.AreaTreatedHectares,
            DosePerHectare = operation.DosePerHectare,
            TractorName = operation.Tractor == null ? null : operation.Tractor.Name,
            ImplementName = operation.Implement == null ? null : operation.Implement.Name,
            OperatorName = operation.OperatorName,
            Status = operation.Status,
            Notes = operation.Notes
        };

    private static void AppendCsvRow(StringBuilder output, IEnumerable<string> values)
    {
        output.AppendJoin(',', values.Select(EscapeCsvField)).AppendLine();
    }

    private static string EscapeCsvField(string value)
    {
        var firstNonWhitespace = value
            .TrimStart('\uFEFF')
            .FirstOrDefault(character => !char.IsWhiteSpace(character));
        if (firstNonWhitespace is '=' or '+' or '-' or '@' or '\t' or '\r')
        {
            value = "'" + value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static string GetStatusLabel(AgriculturalOperationStatus status) =>
        status switch
        {
            AgriculturalOperationStatus.Confirmed => "Confirmada",
            _ => "Pendente"
        };
}
