using FileStorage.Application.ReadStores;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;
using FileStorage.Infrastructure.EF;
using FileStorage.Infrastructure.ReadStores;
using FileStorage.Infrastructure.Repositories;
using FileStorage.Infrastructure.Services;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FileStorage.API;

public static class FileStorageModule
{
    public static IServiceCollection AddFileStorageModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add DbContext
        services.AddDbContext<FileStorageDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsHistoryTable("__EFMigrationsHistory", "filestorage");
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 3,
                        maxRetryDelay: TimeSpan.FromSeconds(5),
                        errorNumbersToAdd: null);
                }));

        // Add UnitOfWork
        services.AddScoped<SharedKernel.Interfaces.IUnitOfWork>(sp =>
            sp.GetRequiredService<FileStorageDbContext>());

        // Add Repositories
        services.AddScoped<IFileMetadataRepository, FileMetadataRepository>();

        // Add ReadStores
        services.AddScoped<IFileStorageReadStore, FileStorageReadStore>();

        // Add File Storage Service
        services.AddScoped<IFileStorageService, LocalFileStorageService>();

        // Add MediatR
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(Application.Commands.UploadFile.UploadFileCommand).Assembly);
        });

        // Add FluentValidation
        services.AddValidatorsFromAssembly(typeof(Application.Commands.UploadFile.UploadFileCommand).Assembly);

        return services;
    }
}
