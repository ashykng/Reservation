using backend.Application.ReferenceData;
using backend.Domain.Constants;

namespace backend.Web.Endpoints;

public sealed class CatStatusEndpoints : IEndpointGroup
{
    public static string? RoutePrefix => "/api/catstatus";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(GetCatStatuses, "").AllowAnonymous();
        groupBuilder.MapGet(GetCatStatus, "{id:guid}").AllowAnonymous();
        groupBuilder.MapPost(CreateCatStatus, "").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
        groupBuilder.MapPut(UpdateCatStatus, "{id:guid}").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
        groupBuilder.MapDelete(DeleteCatStatus, "{id:guid}").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
    }

    public static async Task<IResult> GetCatStatuses(ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCatStatusesQuery(), cancellationToken);
        return Results.Ok(result);
    }

    public static async Task<IResult> GetCatStatus(ISender sender, Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCatStatusQuery(id), cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }

    public static async Task<IResult> CreateCatStatus(
        ISender sender,
        CreateCatStatusCommand command,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/catstatus/{id}", new { id });
    }

    public static async Task<IResult> UpdateCatStatus(
        ISender sender,
        Guid id,
        UpdateCatStatusCommand command,
        CancellationToken cancellationToken)
    {
        var updated = await sender.Send(command with { Id = id }, cancellationToken);
        return updated ? Results.NoContent() : Results.NotFound();
    }

    public static async Task<IResult> DeleteCatStatus(ISender sender, Guid id, CancellationToken cancellationToken)
    {
        var deleted = await sender.Send(new DeleteCatStatusCommand(id), cancellationToken);
        return deleted ? Results.NoContent() : Results.NotFound();
    }
}