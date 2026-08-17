using FarmSharp.Sdk;

namespace FarmSharp.Engine.Techs;

/// <summary>Which unlock a piece of gameplay belongs to.</summary>
public static class TechRequirements
{
    /// <summary>The unlock that lets you sow a crop.</summary>
    /// <param name="crop">The crop in question.</param>
    public static Tech ForCrop(Crop crop) => crop switch
    {
        Crop.Carrot => Tech.Carrots,
        Crop.Bush => Tech.Woodcutting,
        Crop.Pumpkin => Tech.Pumpkins,
        Crop.Sunflower => Tech.Sunflowers,
        Crop.Cactus => Tech.Cactus,
        Crop.Tree => Tech.Trees,
        _ => Tech.Carrots,
    };

    /// <summary>The unlock that lets you use an item.</summary>
    /// <param name="item">The item in question.</param>
    public static Tech ForItem(Item item) => item switch
    {
        Item.WeirdSubstance => Tech.Mazes,
        Item.Egg => Tech.Dinosaurs,
        Item.Fertiliser => Tech.Fertiliser,
        _ => Tech.Mazes,
    };
}
