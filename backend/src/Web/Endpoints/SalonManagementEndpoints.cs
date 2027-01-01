using backend.Application.Salons.Commands.AddSalonStaff;
using backend.Application.Salons.Commands.CreateSalon;
using backend.Application.Salons.Commands.CreateSalonService;
using backend.Application.Salons.Commands.ManageSalonOperations;
using backend.Application.Salons.Commands.SetMySalonSchedule;
using backend.Application.Salons.Commands.UpdateSalonSetup;
using backend.Application.Salons.Queries.GetSalonCalendar;
using backend.Application.Salons.Queries.GetSalonClosures;
using backend.Application.Salons.Queries.GetSalonSetup;
using backend.Application.Salons.Queries.GetSalonServiceCatalog;
using backend.Application.Salons.Queries.GetMySalonSchedule;
using backend.Application.Salons.Queries.GetPublicSalonCatalog;
using backend.Application.Salons.Queries.GetPublicSalons;
using backend.Application.Salons.Queries.GetStaffTimeOff;

namespace backend.Web.Endpoints;

public sealed class SalonManagementEndpoints : IEndpointGroup
{
    public static string? RoutePrefix => "/api/salons";

    public static void Map(RouteGroupBuilder groupBuilder)
    {
        groupBuilder.RequireAuthorization();
        groupBuilder.MapGet(GetPublicSalons, "").AllowAnonymous();
        groupBuilder.MapGet(GetPublicCatalog, "{salonId:guid}/catalog").AllowAnonymous();
        groupBuilder.MapPost(CreateSalon, "");
        groupBuilder.MapGet(GetSetup, "{salonId:guid}");
        groupBuilder.MapPut(Update, "{salonId:guid}");
        groupBuilder.MapPost(AddStaff, "{salonId:guid}/staff");
        groupBuilder.MapPost(CreateService, "{salonId:guid}/services");
        groupBuilder.MapPut(UpdateService, "{salonId:guid}/services/{serviceId:guid}");
        groupBuilder.MapPut(SetMySchedule, "{salonId:guid}/staff/me/schedule");
        groupBuilder.MapGet(GetMySchedule, "{salonId:guid}/staff/me/schedule");
        groupBuilder.MapGet(GetServiceCatalog, "{salonId:guid}/services");
        groupBuilder.MapGet(GetCalendar, "{salonId:guid}/bookings");
        groupBuilder.MapPut(UpdateStaff, "{salonId:guid}/staff/{staffMembershipId:guid}");
        groupBuilder.MapGet(GetClosures, "{salonId:guid}/closures");
        groupBuilder.MapPost(CreateClosure, "{salonId:guid}/closures");
        groupBuilder.MapDelete(DeleteClosure, "{salonId:guid}/closures/{closureId:guid}");
        groupBuilder.MapGet(GetStaffTimeOff, "{salonId:guid}/staff/{staffMembershipId:guid}/time-off");
        groupBuilder.MapPost(CreateStaffTimeOff, "{salonId:guid}/staff/{staffMembershipId:guid}/time-off");
        groupBuilder.MapDelete(DeleteStaffTimeOff, "{salonId:guid}/staff/{staffMembershipId:guid}/time-off/{timeOffId:guid}");
    }

    public static async Task<IResult> CreateSalon(
        ISender sender,
        CreateSalonCommand command,
        CancellationToken cancellationToken)
    {
        var salon = await sender.Send(command, cancellationToken);
        return Results.Created($"/api/salons/{salon.Salon.Id}", salon);
    }

    public static async Task<IResult> GetSetup(
        ISender sender,
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var setup = await sender.Send(new GetSalonSetupQuery(salonId), cancellationToken);
        return setup is null ? Results.NotFound() : Results.Ok(setup);
    }

    public static async Task<IResult> Update(
        ISender sender,
        Guid salonId,
        UpdateSalonSetupCommand command,
        CancellationToken cancellationToken)
    {
        var setup = await sender.Send(command with { SalonId = salonId }, cancellationToken);
        return Results.Ok(setup);
    }

    public static async Task<IResult> AddStaff(
        ISender sender,
        Guid salonId,
        AddSalonStaffCommand command,
        CancellationToken cancellationToken)
    {
        var membershipId = await sender.Send(command with { SalonId = salonId }, cancellationToken);
        return Results.Created($"/api/salons/{salonId}/staff/{membershipId}", new { membershipId });
    }

    public static async Task<IResult> CreateService(
        ISender sender,
        Guid salonId,
        CreateSalonServiceCommand command,
        CancellationToken cancellationToken)
    {
        var serviceId = await sender.Send(command with { SalonId = salonId }, cancellationToken);
        return Results.Created($"/api/salons/{salonId}/services/{serviceId}", new { serviceId });
    }

    public static async Task<IResult> SetMySchedule(
        ISender sender,
        Guid salonId,
        SetMySalonScheduleCommand command,
        CancellationToken cancellationToken)
    {
        var membershipId = await sender.Send(command with { SalonId = salonId }, cancellationToken);
        return Results.Ok(new { membershipId });
    }

