using Amazon.S3;
using eventsynс.Application.Interfaces.Storage;
using eventsynс.Integrations.S3;

namespace eventsynс.Startup;

internal static class S3EventImageStorageExtensions
{
    internal static void AddS3EventImageStorage(this IServiceCollection services)
    {
        services.AddSingleton<IAmazonS3>(provider =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();

            return new AmazonS3Client(
                configuration["ObjectStorage:AccessKeyId"],
                configuration["ObjectStorage:SecretAccessKey"],
                new AmazonS3Config
                {
                    ServiceURL = "https://s3.yandexcloud.net",
                    AuthenticationRegion = "ru-central1",
                    ForcePathStyle = true
                });
        });
        services.AddSingleton(provider => new Lazy<IAmazonS3>(provider.GetRequiredService<IAmazonS3>));
        services.AddSingleton<IEventImageStorage, EventImageStorage>();
    }
}
