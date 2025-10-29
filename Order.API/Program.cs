using MassTransit;
using Microsoft.EntityFrameworkCore;
using Order.API.Consumers;
using Order.API.Contexts;
using Order.API.Models.Entities;
using Order.API.ViewModels;
using Shared.Events;
using Shared.Events.Messages;
using Shared.RabbitMQ;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<OrderDbContext>(opt =>
{
    opt.UseSqlServer(builder.Configuration.GetConnectionString("connection"));
});

builder.Services.AddMassTransit(configurator =>
{
    configurator.AddConsumer<PaymentFailedEventConsumer>();
    configurator.AddConsumer<PaymentCompletedEventConsumer>();
    configurator.AddConsumer<StockNotReservedEventConsumer>();
    configurator.UsingRabbitMq((context, _configure) =>
    {
        _configure.Host(builder.Configuration["RabbitMQ"]);
        _configure.ReceiveEndpoint(RabbitMQSettings.Order_PaymentCompletedEvent, e => e.ConfigureConsumer<PaymentCompletedEventConsumer>(context));
        _configure.ReceiveEndpoint(RabbitMQSettings.Order_PaymentFailedEvent, e => e.ConfigureConsumer<PaymentFailedEventConsumer>(context));
        _configure.ReceiveEndpoint(RabbitMQSettings.Order_StockNotReservedEvent, e => e.ConfigureConsumer<StockNotReservedEventConsumer>(context));
    });
});
var app = builder.Build();

app.MapPost("/create-order", async (OrderDbContext context, CreateOrderViewModel model, IPublishEndpoint publishEndpoint) =>
{
    Order.API.Models.Entities.Order order = new()
    {
        BuyerId = Guid.Parse(model.BuyerId),
        CreatedDate = DateTime.Now,
        OrderStatus = Order.API.Enums.OrderStatus.Suspend,
        OrderItems = model.OrderItems.Select(x => new Order.API.Models.Entities.OrderItem()
        {
            Count = x.Count,
            Price = x.Price,
            ProductId=Guid.Parse(x.ProductId)
        }).ToList(), 
        TotalPrice=model.OrderItems.Sum(x=>x.Price*x.Count),
    };
    await context.Orders.AddAsync(order);
    await context.SaveChangesAsync();

    OrderCreatedEvent orderCreatedEvent = new()
    {
        BuyerId= order.BuyerId,
        OrderId=order.Id,
        TotalPrice=order.OrderItems.Sum(x=>x.Count*x.Price),
        OrderItems=order.OrderItems.Select(x=>new OrderItemMessage()
        {
            Price=x.Price,
             Count=x.Count,
             ProductId= x.ProductId
        }).ToList()
    };

    await publishEndpoint.Publish(orderCreatedEvent);
});



app.UseSwagger();
app.UseSwaggerUI();




app.Run();
