using MassTransit;
using MongoDB.Driver;
using Shared.RabbitMQ;
using Stock.API.Consumers;
using Stock.API.Models.Entities;
using Stock.API.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMassTransit(configurator =>
{
    configurator.AddConsumer<PaymentFailedEventConsumer>();
    configurator.AddConsumer<OrderCreatedEventConsumer>();
    configurator.UsingRabbitMq((context, _configurator) =>
    {
        _configurator.Host(builder.Configuration["RabbitMQ"]);
        _configurator.ReceiveEndpoint(RabbitMQSettings.Stock_OrderCreatedEvent, e => e.ConfigureConsumer<OrderCreatedEventConsumer>(context));
        _configurator.ReceiveEndpoint(RabbitMQSettings.Stock_PaymentFailedEvent,e=>e.ConfigureConsumer<PaymentFailedEventConsumer>(context));   
    });
});
builder.Services.AddTransient<MongoDbService>();

var app = builder.Build();

using IServiceScope scoper = app.Services.CreateScope();
MongoDbService mongoDbService=scoper.ServiceProvider.GetService<MongoDbService>();
var stockCollection = mongoDbService.GetCollection<Stock.API.Models.Entities.Stock>();

if(!stockCollection.FindSync(x=>true).Any())
{
    await stockCollection.InsertOneAsync(new Stock.API.Models.Entities.Stock(){ Id=Guid.NewGuid().ToString(),ProductId =Guid.NewGuid().ToString(), Count=100 });
    await stockCollection.InsertOneAsync(new Stock.API.Models.Entities.Stock(){ Id = Guid.NewGuid().ToString(), ProductId =Guid.NewGuid().ToString(), Count=200 });
    await stockCollection.InsertOneAsync(new Stock.API.Models.Entities.Stock(){ Id = Guid.NewGuid().ToString(), ProductId =Guid.NewGuid().ToString(), Count=50 });
    await stockCollection.InsertOneAsync(new Stock.API.Models.Entities.Stock(){ Id = Guid.NewGuid().ToString(), ProductId =Guid.NewGuid().ToString(), Count=70 });
    await stockCollection.InsertOneAsync(new Stock.API.Models.Entities.Stock(){ Id = Guid.NewGuid().ToString(), ProductId =Guid.NewGuid().ToString(), Count=10 });

   
    
}

app.Run();
