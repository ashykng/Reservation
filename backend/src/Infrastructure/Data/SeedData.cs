using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Data;

internal static class SeedData
{
    private const string IranCitiesResourceName = "backend.Infrastructure.Data.SeedData.IranCities.txt";
    private const int ExpectedProvinceCount = 31;
    private const int ExpectedCityCount = 1481;

    private static readonly Guid WeekdayCategoryId = Guid.Parse("a38ebcea-4ed1-4ae3-9bc5-b89d6ef10001");

    private static readonly (DayOfWeek Day, string Name, int SortOrder)[] Weekdays =
    [
        (DayOfWeek.Saturday, "شنبه", 1),
        (DayOfWeek.Sunday, "یکشنبه", 2),
        (DayOfWeek.Monday, "دوشنبه", 3),
        (DayOfWeek.Tuesday, "سه‌شنبه", 4),
        (DayOfWeek.Wednesday, "چهارشنبه", 5),
        (DayOfWeek.Thursday, "پنجشنبه", 6),
        (DayOfWeek.Friday, "جمعه", 7)
    ];

    public static async Task SeedReferenceDataAsync(
        ApplicationDbContext context,
        CancellationToken cancellationToken = default)
    {
        await SeedCategoriesAsync(context, cancellationToken);
        await SeedBaseInfosAsync(context, cancellationToken);
        await SeedIranLocationsAsync(context, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedCategoriesAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var categories = await context.catstatuses
            .AsNoTracking()
            .Select(item => new { item.id, item.code })
            .ToListAsync(cancellationToken);
        var categoriesById = categories.ToDictionary(item => item.id);
        var categoryCodes = categories.ToDictionary(item => item.code, item => item.id, StringComparer.Ordinal);

        var expectedCategories = new[]
        {
            new CatStatus
            {
                id = BookingStatusLookup.CategoryId,
                code = "booking-status",
                name = "Booking status",
                is_active = true
            },
            new CatStatus
            {
                id = WeekdayCategoryId,
                code = "weekday",
                name = "روزهای هفته",
                is_active = true
            }
        };

        foreach (var category in expectedCategories)
        {
            if (categoriesById.TryGetValue(category.id, out var existing))
            {
                if (!string.Equals(existing.code, category.code, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"Seed category ID '{category.id}' is already used by another category.");
                }

                continue;
            }

            if (categoryCodes.ContainsKey(category.code))
            {
                throw new InvalidOperationException($"Seed category code '{category.code}' is already used by another category.");
            }

            context.catstatuses.Add(category);
            categoriesById.Add(category.id, new { category.id, category.code });
            categoryCodes.Add(category.code, category.id);
        }
    }

    private static async Task SeedBaseInfosAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var baseInfos = await context.baseinfos
            .AsNoTracking()
            .Select(item => new { item.id, item.cat_status_id, item.code })
            .ToListAsync(cancellationToken);
        var baseInfosById = baseInfos.ToDictionary(item => item.id);
        var baseInfoCodes = baseInfos.ToDictionary(
            item => (item.cat_status_id, item.code),
            item => item.id);

        var bookingStatuses = new[]
        {
            new BaseInfo
            {
                id = BookingStatusLookup.ConfirmedId,
                cat_status_id = BookingStatusLookup.CategoryId,
                code = nameof(BookingStatus.Confirmed),
                name = "Confirmed",
                sort_order = 1,
                is_active = true
            },
            new BaseInfo
            {
                id = BookingStatusLookup.CancelledId,
                cat_status_id = BookingStatusLookup.CategoryId,
                code = nameof(BookingStatus.Cancelled),
                name = "Cancelled",
                sort_order = 2,
                is_active = true
            },
            new BaseInfo
            {
                id = BookingStatusLookup.ExpiredId,
                cat_status_id = BookingStatusLookup.CategoryId,
                code = nameof(BookingStatus.Expired),
                name = "Expired",
                sort_order = 3,
                is_active = true
            }
        };

        var weekdayValues = Weekdays.Select(weekday => new BaseInfo
        {
            id = CreateGuid($"weekday:{(short)weekday.Day}"),
            cat_status_id = WeekdayCategoryId,
            code = ((short)weekday.Day).ToString(CultureInfo.InvariantCulture),
            name = weekday.Name,
            sort_order = weekday.SortOrder,
            is_active = true
        });

        foreach (var baseInfo in bookingStatuses.Concat(weekdayValues))
        {
            if (baseInfosById.TryGetValue(baseInfo.id, out var existing))
            {
                if (existing.cat_status_id != baseInfo.cat_status_id ||
                    !string.Equals(existing.code, baseInfo.code, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException($"Seed base-info ID '{baseInfo.id}' is already used by another value.");
                }

                continue;
            }

            if (baseInfoCodes.ContainsKey((baseInfo.cat_status_id, baseInfo.code)))
            {
                throw new InvalidOperationException(
                    $"Seed base-info code '{baseInfo.code}' is already used in category '{baseInfo.cat_status_id}'.");
            }

            context.baseinfos.Add(baseInfo);
            baseInfosById.Add(baseInfo.id, new { baseInfo.id, baseInfo.cat_status_id, baseInfo.code });
            baseInfoCodes.Add((baseInfo.cat_status_id, baseInfo.code), baseInfo.id);
        }
    }

    private static async Task SeedIranLocationsAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var provinces = await ReadIranProvincesAsync(cancellationToken);
        var provinceCodes = await context.provinces
            .AsNoTracking()
            .Select(item => new { item.id, item.code })
            .ToListAsync(cancellationToken);
        var provincesById = provinceCodes.ToDictionary(item => item.id);
        var provincesByCode = provinceCodes.ToDictionary(item => item.code, StringComparer.Ordinal);

        foreach (var province in provinces)
        {
            var id = CreateGuid($"province:{province.Code}");
            if (provincesByCode.TryGetValue(province.Code, out var existing))
            {
                if (existing.id != id)
                {
                    throw new InvalidOperationException($"Seed province code '{province.Code}' is already used by another province.");
                }

                continue;
            }

            if (provincesById.ContainsKey(id))
            {
                throw new InvalidOperationException($"Seed province ID '{id}' is already used by another province.");
            }

            context.provinces.Add(new Province
            {
                id = id,
                code = province.Code,
                name = province.Name,
                is_active = true
            });
            provincesById.Add(id, new { id, code = province.Code });
            provincesByCode.Add(province.Code, new { id, code = province.Code });
        }

        var existingCities = await context.cities
            .AsNoTracking()
            .Select(item => new { item.province_id, item.code })
            .ToListAsync(cancellationToken);
        var cityKeys = existingCities
            .Select(item => (item.province_id, item.code))
            .ToHashSet();

        foreach (var province in provinces)
        {
            var provinceId = CreateGuid($"province:{province.Code}");
            var duplicateNames = new Dictionary<string, int>(StringComparer.Ordinal);

            foreach (var cityName in province.Cities)
            {
                var duplicateIndex = duplicateNames.GetValueOrDefault(cityName);
                duplicateNames[cityName] = duplicateIndex + 1;

                var cityHash = CreateHash($"city:{province.Code}:{cityName}:{duplicateIndex}");
                var cityCode = cityHash[..16];
                if (!cityKeys.Add((provinceId, cityCode)))
                {
                    continue;
                }

                context.cities.Add(new City
                {
                    id = Guid.ParseExact(cityHash[..32], "N"),
                    province_id = provinceId,
                    code = cityCode,
                    name = cityName,
                    is_active = true
                });
            }
        }
    }

