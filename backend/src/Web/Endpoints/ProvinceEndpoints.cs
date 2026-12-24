using backend.Application.ReferenceData;
using backend.Domain.Constants;

namespace backend.Web.Endpoints;

public sealed class ProvinceEndpoints : IEndpointGroup
{
    public static string? RoutePrefix => "/api/province";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(GetProvinces, "").AllowAnonymous();
        groupBuilder.MapGet(GetProvince, "{id:guid}").AllowAnonymous();
        groupBuilder.MapPost(CreateProvince, "").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
        groupBuilder.MapPut(UpdateProvince, "{id:guid}").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
        groupBuilder.MapDelete(DeleteProvince, "{id:guid}").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
    }

    public static async Task<IResult> GetProvinces(ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProvincesQuery(), cancellationToken);
        return Results.Ok(result);
    }

    public static async Task<IResult> GetProvince(ISender sender, Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetProvinceQuery(id), cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }

    public static async Task<IResult> CreateProvince(
        ISender sender,
        CreateProvinceCommand command,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/province/{id}", new { id });
    }

    public static async Task<IResult> UpdateProvince(
        ISender sender,
        Guid id,
        UpdateProvinceCommand command,
        CancellationToken cancellationToken)
    {
        var updated = await sender.Send(command with { Id = id }, cancellationToken);
        return updated ? Results.NoContent() : Results.NotFound();
    }

    public static async Task<IResult> DeleteProvince(ISender sender, Guid id, CancellationToken cancellationToken)
    {
        var deleted = await sender.Send(new DeleteProvinceCommand(id), cancellationToken);
        return deleted ? Results.NoContent() : Results.NotFound();
    }
}