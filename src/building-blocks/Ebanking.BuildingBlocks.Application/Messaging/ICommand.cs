using MediatR;

namespace Ebanking.BuildingBlocks.Application.Messaging;

public interface ICommand : IRequest { }
public interface ICommand<TResponse> : IRequest<TResponse> { }
public interface IQuery<TResponse> : IRequest<TResponse> { }
