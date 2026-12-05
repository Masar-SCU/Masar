using Masar.Infrastructure.Persistence.Configurations;

namespace Masar.Infrastructure.Persistence.Seeding;

/// <summary>Seed files spell enums exactly as the database stores them ('part_of').</summary>
internal static class SeedEnum<TEnum>
    where TEnum : struct, Enum
{
    private static readonly Dictionary<string, TEnum> ByName =
        Enum.GetValues<TEnum>().ToDictionary(v => ModelBuilderExtensions.ToSnake(v.ToString()), StringComparer.Ordinal);

    public static string Name(TEnum value) => ModelBuilderExtensions.ToSnake(value.ToString());

    public static string Allowed => string.Join(", ", ByName.Keys);

    public static bool TryParse(string? value, out TEnum result) =>
        ByName.TryGetValue(value ?? string.Empty, out result);

    public static TEnum Parse(string value) =>
        TryParse(value, out var result) ? result : throw new InvalidDataException($"'{value}' is not one of {Allowed}.");
}
