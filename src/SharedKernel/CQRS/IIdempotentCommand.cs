namespace School.SharedKernel.CQRS;

public interface IIdempotentCommand<TResult> : ICommand<TResult>
{
    Guid OpId { get; }
}
