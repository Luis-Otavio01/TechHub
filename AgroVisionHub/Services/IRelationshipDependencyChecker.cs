namespace AgroVisionHub.Services;

public interface IRelationshipDependencyChecker
{
    Task<bool> HasDependentsAsync<TEntity>(int entityId) where TEntity : class;
}
