namespace SecureEduApi.Application;

// CQRS Base Interfaces
public interface ICommandHandler<TCommand> where TCommand : ICommand
{
    Task<bool> ExecuteAsync(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<TQuery, TResult> where TQuery : IQuery
{
    Task<TResult> ExecuteAsync(TQuery query, CancellationToken cancellationToken);
}

public interface ICommand
{
    public Guid Id { get; }
}

public interface IQuery
{
    public Guid Id { get; }
}
