using DevParadigm.Common.Attribute;
using DevParadigm.Infrastructure.Data.Repositories.EF;
using DevParadigm.IOT.DbContexts;
using DevParadigm.IOT.Models;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace DevParadigm.IOT.Repositories;

[Service(ServiceLifetime.Scoped)]
public class LoadingRepository : EfRepository<LoadingTask, Guid, IoTWriteDbContext, IoTReadDbContext>
{
    public LoadingRepository(IoTWriteDbContext writeDbContext, IoTReadDbContext readDbContext)
        : base(writeDbContext, readDbContext)
    {
    }
}
