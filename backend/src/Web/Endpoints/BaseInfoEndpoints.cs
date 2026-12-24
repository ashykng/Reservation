using backend.Application.ReferenceData;
using backend.Domain.Constants;

namespace backend.Web.Endpoints;

public sealed class BaseInfoEndpoints : IEndpointGroup
{
    public static string? RoutePrefix => "/api/baseinfo";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(GetBaseInfos, "").AllowAnonymous();
        groupBuilder.MapGet(GetBaseInfo, "{id:guid}").AllowAnonymous();
        groupBuilder.MapPost(CreateBaseInfo, "").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
        groupBuilder.MapPut(UpdateBaseInfo, "{id:guid}").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
        groupBuilder.MapDelete(DeleteBaseInfo, "{id:guid}").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
    }

    public static async Task<IResult> GetBaseInfos(
        ISender sender,
        CancellationToken cancellationToken,
        Guid? catStatusId = null)
    {
        var result = await sender.Send(new GetBaseInfosQuery(catStatusId), cancellationToken);
        return Results.Ok(result);
    }

    public static async Task<IResult> GetBaseInfo(ISender sender, Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetBaseInfoQuery(id), cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }

    public static async Task<IResult> CreateBaseInfo(
        ISender sender,
        CreateBaseInfoCommand command,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/baseinfo/{id}", new { id });
    }

    public static async Task<IResult> UpdateBaseInfo(
        ISender sender,
        Guid id,
        UpdateBaseInfoCommand command,
        CancellationToken cancellationToken)
    {
        var updated = await sender.Send(command with { Id = id }, cancellationToken);
        return updated ? Results.NoContent() : Results.NotFound();
    }

    public static async Task<IResult> DeleteBaseInfo(ISender sender, Guid id, CancellationToken cancellationToken)
    {
        var deleted = await sender.Send(new DeleteBaseInfoCommand(id), cancellationToken);
        return deleted ? Results.NoContent() : Results.NotFound();
    }
}