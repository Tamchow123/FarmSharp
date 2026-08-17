using FarmSharp.Engine.Gating;
using FarmSharp.Engine.Techs;
using FarmSharp.Sdk;
using Xunit;

namespace FarmSharp.Engine.Tests;

public class TechTests
{
    [Fact]
    public void A_one_off_unlock_costs_the_same_whenever_you_look()
    {
        var loops = TechCatalogue.Require(Tech.Loops);

        Assert.False(loops.Repeatable);
        Assert.Equal(new[] { new State.ItemAmount(Item.Hay, 10) }, loops.CostAt(0));
        Assert.Empty(loops.CostAt(1));
    }

    [Fact]
    public void A_repeatable_unlock_gets_dearer_every_level()
    {
        var speed = TechCatalogue.Require(Tech.Speed);

        Assert.True(speed.Repeatable);
        Assert.Equal(20, speed.CostAt(0)[0].Amount);
        Assert.Equal(34, speed.CostAt(1)[0].Amount);
        Assert.Equal(58, speed.CostAt(2)[0].Amount);
        Assert.True(speed.CostAt(5)[0].Amount > speed.CostAt(4)[0].Amount);
        Assert.Empty(speed.CostAt(speed.MaxLevel));
    }

    [Fact]
    public void Buying_spends_the_items_and_grants_the_level()
    {
        using var harness = TestGame.Create("Log(\"idle\");");
        var game = harness.Game;

        game.Invoke(state => state.Inventory.Add(Item.Hay, 10));

        Assert.True(game.CanBuy(Tech.Loops));
        Assert.True(game.Buy(Tech.Loops));

        Assert.Equal(1, game.LevelOf(Tech.Loops));
        Assert.Equal(0, game.Snapshot.Count(Item.Hay));
        Assert.False(game.CanBuy(Tech.Loops));
    }

    [Fact]
    public void You_cannot_buy_what_you_cannot_afford()
    {
        using var harness = TestGame.Create("Log(\"idle\");");
        var game = harness.Game;

        game.Invoke(state => state.Inventory.Add(Item.Hay, 9));

        Assert.False(game.CanBuy(Tech.Loops));
        Assert.False(game.Buy(Tech.Loops));
        Assert.Equal(0, game.LevelOf(Tech.Loops));
        Assert.Equal(9, game.Snapshot.Count(Item.Hay));
    }

    [Fact]
    public void Expand_makes_the_farm_bigger_and_stops_at_the_cap()
    {
        using var harness = TestGame.Create("Log(\"idle\");");
        var game = harness.Game;
        var definition = TechCatalogue.Require(Tech.Expand);

        for (var level = 0; level < definition.MaxLevel; level++)
        {
            game.Invoke(state =>
            {
                foreach (var line in definition.CostAt(state.Techs[Tech.Expand]))
                {
                    state.Inventory.Add(line.Item, line.Amount);
                }
            });

            Assert.True(game.Buy(Tech.Expand), $"should have bought Expand level {level + 1}");
        }

        Assert.Equal(World.FarmWorld.MaxSize, game.Snapshot.Size);
        Assert.False(game.CanBuy(Tech.Expand));
    }

    [Fact]
    public void An_unlock_with_prerequisites_stays_out_of_sight_until_they_are_met()
    {
        using var harness = TestGame.Create("Log(\"idle\");");
        var game = harness.Game;
        var woodcutting = TechCatalogue.Require(Tech.Woodcutting);

        Assert.False(game.IsVisible(woodcutting));

        game.Invoke(state => state.Techs.Grant(Tech.Carrots));

        Assert.True(game.IsVisible(woodcutting));
    }

    [Fact]
    public void Every_unlock_for_sale_has_a_concept_card_on_disk()
    {
        var docs = GamePaths.Discover().Docs;

        foreach (var definition in TechCatalogue.All)
        {
            Assert.NotNull(definition.ConceptCard);
            Assert.True(
                File.Exists(Path.Combine(docs, definition.ConceptCard!)),
                $"{definition.Name} has no card at docs/{definition.ConceptCard}");
        }
    }

    [Fact]
    public void Every_public_member_of_Farm_is_mapped_to_an_unlock_or_deliberately_free()
    {
        var members = typeof(Farm)
            .GetMembers(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(static member => member.DeclaringType == typeof(Farm))
            .Select(static member => member.Name)
            .Where(static name => !name.StartsWith("get_", StringComparison.Ordinal))
            .Distinct();

        foreach (var name in members)
        {
            Assert.True(
                FarmMemberTechMap.KnownMembers.Contains(name) || name is "Wait",
                $"Farm.{name} is not in FarmMemberTechMap. Add it, even if the answer is 'always free'.");
        }
    }

    [Fact]
    public void Every_unlock_in_the_catalogue_has_a_readable_name()
    {
        foreach (var tech in TechState.Techs)
        {
            Assert.False(string.IsNullOrWhiteSpace(TechCatalogue.DisplayName(tech)));
        }
    }
}
