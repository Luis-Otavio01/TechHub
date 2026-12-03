using AgroVisionHub.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace AgroVisionHub.Services;

public sealed class RelationshipDependencyChecker(ApplicationDbContext dbContext)
    : IRelationshipDependencyChecker
{
    public async Task<bool> HasDependentsAsync<TEntity>(int entityId)
        where TEntity : class
    {
        var principalEntity = dbContext.Model.FindEntityType(typeof(TEntity));
        var primaryKey = principalEntity?.FindPrimaryKey();
        if (principalEntity is null
            || primaryKey is null
            || primaryKey.Properties.Count != 1
            || primaryKey.Properties[0].ClrType != typeof(int))
        {
            return false;
        }

        var sqlHelper = dbContext.GetService<ISqlGenerationHelper>();
        var principalTableName = principalEntity.GetTableName();
        if (principalTableName is null)
        {
            return false;
        }

        var principalStore = StoreObjectIdentifier.Table(
            principalTableName,
            principalEntity.GetSchema());
        var primaryKeyColumn = primaryKey.Properties[0].GetColumnName(principalStore);
        if (primaryKeyColumn is null)
        {
            return false;
        }

        var foreignKeys = dbContext.Model.GetEntityTypes()
            .SelectMany(entityType => entityType.GetForeignKeys())
            .Where(foreignKey => foreignKey.PrincipalEntityType == principalEntity);

        foreach (var foreignKey in foreignKeys)
        {
            var dependentEntity = foreignKey.DeclaringEntityType;
            var tableName = dependentEntity.GetTableName();
            if (tableName is null)
            {
                continue;
            }

            var storeObject = StoreObjectIdentifier.Table(tableName, dependentEntity.GetSchema());
            var dependentColumns = foreignKey.Properties
                .Select(property => property.GetColumnName(storeObject))
                .ToArray();
            var principalColumns = foreignKey.PrincipalKey.Properties
                .Select(property => property.GetColumnName(principalStore))
                .ToArray();
            if (dependentColumns.Length != principalColumns.Length
                || dependentColumns.Any(string.IsNullOrWhiteSpace)
                || principalColumns.Any(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            // A junção também detecta FKs compostas que apontam para chaves alternativas.
            var dependentTable = sqlHelper.DelimitIdentifier(tableName, dependentEntity.GetSchema());
            var principalTable = sqlHelper.DelimitIdentifier(
                principalTableName,
                principalEntity.GetSchema());
            var joinConditions = dependentColumns
                .Zip(principalColumns)
                .Select(columns =>
                    $"[dependent].{sqlHelper.DelimitIdentifier(columns.First!)} = "
                    + $"[principal].{sqlHelper.DelimitIdentifier(columns.Second!)}");
            var primaryKeyIdentifier = sqlHelper.DelimitIdentifier(primaryKeyColumn);
            var sql = $"SELECT TOP (1) CAST(1 AS int) AS [Value] "
                + $"FROM {dependentTable} AS [dependent] "
                + $"INNER JOIN {principalTable} AS [principal] ON {string.Join(" AND ", joinConditions)} "
                + $"WHERE [principal].{primaryKeyIdentifier} = {{0}}";
            if (await dbContext.Database.SqlQueryRaw<int>(sql, entityId).AnyAsync())
            {
                return true;
            }
        }

        return false;
    }
}
