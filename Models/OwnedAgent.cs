namespace AliceToolkit.Models;

public sealed record OwnedAgent(int Id, string Name, string Rarity, int Level, int Rank,
    string Element, string Specialty, string Faction);
