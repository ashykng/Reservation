using backend.Application.ReferenceData;
using backend.Domain.Constants;

namespace backend.Web.Endpoints;

public sealed class CityEndpoints : IEndpointGroup
{
    public static string? RoutePrefix => "/api/city";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.MapGet(GetCities, "").AllowAnonymous();
        groupBuilder.MapGet(GetCity, "{id:guid}").AllowAnonymous();
        groupBuilder.MapGet(FindAllFilterByProvince, "findallFilterByprovince/{provinceId:guid}").AllowAnonymous();
        groupBuilder.MapPost(CreateCity, "").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
        groupBuilder.MapPut(UpdateCity, "{id:guid}").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
        groupBuilder.MapDelete(DeleteCity, "{id:guid}").RequireAuthorization(policy => policy.RequireRole(Roles.Administrator));
    }

    public static async Task<IResult> GetCities(
        ISender sender,
        CancellationToken cancellationToken,
        Guid? provinceId = null)
    {
        var result = await sender.Send(new GetCitiesQuery(provinceId), cancellationToken);
        return Results.Ok(result);
    }

    public static async Task<IResult> GetCity(ISender sender, Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCityQuery(id), cancellationToken);
        return result is null ? Results.NotFound() : Results.Ok(result);
    }

    public static async Task<IResult> FindAllFilterByProvince(
        ISender sender,
        Guid provinceId,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCitiesQuery(provinceId), cancellationToken);
        return Results.Ok(result);
    }

    public static async Task<IResult> CreateCity(
        ISender sender,
        CreateCityCommand command,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/city/{id}", new { id });
    }

    public static async Task<IResult> UpdateCity(
        ISender sender,
        Guid id,
        UpdateCityCommand command,
        CancellationToken cancellationToken)
    {
        var updated = await sender.Send(command with { Id = id }, cancellationToken);
        return updated ? Results.NoContent() : Results.NotFound();
    }

    public static async Task<IResult> DeleteCity(ISender sender, Guid id, CancellationToken cancellationToken)
    {
        var deleted = await sender.Send(new DeleteCityCommand(id), cancellationToken);
        return deleted ? Results.NoContent() : Results.NotFound();
    }
}