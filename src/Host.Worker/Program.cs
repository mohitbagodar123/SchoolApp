using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using School.Academics.Infrastructure;
using School.Fees.Infrastructure;
using School.Host.Worker.Workers;
using School.Identity.Infrastructure;
using School.Messaging.Infrastructure;
using School.Records.Infrastructure;
using School.SharedKernel;
using School.Tenancy.Infrastructure;

var builder = Host.CreateApplicationBuilder(args);

// Register SharedKernel (CQRS, multi-tenancy, outbox DbContext)
builder.Services.AddSharedKernel(builder.Configuration);

// Register Module dependencies required by background messaging, schedulers & audience resolution
builder.Services.AddIdentityModule(builder.Configuration);
builder.Services.AddTenancyModule(builder.Configuration);
builder.Services.AddRecordsModule(builder.Configuration);
builder.Services.AddAcademicsModule(builder.Configuration);
builder.Services.AddFeesModule(builder.Configuration);
builder.Services.AddMessagingModule(builder.Configuration);

// Register Outbox Processor & Daily Scheduled Jobs Workers
builder.Services.AddHostedService<OutboxProcessorWorker>();
builder.Services.AddHostedService<DailyScheduledJobsWorker>();

var host = builder.Build();

Console.WriteLine("Vidyalaya Background Worker started. App__Role=" + (Environment.GetEnvironmentVariable("App__Role") ?? "worker"));

await host.RunAsync();
