using backend.Application.Common.Exceptions;
using backend.Application.Common.Interfaces;
using backend.Domain.Entities;
using FluentValidation.Results;
using ValidationException = backend.Application.Common.Exceptions.ValidationException;

namespace backend.Application.ReferenceData;

internal static class ReferenceDataErrors
{
    public static ValidationException Invalid(string property, string message) =>
        new([new ValidationFailure(property, message)]);
}

public sealed record CreateCatStatusCommand(string Code, string Name, bool IsActive = true) : IRequest<Guid>;

public sealed class CreateCatStatusCommandValidator : AbstractValidator<CreateCatStatusCommand>
{
    public CreateCatStatusCommandValidator()
    {
        RuleFor(command => command.Code).NotEmpty().MaximumLength(50);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
    }
}

public sealed class CreateCatStatusCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<CreateCatStatusCommand, Guid>
{
    public async Task<Guid> Handle(CreateCatStatusCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToLowerInvariant();
        if (await context.catstatuses.AnyAsync(item => item.code == code, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A category with this code already exists.");
        }

        var item = new CatStatus
        {
            id = Guid.NewGuid(),
            code = code,
            name = request.Name.Trim(),
            is_active = request.IsActive
        };
        context.catstatuses.Add(item);
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(
            cancellationToken,
            ReferenceDataCacheGroup.CatStatuses,
            ReferenceDataCacheGroup.BaseInfos);
        return item.id;
    }
}

public sealed record UpdateCatStatusCommand(Guid Id, string Code, string Name, bool IsActive) : IRequest<bool>;

public sealed class UpdateCatStatusCommandValidator : AbstractValidator<UpdateCatStatusCommand>
{
    public UpdateCatStatusCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(50);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
    }
}

public sealed class UpdateCatStatusCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<UpdateCatStatusCommand, bool>
{
    public async Task<bool> Handle(UpdateCatStatusCommand request, CancellationToken cancellationToken)
    {
        var item = await context.catstatuses.SingleOrDefaultAsync(value => value.id == request.Id, cancellationToken);
        if (item is null)
        {
            return false;
        }

        var code = request.Code.Trim().ToLowerInvariant();
        if (item.id == BookingStatusLookup.CategoryId && code != item.code)
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "The booking status category code cannot be changed.");
        }

        if (item.id == BookingStatusLookup.CategoryId && !request.IsActive)
        {
            throw ReferenceDataErrors.Invalid(nameof(request.IsActive), "The booking status category cannot be deactivated.");
        }

        if (await context.catstatuses.AnyAsync(value => value.id != item.id && value.code == code, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A category with this code already exists.");
        }

        item.code = code;
        item.name = request.Name.Trim();
        item.is_active = request.IsActive;
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(
            cancellationToken,
            ReferenceDataCacheGroup.CatStatuses,
            ReferenceDataCacheGroup.BaseInfos);
        return true;
    }
}

public sealed record DeleteCatStatusCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteCatStatusCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<DeleteCatStatusCommand, bool>
{
    public async Task<bool> Handle(DeleteCatStatusCommand request, CancellationToken cancellationToken)
    {
        var item = await context.catstatuses.SingleOrDefaultAsync(value => value.id == request.Id, cancellationToken);
        if (item is null)
        {
            return false;
        }

        if (item.id == BookingStatusLookup.CategoryId ||
            await context.baseinfos.AnyAsync(value => value.cat_status_id == item.id, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Id), "A category that is system-managed or still in use cannot be deleted.");
        }

        context.catstatuses.Remove(item);
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(
            cancellationToken,
            ReferenceDataCacheGroup.CatStatuses,
            ReferenceDataCacheGroup.BaseInfos);
        return true;
    }
}

public sealed record CreateBaseInfoCommand(
    Guid CatStatusId,
    string Code,
    string Name,
    int SortOrder = 0,
    bool IsActive = true) : IRequest<Guid>;

