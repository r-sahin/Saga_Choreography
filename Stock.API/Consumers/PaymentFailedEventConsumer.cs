using MassTransit;
using MongoDB.Driver;
using Shared.Events;
using Stock.API.Services;

namespace Stock.API.Consumers
{
    public class PaymentFailedEventConsumer (MongoDbService mongoDbService) : IConsumer<PaymentFailedEvent>
    {
        public async Task Consume(ConsumeContext<PaymentFailedEvent> context)
        {
            var stocks=mongoDbService.GetCollection<Models.Entities.Stock>();   
            foreach (var item in context.Message.OrderItems)
            {
                var stock = await (await stocks.FindAsync(x => x.ProductId == item.ProductId.ToString())).FirstOrDefaultAsync();
                if(stock != null)
                {
                    stock.Count += item.Count;
                    await stocks.FindOneAndReplaceAsync(x => x.ProductId == item.ProductId.ToString(), stock);
                }
            }
        }
    }
}
