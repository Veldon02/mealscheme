namespace MealScheme.Application.Abstractions;

/// <summary>Handles one query. Consumers depend on this and never on the handler class.</summary>
public interface IQueryHandler<in TQuery, TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken cancellationToken);
}