    public static async Task<IResult> GetMySchedule(
        ISender sender,
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var schedule = await sender.Send(new GetMySalonScheduleQuery(salonId), cancellationToken);
        return Results.Ok(schedule);
    }

    public static async Task<IResult> GetServiceCatalog(
        ISender sender,
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var catalog = await sender.Send(new GetSalonServiceCatalogQuery(salonId), cancellationToken);
        return Results.Ok(catalog);
    }

    public static async Task<IResult> GetPublicSalons(
        ISender sender,
        CancellationToken cancellationToken,
        string? searchTerm = null,
        string? city = null,
        int page = 1,
        int pageSize = 20)
    {
        var salons = await sender.Send(
            new GetPublicSalonsQuery(searchTerm, city, page, pageSize), cancellationToken);
        return Results.Ok(salons);
    }

    public static async Task<IResult> GetPublicCatalog(
        ISender sender,
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var catalog = await sender.Send(new GetPublicSalonCatalogQuery(salonId), cancellationToken);
        return catalog is null ? Results.NotFound() : Results.Ok(catalog);
    }

    public static async Task<IResult> GetCalendar(
        ISender sender,
        Guid salonId,
        DateTime from,
        DateTime to,
        Guid? staffMembershipId,
        CancellationToken cancellationToken)
    {
        var calendar = await sender.Send(
            new GetSalonCalendarQuery(salonId, from, to, staffMembershipId), cancellationToken);
        return Results.Ok(calendar);
    }

    public static async Task<IResult> UpdateStaff(
        ISender sender,
        Guid salonId,
        Guid staffMembershipId,
        UpdateSalonStaffRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await sender.Send(new UpdateSalonStaffCommand(
            salonId,
            staffMembershipId,
            request.PublicName,
            request.Biography,
            request.DisplayColor,
            request.IsBookable,
            request.AcceptsOnline,
            request.IsActive), cancellationToken);
        return updated ? Results.NoContent() : Results.NotFound();
    }

    public static async Task<IResult> UpdateService(
        ISender sender,
        Guid salonId,
        Guid serviceId,
        UpdateSalonServiceCommand command,
        CancellationToken cancellationToken)
    {
        var updated = await sender.Send(command with { SalonId = salonId, ServiceId = serviceId }, cancellationToken);
        return updated ? Results.NoContent() : Results.NotFound();
    }

    public static async Task<IResult> GetClosures(
        ISender sender,
        Guid salonId,
        CancellationToken cancellationToken)
    {
        var closures = await sender.Send(new GetSalonClosuresQuery(salonId), cancellationToken);
        return Results.Ok(closures);
    }

    public static async Task<IResult> CreateClosure(
        ISender sender,
        Guid salonId,
        SalonClosureRequest request,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateSalonClosureCommand(
            salonId, request.StartsAt, request.EndsAt, request.Reason), cancellationToken);
        return Results.Created($"/api/salons/{salonId}/closures/{id}", new { id });
    }

    public static async Task<IResult> DeleteClosure(
        ISender sender,
        Guid salonId,
        Guid closureId,
        CancellationToken cancellationToken)
    {
        var deleted = await sender.Send(new DeleteSalonClosureCommand(salonId, closureId), cancellationToken);
        return deleted ? Results.NoContent() : Results.NotFound();
    }

    public static async Task<IResult> GetStaffTimeOff(
        ISender sender,
        Guid salonId,
        Guid staffMembershipId,
        CancellationToken cancellationToken)
    {
        var timeOff = await sender.Send(new GetStaffTimeOffQuery(salonId, staffMembershipId), cancellationToken);
        return timeOff is null ? Results.NotFound() : Results.Ok(timeOff);
    }

    public static async Task<IResult> CreateStaffTimeOff(
        ISender sender,
        Guid salonId,
        Guid staffMembershipId,
        StaffTimeOffRequest request,
        CancellationToken cancellationToken)
    {
        var id = await sender.Send(new CreateStaffTimeOffCommand(
            salonId, staffMembershipId, request.StartsAt, request.EndsAt, request.Reason), cancellationToken);
        return Results.Created(
            $"/api/salons/{salonId}/staff/{staffMembershipId}/time-off/{id}", new { id });
    }

    public static async Task<IResult> DeleteStaffTimeOff(
        ISender sender,
        Guid salonId,
        Guid staffMembershipId,
        Guid timeOffId,
        CancellationToken cancellationToken)
    {
        var deleted = await sender.Send(
            new DeleteStaffTimeOffCommand(salonId, staffMembershipId, timeOffId), cancellationToken);
        return deleted ? Results.NoContent() : Results.NotFound();
    }
}

public sealed record UpdateSalonStaffRequest(
    string? PublicName,
    string? Biography,
    string? DisplayColor,
    bool IsBookable,
    bool AcceptsOnline,
    bool IsActive);

public sealed record SalonClosureRequest(DateTime StartsAt, DateTime EndsAt, string? Reason);

public sealed record StaffTimeOffRequest(DateTime StartsAt, DateTime EndsAt, string? Reason);
