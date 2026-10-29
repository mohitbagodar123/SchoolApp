using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using School.Host.Worker.Workers;
using School.Messaging.Infrastructure;
using School.SharedKernel;

var builder = Host.CreateApplicationBuilder(args);

// Register SharedKernel (CQRS, multi-tenancy, outbox)
builder.Services.AddSharedKernel();

// Register Messaging Module
builder.Services.AddMessagingModule(builder.Configuration);

// Register Outbox Processor Background Worker
builder.Services.AddHostedService<OutboxProcessorWorker>();

var host = builder.Build();

Console.WriteLine("Vidyalaya Background Worker started. App__Role=" + (Environment.GetEnvironmentVariable("App__Role") ?? "worker"));

await host.RunAsync();
