using BuildingBlocks.Persistence;
using FileStorage.Application;
using FileStorage.Application.ReadStores;
using FileStorage.Application.Services;
using FileStorage.Domain.Repositories;
using FileStorage.Domain.Services;
using FileStorage.Infrastructure.EF;
using FileStorage.Infrastructure.ReadStores;
using FileStorage.Infrastructure.Repositories;
using FileStorage.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FileStorage.API;

public static class FileStorageModule
{
    public static IServiceCollection AddFileStorageModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // DbContext + UnitOfWork
        services.AddModuleDbContext<FileStorageDbContext, IFileStorageUnitOfWork>(configuration, "filestorage");

        // Repositories
        services.AddScoped<IFileMetadataRepository, FileMetadataRepository>();

        // Read Stores
        services.AddScoped<IFileStorageReadStore, FileStorageReadStore>();

        // Services
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IFileAccessService, FileAccessService>();

        // CQRS handlers + FluentValidation
        services.AddModuleCqrs<FileStorageApplicationMarker>();

        return services;
    }
}

