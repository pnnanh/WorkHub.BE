namespace WebApi.Extensions;

public static class GraphQLExtensions
{
    public static IServiceCollection AddWorkHubGraphQL(
        this IServiceCollection services,
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        var graphQlBuilder = services
            .AddGraphQLServer()
            .AddQueryType<WebApi.GraphQL.Queries.Query>()
            .AddMutationType<WebApi.GraphQL.Mutations.Mutation>()
            .AddSubscriptionType<WebApi.GraphQL.Subscriptions.Subscription>()
            // Task Types
            .AddType<WebApi.GraphQL.Types.TaskType>()
            .AddType<WebApi.GraphQL.Types.TaskSearchResultType>()
            // User Types
            .AddType<WebApi.GraphQL.Types.UserType>()
            // Team Types
            .AddType<WebApi.GraphQL.Types.TeamType>()
            .AddType<WebApi.GraphQL.Types.TeamListItemType>()
            .AddType<WebApi.GraphQL.Types.TeamMemberType>()
            // Organization Types
            .AddType<WebApi.GraphQL.Types.OrganizationType>()
            .AddType<WebApi.GraphQL.Types.OrganizationListItemType>()
            // Meeting Types
            .AddType<WebApi.GraphQL.Types.MeetingType>()
            .AddType<WebApi.GraphQL.Types.MeetingAttendeeType>()
            .AddType<WebApi.GraphQL.Types.AgendaItemType>()
            .AddType<WebApi.GraphQL.Types.ActionItemType>()
            // DataLoaders
            .AddDataLoader<WebApi.GraphQL.DataLoaders.UsersDataLoader>()
            .AddDataLoader<WebApi.GraphQL.DataLoaders.TeamsDataLoader>()
            .AddDataLoader<WebApi.GraphQL.DataLoaders.MeetingsDataLoader>()
            .AddDataLoader<WebApi.GraphQL.DataLoaders.TasksDataLoader>()
            .AddDataLoader<WebApi.GraphQL.DataLoaders.OrganizationsDataLoader>()
            // Features
            .AddFiltering()
            .AddSorting()
            .AddProjections()
            .AddCostAnalyzer()
            .ModifyCostOptions(opt =>
            {
                opt.MaxFieldCost = 200;
            })
            .ModifyRequestOptions(opt =>
            {
                opt.IncludeExceptionDetails = environment.IsDevelopment();
                opt.ExecutionTimeout = TimeSpan.FromSeconds(30);
            });

        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            graphQlBuilder.AddRedisSubscriptions(_ =>
                StackExchange.Redis.ConnectionMultiplexer.Connect(redisConnection));
        }
        else
        {
            graphQlBuilder.AddInMemorySubscriptions();
        }

        services.AddScoped<WebApi.GraphQL.Subscriptions.IGraphQLEventPublisher,
            WebApi.GraphQL.Subscriptions.GraphQLEventPublisher>();

        services.AddScoped<BuildingBlocks.Application.Events.IRealtimeEventPublisher>(sp =>
            sp.GetRequiredService<WebApi.GraphQL.Subscriptions.GraphQLEventPublisher>());

        return services;
    }
}
