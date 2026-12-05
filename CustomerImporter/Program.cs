using CustomerImporter.BackgroundServices;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddHostedService<CustomerImportBackgroundService>();

var host = builder.Build();

host.Run();
