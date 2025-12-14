using DevParadigm.IOT.Abstractions;
using DevParadigm.IOT.Abstractions.Config;
using DevParadigm.IOT.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DevParadigm.IOT
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddIoT(this IServiceCollection services, IConfiguration configuration)
        {
            // 绑定配置
            services.Configure<List<IoTDeviceConfig>>(configuration.GetSection("IoTDevices"));
            
            // 注册核心服务
            services.AddSingleton<IDeviceFactory, DeviceFactory>();
            services.AddSingleton<IDeviceManager, DeviceManager>();
            
            // 注册后台初始化服务
            services.AddHostedService<IoTInitializationService>();
            
            return services;
        }
    }

    public class IoTInitializationService : IHostedService
    {
        private readonly IDeviceManager _deviceManager;

        public IoTInitializationService(IDeviceManager deviceManager)
        {
            _deviceManager = deviceManager;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await _deviceManager.InitializeAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
