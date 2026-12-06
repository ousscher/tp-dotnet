namespace FTELMarket.Infrastructure.Entities;

/// <summary>
/// Table jetable utilisée uniquement pour comparer les stratégies d'insertion (partie 5).
/// </summary>
public class InsertTest : EntityId
{
    public string Label { get; set; } = string.Empty;

    public int Value { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
