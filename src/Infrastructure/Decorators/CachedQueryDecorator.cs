using BuildingBlocks.Cqrs;
using BuildingBlocks.Result;
using Infrastructure.Caching;
using MediatR;
using Microsoft.Extensions.Logging;
using SharedKernel.Caching;
using System.Text.Json;

namespace Infrastructure.Decorators;

/// <summary>
/// Decorator that adds caching to query handlers.
/// Caches successful query results based on cache key.
/// </summary>
public sealed class CachedQueryDecorator<TQuery, TResponse> : IQueryHandler<TQuery, TResponse>
    where TQuery : IQuery<TResponse>
    where TResponse : class
{
    private readonly IQueryHandler<TQuery, TResponse> _inner;
    private readonly ICacheService _cacheService;
    private readonly ILogger<CachedQueryDecorator<TQuery, TResponse>> _logger;

    public CachedQueryDecorator(
        IQueryHandler<TQuery, TResponse> inner,
        ICacheService cacheService,
        ILogger<CachedQueryDecorator<TQuery, TResponse>> logger)
    {
        _inner = inner;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<TResponse> Handle(TQuery request, CancellationToken cancellationToken)
    {
        // Check if the query implements ICachedQuery
        if (request is not ICachedQuery cachedQuery)
        {
            // Not cacheable, execute directly
            return await _inner.Handle(request, cancellationToken);
        }

        var cacheKey = cachedQuery.CacheKey;
        var ttl = cachedQuery.TimeToLive;

        // Try to get from cache
        var cachedResult = await _cacheService.GetAsync<TResponse>(cacheKey, cancellationToken);
        
        if (cachedResult is not null)
        {
            _logger.LogDebug("Cache HIT for key: {CacheKey}", cacheKey);
            return cachedResult;
        }

        _logger.LogDebug("Cache MISS for key: {CacheKey}", cacheKey);

        // Execute the actual query
        var result = await _inner.Handle(request, cancellationToken);

        // Cache successful results only
        if (ShouldCache(result))
        {
            await _cacheService.SetAsync(cacheKey, result, ttl, cancellationToken);
            _logger.LogDebug("Cached result for key: {CacheKey} with TTL: {TTL}", cacheKey, ttl);
        }

        return result;
    }

    private static bool ShouldCache(TResponse result)
    {
        // Only cache successful results
        if (result is Result resultBase)
        {
            return resultBase.IsSuccess;
        }

        // For generic Result<T>, use reflection to check IsSuccess
        var isSuccessProperty = result.GetType().GetProperty("IsSuccess");
        if (isSuccessProperty != null)
        {
            return (bool)isSuccessProperty.GetValue(result)!;
        }

        // Default: cache everything (for non-Result responses)
        return true;
    }
}
