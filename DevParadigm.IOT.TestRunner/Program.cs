using DevParadigm.Basement.Units;
using DevParadigm.Common.Results;
using DevParadigm.Infrastructure;
using DevParadigm.Interface;
using DevParadigm.IOT;
using DevParadigm.IOT.Contexts;
using DevParadigm.IOT.DbContexts;
using DevParadigm.IOT.Handlers;
using DevParadigm.IOT.Models;
using DevParadigm.IOT.Repositories;
using DevParadigm.IOT.TestRunner;
using DevParadigm.IOT.TestRunner.Mocks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

// 1. Setup Host
var builder = Host.CreateApplicationBuilder(args);

// Load Configuration
builder.Configuration.Sources.Clear();
builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);

// Add IoT Services (Configuration-driven)
builder.Services.AddIoT(builder.Configuration);

// Add DbContexts (InMemory for testing)
builder.Services.AddDbContext<IoTWriteDbContext>(options => 
    options.UseInMemoryDatabase("IoTWriteDb")
           .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));
builder.Services.AddDbContext<IoTReadDbContext>(options => 
    options.UseInMemoryDatabase("IoTReadDb")
           .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

// Add Business Core Services
builder.Services.AddSingleton<IUnifiedGradedValidator, UnifiedGradedValidator>();
builder.Services.AddSingleton<IFunctionalValidationAdapter<LoadingInput, BusinessUnit>, MockFunctionalValidationAdapter<LoadingInput, BusinessUnit>>();

// Add Handler Dependencies
builder.Services.AddSingleton<IEntityBuilder<LoadingInput, LoadingTask>, MockLoadingEntityBuilder>();

// Use Real Repository and Transaction Manager with InMemory DB
builder.Services.AddScoped<IRepository<LoadingTask, Guid>, LoadingRepository>();
builder.Services.AddScoped<ITransactionManager, EfTransactionManager<IoTWriteDbContext>>();
builder.Services.AddScoped<object>(sp => sp.GetRequiredService<IoTWriteDbContext>());

// Register Handler
builder.Services.AddTransient<MaterialLoadingHandler>();

var host = builder.Build();

// Start IoT Services (Connects to devices)
await host.StartAsync();

// 2. Execute Logic
Console.WriteLine("\n=== RUNNING MATERIAL LOADING HANDLER DEMO ===");
var handler = host.Services.GetRequiredService<MaterialLoadingHandler>();

var input = new LoadingInput
{
    DeviceId = "PLC01",
    MaterialId = "MAT-2025-001",
    Quantity = 100
};

var userInfo = new UserInfo("TEST_USER", "Test Runner", 1);

try
{
    var result = await handler.ExecuteAsync(input, userInfo);

    if (result.Success)
    {
        Console.WriteLine($"SUCCESS: {result.Data?.Message}");
    }
    else
    {
        Console.WriteLine($"FAILURE: {result.Message}");
        if (result.Errors != null)
        {
            foreach (var err in result.Errors)
            {
                Console.WriteLine($" - {err}");
            }
        }
    }
}
catch (Exception ex)
{
    Console.WriteLine($"EXCEPTION: {ex.Message}");
    Console.WriteLine(ex.StackTrace);
}

await host.StopAsync();
