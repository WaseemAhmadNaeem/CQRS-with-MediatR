using MediatR;

namespace CRQS.Queries
{
    public record GetOrderByIdQuery(int Id) : IRequest<Models.Order>;
}
