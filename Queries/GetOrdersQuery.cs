using CRQS.Models;
using MediatR;

namespace CRQS.Queries
{
    public record GetOrdersQuery : IRequest<IEnumerable<Order>>;
}