    private static async Task<IReadOnlyList<ProvinceSeed>> ReadIranProvincesAsync(CancellationToken cancellationToken)
    {
        await using var stream = typeof(SeedData).Assembly.GetManifestResourceStream(IranCitiesResourceName)
            ?? throw new InvalidOperationException($"Embedded seed resource '{IranCitiesResourceName}' was not found.");
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var provinces = new List<ProvinceSeed>();
        var cityCount = 0;

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#'))
            {
                continue;
            }

            var fields = line.Split('|', 3);
            if (fields.Length != 3 || !int.TryParse(fields[0], NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                throw new InvalidDataException("The Iran city seed data contains an invalid province row.");
            }

            var cities = fields[2].Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            cityCount += cities.Length;
            provinces.Add(new ProvinceSeed(fields[0], fields[1], cities));
        }

        if (provinces.Count != ExpectedProvinceCount || cityCount != ExpectedCityCount)
        {
            throw new InvalidDataException(
                $"Expected {ExpectedProvinceCount} provinces and {ExpectedCityCount} cities, but found {provinces.Count} provinces and {cityCount} cities.");
        }

        return provinces;
    }

    private static Guid CreateGuid(string value) => Guid.ParseExact(CreateHash(value)[..32], "N");

    private static string CreateHash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private sealed record ProvinceSeed(string Code, string Name, string[] Cities);
}