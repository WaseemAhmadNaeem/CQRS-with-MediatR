using CRQS.Data;
using CRQS.Models;
using CRQS.Queries;
using MediatR;

namespace CRQS.Handlers
{
    public class GetOrderByIdHandler : IRequestHandler<GetOrderByIdQuery, Order>
    {
        private readonly FakeDataStore _fakeDataStore;

        public GetOrderByIdHandler(FakeDataStore fakeDataStore) => _fakeDataStore = fakeDataStore;

        public async Task<Order> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
        {
            var response = _fakeDataStore.GetOrderById(request.Id);
            return await Task.FromResult(response);
        }
    }
}
