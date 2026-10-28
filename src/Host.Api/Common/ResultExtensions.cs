using School.SharedKernel.Primitives;

namespace School.Host.Api.Common;

public static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return result.Error.Type switch
        {
            ErrorType.Validation => Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code }),

            ErrorType.NotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Resource Not Found",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code }),

            ErrorType.Conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflict",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code }),

            ErrorType.Unauthorized => Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code }),

            ErrorType.Forbidden => Results.Problem(
                statusCode: StatusCodes.Status403Forbidden,
                title: "Forbidden",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code }),

            _ => Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code })
        };
    }

    public static IResult ToHttpResult(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess)
        {
            return Results.NoContent();
        }

        return result.Error.Type switch
        {
            ErrorType.Validation => Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Validation Error",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code }),

            ErrorType.NotFound => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Resource Not Found",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code }),

            ErrorType.Conflict => Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Conflict",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code }),

            _ => Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error",
                detail: result.Error.Description,
                extensions: new Dictionary<string, object?> { ["code"] = result.Error.Code })
        };
    }
}
