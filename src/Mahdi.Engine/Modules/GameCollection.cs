using System.Collections.Immutable;
using System.Text.Json;
using Mahdi.Engine.Persistence;

namespace Mahdi.Engine.Modules;

/// <summary>What the player owns: the edition, plus the expansions and print-and-play extras ticked one by one.</summary>
public sealed record GameCollection(GameEdition Edition, ImmutableArray<ModuleId> Extras)
{
    public static GameCollection BaseGame { get; } = new(GameEdition.Base, []);

    public bool Has(GameModule module) => module.Source == ModuleSource.ExclusiveEdition
        ? Edition == GameEdition.Exclusive
        : Extras.Contains(module.Id);

    /// <summary>Adds the module when it is missing and removes it otherwise.</summary>
    public GameCollection Toggle(ModuleId module) => this with
    {
        Extras = Extras.Contains(module) ? Extras.Remove(module) : Extras.Add(module),
    };

    /// <summary>For example "Base game" or "Exclusive Edition + 2".</summary>
    public string Summary
    {
        get
        {
            var edition = Edition == GameEdition.Exclusive ? "Exclusive Edition" : "Base game";
            return Extras.IsEmpty ? edition : $"{edition} + {Extras.Length}";
        }
    }

    public string ToJson() => JsonSerializer.Serialize(this, EngineJsonContext.Default.GameCollection);

    /// <exception cref="JsonException">The text is not a collection.</exception>
    public static GameCollection FromJson(string json)
    {
        var collection = JsonSerializer.Deserialize(json, EngineJsonContext.Default.GameCollection)
            ?? throw new JsonException("Empty collection.");
        return collection.Extras.IsDefault ? collection with { Extras = [] } : collection;
    }
}
