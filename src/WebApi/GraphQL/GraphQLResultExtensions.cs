using BuildingBlocks.Results;
using HotChocolate;

using Error = BuildingBlocks.Results.Error;

namespace WebApi.GraphQL;

/// <summary>
/// Extension methods for converting BuildingBlocks.Results errors to HotChocolate GraphQL errors
/// with structured error codes and messages.
/// </summary>
internal static class GraphQLResultExtensions
{
    /// <summary>
    /// Throws a <see cref="GraphQLException"/> with the error code and message from a <see cref="Error"/>.
    /// </summary>
    public static GraphQLException ToGraphQLException(this Error error)
    {
        return new GraphQLException(
            ErrorBuilder.New()
                .SetMessage(error.Message)
                .SetCode(error.Code)
                .Build());
    }

    /// <summary>
    /// Creates a GraphQL authentication error.
    /// </summary>
    public static GraphQLException AuthenticationRequired()
    {
        return new GraphQLException(
            ErrorBuilder.New()
                .SetMessage("User not authenticated")
                .SetCode("AUTH_NOT_AUTHENTICATED")
                .Build());
    }
}