public sealed class CreateBaseInfoCommandValidator : AbstractValidator<CreateBaseInfoCommand>
{
    public CreateBaseInfoCommandValidator()
    {
        RuleFor(command => command.CatStatusId).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(50);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
        RuleFor(command => command.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateBaseInfoCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<CreateBaseInfoCommand, Guid>
{
    public async Task<Guid> Handle(CreateBaseInfoCommand request, CancellationToken cancellationToken)
    {
        if (!await context.catstatuses.AnyAsync(item => item.id == request.CatStatusId && item.is_active, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.CatStatusId), "An active category with this ID was not found.");
        }

        var code = request.Code.Trim();
        if (await context.baseinfos.AnyAsync(item => item.cat_status_id == request.CatStatusId && item.code == code, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A value with this code already exists in the category.");
        }

        var item = new BaseInfo
        {
            id = Guid.NewGuid(),
            cat_status_id = request.CatStatusId,
            code = code,
            name = request.Name.Trim(),
            sort_order = request.SortOrder,
            is_active = request.IsActive
        };
        context.baseinfos.Add(item);
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken, ReferenceDataCacheGroup.BaseInfos);
        return item.id;
    }
}

public sealed record UpdateBaseInfoCommand(
    Guid Id,
    Guid CatStatusId,
    string Code,
    string Name,
    int SortOrder,
    bool IsActive) : IRequest<bool>;

public sealed class UpdateBaseInfoCommandValidator : AbstractValidator<UpdateBaseInfoCommand>
{
    public UpdateBaseInfoCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.CatStatusId).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(50);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(120);
        RuleFor(command => command.SortOrder).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateBaseInfoCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<UpdateBaseInfoCommand, bool>
{
    public async Task<bool> Handle(UpdateBaseInfoCommand request, CancellationToken cancellationToken)
    {
        var item = await context.baseinfos.SingleOrDefaultAsync(value => value.id == request.Id, cancellationToken);
        if (item is null)
        {
            return false;
        }

        if (!await context.catstatuses.AnyAsync(value => value.id == request.CatStatusId && value.is_active, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.CatStatusId), "An active category with this ID was not found.");
        }

        var code = request.Code.Trim();
        if (BookingStatusLookup.IsBookingStatus(item.id) &&
            (request.CatStatusId != item.cat_status_id || code != item.code))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A system booking status code and category cannot be changed.");
        }

        if (BookingStatusLookup.IsBookingStatus(item.id) && !request.IsActive)
        {
            throw ReferenceDataErrors.Invalid(nameof(request.IsActive), "A system booking status cannot be deactivated.");
        }

        if (await context.baseinfos.AnyAsync(value => value.id != item.id && value.cat_status_id == request.CatStatusId &&
                                                       value.code == code, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A value with this code already exists in the category.");
        }

        item.cat_status_id = request.CatStatusId;
        item.code = code;
        item.name = request.Name.Trim();
        item.sort_order = request.SortOrder;
        item.is_active = request.IsActive;
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken, ReferenceDataCacheGroup.BaseInfos);
        return true;
    }
}

public sealed record DeleteBaseInfoCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteBaseInfoCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<DeleteBaseInfoCommand, bool>
{
    public async Task<bool> Handle(DeleteBaseInfoCommand request, CancellationToken cancellationToken)
    {
        var item = await context.baseinfos.SingleOrDefaultAsync(value => value.id == request.Id, cancellationToken);
        if (item is null)
        {
            return false;
        }

        if (BookingStatusLookup.IsBookingStatus(item.id) ||
            await context.bookings.AnyAsync(booking => booking.status_id == item.id, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Id), "A booking status that is system-managed or in use cannot be deleted.");
        }

        context.baseinfos.Remove(item);
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken, ReferenceDataCacheGroup.BaseInfos);
        return true;
    }
}

public sealed record CreateProvinceCommand(string Code, string Name, bool IsActive = true) : IRequest<Guid>;

public sealed class CreateProvinceCommandValidator : AbstractValidator<CreateProvinceCommand>
{
    public CreateProvinceCommandValidator()
    {
        RuleFor(command => command.Code).NotEmpty().MaximumLength(16);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(100);
    }
}

public sealed class CreateProvinceCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<CreateProvinceCommand, Guid>
{
    public async Task<Guid> Handle(CreateProvinceCommand request, CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        if (await context.provinces.AnyAsync(item => item.code == code, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A province with this code already exists.");
        }

        var item = new Province
        {
            id = Guid.NewGuid(),
            code = code,
            name = request.Name.Trim(),
            is_active = request.IsActive
        };
        context.provinces.Add(item);
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(
            cancellationToken,
            ReferenceDataCacheGroup.Provinces,
            ReferenceDataCacheGroup.Cities);
        return item.id;
    }
}

public sealed record UpdateProvinceCommand(Guid Id, string Code, string Name, bool IsActive) : IRequest<bool>;

public sealed class UpdateProvinceCommandValidator : AbstractValidator<UpdateProvinceCommand>
{
    public UpdateProvinceCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(16);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(100);
    }
}

