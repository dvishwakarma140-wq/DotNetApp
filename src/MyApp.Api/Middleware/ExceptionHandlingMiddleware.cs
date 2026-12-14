using Microsoft.AspNetCore.Mvc;
using MyApp.Application.Auth;

namespace MyApp.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (RequestValidationException exception)
        {
            var problem = new ValidationProblemDetails(
                exception.Errors.ToDictionary(entry => entry.Key, entry => entry.Value))
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Request validation failed.",
                Instance = context.Request.Path
            };
            await WriteProblemAsync(context, problem);
        }
        catch (AuthenticationFailedException)
        {
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Authentication failed.",
                Detail = "The supplied credentials or refresh token are invalid.",
                Instance = context.Request.Path
            };
            await WriteProblemAsync(context, problem);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "An unhandled exception occurred while processing the request.");
            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Instance = context.Request.Path
            };
            await WriteProblemAsync(context, problem);
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, ProblemDetails problem)
    {
        if (context.Response.HasStarted)
        {
            throw new InvalidOperationException("The response has already started.");
        }

        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problem, cancellationToken: context.RequestAborted);
    }
}
