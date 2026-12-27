using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class MovePlannerTests
    {
        private static readonly string[] Line = { "a", "b", "c", "d", "e", "f", "g", "h" };

        private readonly MovePlanner _planner = new MovePlanner(new RegionGraph(Line.Select((id, index) => new RegionDefinition(
            id,
            id == "c" ? 2 : 1,
            Line.Where((_, other) => other == index - 1 || other == index + 1).ToList()))));

        [Test]
        public void R4_2_A_plan_adds_the_entry_cost_of_every_step()
        {
            MovePlan plan = _planner.Plan(At("a", 6), "d");

            Assert.That(plan.Steps, Is.EqualTo(new[] { "b", "c", "d" }));
            Assert.That((plan.Cycles, plan.Overtime, plan.Arrives), Is.EqualTo((4, 0, true)));
        }

        [Test]
        public void R4_3_A_plan_stops_when_the_cycles_run_out()
        {
            MovePlan plan = _planner.Plan(At("a", 6), "h");

            Assert.That(plan.Steps.Last(), Is.EqualTo("f"));
            Assert.That(plan.Arrives, Is.False);
        }

        [Test]
        public void R3_3_and_R4_3_Overtime_only_enters_a_neighbor()
        {
            MovePlan plan = _planner.Plan(At("b", 1), "c");

            Assert.That((plan.Cycles, plan.Overtime, plan.WillpowerCost, plan.Arrives), Is.EqualTo((1, 1, 2, true)));
            Assert.That(_planner.Plan(At("d", 0), "f").IsPossible, Is.False);
        }

        [Test]
        public void R3_4_No_plan_costs_the_last_willpower()
        {
            HeroState hero = At("d", 0);
            hero.Willpower = 2;

            Assert.That(_planner.Plan(hero, "e").IsPossible, Is.False);
        }

        private static HeroState At(string regionId, int cycles)
        {
            return new HeroState { Id = World.Lame, RegionId = regionId, Cycles = cycles, Willpower = 7, Force = 2 };
        }
    }
}
