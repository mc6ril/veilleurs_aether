using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class DefinitionCheckTests
    {
        [Test]
        public void A_sound_definition_has_no_problem()
        {
            Assert.That(Problems(World.Line("a", "b").Item("relique", "b").VictoryWith("relique", "a")), Is.Empty);
        }

        [Test]
        public void Unknown_regions_and_creatures_are_reported()
        {
            World world = World.Line("a", "b").Creature("1", "licorne", "nulle-part").Item("cle", "ailleurs").Fog("brume");

            Assert.That(Problems(world), Is.EqualTo(new[]
            {
                (DefinitionProblemKind.UnknownRegion, "nulle-part"),
                (DefinitionProblemKind.UnknownCreature, "licorne"),
                (DefinitionProblemKind.UnknownRegion, "ailleurs"),
                (DefinitionProblemKind.UnknownRegion, "brume")
            }));
        }

        [Test]
        public void An_unreachable_region_is_reported()
        {
            Assert.That(Problems(World.Line("a", "b").Path("ile", "phare")), Is.EqualTo(new[]
            {
                (DefinitionProblemKind.UnreachableRegion, "ile"),
                (DefinitionProblemKind.UnreachableRegion, "phare")
            }));
        }

        [Test]
        public void A_one_way_link_or_unknown_neighbour_is_reported()
        {
            GameDefinition definition = World.Line("a", "b").Definition() with
            {
                Regions = new[]
                {
                    new RegionDefinition("a", 1, new[] { "b", "vide" }),
                    new RegionDefinition("b", 1, new string[0])
                }
            };

            Assert.That(new DefinitionCheck(definition).Problems().Select(problem => (problem.Kind, problem.ElementId)), Is.EqualTo(new[]
            {
                (DefinitionProblemKind.OneWayLink, "a → b"),
                (DefinitionProblemKind.UnknownRegion, "vide")
            }));
        }

        [Test]
        public void A_victory_item_nobody_can_get_is_reported()
        {
            Assert.That(Problems(World.Line("a", "b").VictoryWith("relique", "a")),
                Is.EqualTo(new[] { (DefinitionProblemKind.UnobtainableItem, "relique") }));
        }

        [Test]
        public void Events_with_unknown_elements_or_misplaced_effects_are_reported()
        {
            World world = World.Line("a", "b")
                .Event("e1", new HeroEnteredTrigger("vide", "rien"))
                .Event("e2", new EventsCompletedTrigger(new[] { "e9" }))
                .Event("e3", new RustReachedTrigger(2), new HeroGainsForce(1))
                .Event("e4", new CreatureDefeatedTrigger("personne", null))
                .Event("e4", new FogRevealedTrigger("b"));

            Assert.That(Problems(world), Is.EqualTo(new[]
            {
                (DefinitionProblemKind.UnknownRegion, "vide"),
                (DefinitionProblemKind.UnobtainableItem, "rien"),
                (DefinitionProblemKind.UnknownEvent, "e9"),
                (DefinitionProblemKind.EffectWithoutHero, "e3"),
                (DefinitionProblemKind.UnknownCreature, "personne"),
                (DefinitionProblemKind.MissingFog, "b"),
                (DefinitionProblemKind.DuplicateId, "e4")
            }));
        }

        [Test]
        public void A_game_does_not_start_with_a_broken_definition()
        {
            Assert.That(() => World.Line("a", "b").Fog("brume").Start(),
                Throws.InstanceOf<InvalidDefinitionException>().With.Message.Contains("brume"));
        }

        private static (DefinitionProblemKind, string)[] Problems(World world)
        {
            return new DefinitionCheck(world.Definition()).Problems().Select(problem => (problem.Kind, problem.ElementId)).ToArray();
        }
    }
}
