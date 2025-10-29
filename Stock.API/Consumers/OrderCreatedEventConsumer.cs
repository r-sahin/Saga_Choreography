using MassTransit;
using MassTransit.Initializers;
using MongoDB.Driver;
using Shared.Events;
using Shared.RabbitMQ;
using Stock.API.Models.Entities;
using Stock.API.Services;

namespace Stock.API.Consumers
{
    public class OrderCreatedEventConsumer(MongoDbService mongoDbService, ISendEndpointProvider sendEndpointProvider, IPublishEndpoint publishEndpoint) : IConsumer<OrderCreatedEvent>
    {
        public async Task Consume(ConsumeContext<OrderCreatedEvent> context)
        {
            List<bool> stockResult = new();

          IMongoCollection<Models.Entities.Stock> collection=  mongoDbService.GetCollection<Models.Entities.Stock>();


            foreach (var item in context.Message.OrderItems)
            {
                stockResult.Add(await (await collection.FindAsync(x => x.ProductId == item.ProductId.ToString() && x.Count > item.Count)).AnyAsync());
            }

            if (stockResult.TrueForAll(x => x.Equals(true)))
            {
                foreach (var item in context.Message.OrderItems)
                {
                    Models.Entities.Stock stock= await (await collection.FindAsync(x => x.ProductId == item.ProductId.ToString())).FirstOrDefaultAsync();
                    stock.Count -= item.Count;
                    await collection.FindOneAndReplaceAsync(x => x.ProductId == item.ProductId.ToString(), stock);

                }
               
               var sendEndpoint= await sendEndpointProvider.GetSendEndpoint(new Uri($"queue:{RabbitMQSettings.Payment_StockReservedEvent}"));

                StockReservedEvent stockReservedEvent = new()
                {
                    BuyerId = context.Message.BuyerId,
                    OrderId = context.Message.OrderId,
                    TotalPrice = context.Message.TotalPrice,
                    OrderItems = context.Message.OrderItems
                };

                await sendEndpoint.Send(stockReservedEvent);

            }
            else
            {
                StockNotReserved stockNotReserved = new()
                {
                    BuyerId=context.Message.BuyerId,
                    OrderId=context.Message.OrderId,    
                    Message="Stok miktarı yetersiz..."
                };
                await publishEndpoint.Publish(stockNotReserved);    
            }
        }
    }
}
