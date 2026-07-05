using CRQS.Models;
using MediatR;

namespace CRQS.Commands
{
    public record AddOrderCommand(Order Order) : IRequest<Order>;
}
