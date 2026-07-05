using CRQS.Commands;
using CRQS.Notifications;
using CRQS.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CRQS.Controllers
{
    [Route("api/Orders")]
    public class OrderController : ControllerBase
    {
        private readonly ISender _sender;
        private readonly IPublisher _publisher;

        public OrderController(ISender sender, IPublisher publisher)
        {
            _sender = sender;
            _publisher = publisher;
        }

        [HttpGet]
        public async Task<IEnumerable<Models.Order>> Get()
        {
            var orders = await _sender.Send(new GetOrdersQuery());
            return orders;
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Models.Order>> GetOrder(int id)
        {
            var order = await _sender.Send(new GetOrderByIdQuery(id));
            return order;
        }

        [HttpPost]
        public async Task<ActionResult<Models.Order>> CreateOrder([FromBody] Models.Order order)
        {
            var createdOrder = await _sender.Send(new AddOrderCommand(order));
            await _publisher.Publish(new UpdateInventoryNotification(createdOrder));
            return await Task.FromResult(createdOrder);
        }
    }
}