public sealed class UpdateProvinceCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<UpdateProvinceCommand, bool>
{
    public async Task<bool> Handle(UpdateProvinceCommand request, CancellationToken cancellationToken)
    {
        var item = await context.provinces.SingleOrDefaultAsync(value => value.id == request.Id, cancellationToken);
        if (item is null)
        {
            return false;
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (await context.provinces.AnyAsync(value => value.id != item.id && value.code == code, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A province with this code already exists.");
        }

        item.code = code;
        item.name = request.Name.Trim();
        item.is_active = request.IsActive;
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(
            cancellationToken,
            ReferenceDataCacheGroup.Provinces,
            ReferenceDataCacheGroup.Cities);
        return true;
    }
}

public sealed record DeleteProvinceCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteProvinceCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<DeleteProvinceCommand, bool>
{
    public async Task<bool> Handle(DeleteProvinceCommand request, CancellationToken cancellationToken)
    {
        var item = await context.provinces.SingleOrDefaultAsync(value => value.id == request.Id, cancellationToken);
        if (item is null)
        {
            return false;
        }

        if (await context.cities.AnyAsync(city => city.province_id == item.id, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Id), "A province with cities cannot be deleted.");
        }

        context.provinces.Remove(item);
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(
            cancellationToken,
            ReferenceDataCacheGroup.Provinces,
            ReferenceDataCacheGroup.Cities);
        return true;
    }
}

public sealed record CreateCityCommand(Guid ProvinceId, string Code, string Name, bool IsActive = true) : IRequest<Guid>;

public sealed class CreateCityCommandValidator : AbstractValidator<CreateCityCommand>
{
    public CreateCityCommandValidator()
    {
        RuleFor(command => command.ProvinceId).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(16);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(100);
    }
}

public sealed class CreateCityCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<CreateCityCommand, Guid>
{
    public async Task<Guid> Handle(CreateCityCommand request, CancellationToken cancellationToken)
    {
        if (!await context.provinces.AnyAsync(item => item.id == request.ProvinceId && item.is_active, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.ProvinceId), "An active province with this ID was not found.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (await context.cities.AnyAsync(item => item.province_id == request.ProvinceId && item.code == code, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A city with this code already exists in the province.");
        }

        var item = new City
        {
            id = Guid.NewGuid(),
            province_id = request.ProvinceId,
            code = code,
            name = request.Name.Trim(),
            is_active = request.IsActive
        };
        context.cities.Add(item);
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken, ReferenceDataCacheGroup.Cities);
        return item.id;
    }
}

public sealed record UpdateCityCommand(Guid Id, Guid ProvinceId, string Code, string Name, bool IsActive) : IRequest<bool>;

public sealed class UpdateCityCommandValidator : AbstractValidator<UpdateCityCommand>
{
    public UpdateCityCommandValidator()
    {
        RuleFor(command => command.Id).NotEmpty();
        RuleFor(command => command.ProvinceId).NotEmpty();
        RuleFor(command => command.Code).NotEmpty().MaximumLength(16);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(100);
    }
}

public sealed class UpdateCityCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<UpdateCityCommand, bool>
{
    public async Task<bool> Handle(UpdateCityCommand request, CancellationToken cancellationToken)
    {
        var item = await context.cities.SingleOrDefaultAsync(value => value.id == request.Id, cancellationToken);
        if (item is null)
        {
            return false;
        }

        if (!await context.provinces.AnyAsync(value => value.id == request.ProvinceId && value.is_active, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.ProvinceId), "An active province with this ID was not found.");
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (await context.cities.AnyAsync(value => value.id != item.id && value.province_id == request.ProvinceId &&
                                                   value.code == code, cancellationToken))
        {
            throw ReferenceDataErrors.Invalid(nameof(request.Code), "A city with this code already exists in the province.");
        }

        item.province_id = request.ProvinceId;
        item.code = code;
        item.name = request.Name.Trim();
        item.is_active = request.IsActive;
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken, ReferenceDataCacheGroup.Cities);
        return true;
    }
}

public sealed record DeleteCityCommand(Guid Id) : IRequest<bool>;

public sealed class DeleteCityCommandHandler(IApplicationDbContext context, IReferenceDataCache cache)
    : IRequestHandler<DeleteCityCommand, bool>
{
    public async Task<bool> Handle(DeleteCityCommand request, CancellationToken cancellationToken)
    {
        var item = await context.cities.SingleOrDefaultAsync(value => value.id == request.Id, cancellationToken);
        if (item is null)
        {
            return false;
        }

        context.cities.Remove(item);
        await context.SaveChangesAsync(cancellationToken);
        await cache.InvalidateAsync(cancellationToken, ReferenceDataCacheGroup.Cities);
        return true;
    }
}