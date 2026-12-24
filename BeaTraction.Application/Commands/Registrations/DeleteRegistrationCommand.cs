using MediatR;

namespace BeaTraction.Application.Commands.Registrations;

public record DeleteRegistrationCommand(Guid Id, Guid RequestedBy, bool IsAdmin) : IRequest<bool>;
