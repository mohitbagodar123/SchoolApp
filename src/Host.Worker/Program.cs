var builder = Host.CreateApplicationBuilder(args);

// Register Worker Services (Hangfire server, outbox poller)
var host = builder.Build();

Console.WriteLine("Vidyalaya Background Worker started. App__Role=" + (Environment.GetEnvironmentVariable("App__Role") ?? "worker"));

await host.RunAsync();
