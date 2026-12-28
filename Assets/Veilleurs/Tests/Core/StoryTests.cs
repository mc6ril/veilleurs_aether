using System.Linq;
using NUnit.Framework;

namespace Veilleurs.Core.Tests
{
    public sealed class StoryTests
    {
        private static readonly Effect Mark = new ItemAppears("marque", "a");

        [Test]
        public void R10_2_Entering_a_region_triggers_and_R4_4_interrupts_the_move()
        {
            Game game = World.Line("a", "b", "c").Event("arrivee", new HeroEnteredTrigger("b", null), Mark).Start();

            game.Move(World.Lame, "c");

            Assert.That(game.Hero(World.Lame).RegionId, Is.EqualTo("b"));
            Assert.That(Marks(game), Is.EqualTo(1));
        }

        [Test]
        public void R10_2_Entering_may_require_an_item()
        {
            Game game = World.Line("a", "b").Item("cle", "a").Event("porte", new HeroEnteredTrigger("b", "cle"), Mark).Start();

            game.Move(World.Archere, "b");
            Assert.That(Marks(game), Is.EqualTo(0));
            game.Do(new PickItem(World.Player, World.Lame, "cle"));
            game.Move(World.Lame, "b");

            Assert.That(Marks(game), Is.EqualTo(1));
        }

        [TestCase("cible", null, 1)]
        [TestCase("autre", null, 0)]
        [TestCase(null, World.Rampant, 1)]
        [TestCase(null, World.Sentinelle, 0)]
        public void R10_2_A_defeat_is_matched_by_creature_or_type(string key, string creatureId, int expected)
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "a").Creature("autre", World.Sentinelle, "b")
                .Event("mort", new CreatureDefeatedTrigger(key, creatureId), Mark).Start(99, 1, 1, 1, 1);
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);

            game.Attack(World.Lame);

            Assert.That(Marks(game), Is.EqualTo(expected));
        }

        [Test]
        public void R10_8_An_event_can_take_the_item_brought_by_the_hero()
        {
            Game game = World.Line("a", "b").Item("cle", "a").Event("porte", new HeroEnteredTrigger("b", "cle"), new HeroDeliversItem("cle")).Start();
            game.Do(new PickItem(World.Player, World.Lame, "cle"));

            ActionResult result = game.Execute(new MoveHero(World.Player, World.Lame, "b"));

            Assert.That(result.Facts, Does.Contain(new ItemDelivered(World.Lame, "cle")));
            Assert.That(game.Hero(World.Lame).Items, Is.Empty);
            Assert.That(game.Snapshot().Items, Is.Empty);
        }

        [Test]
        public void R10_2_Picking_an_item_triggers()
        {
            Game game = World.Line("a").Item("cle", "a").Event("cle-prise", new ItemPickedTrigger("cle"), Mark).Start();

            game.Do(new PickItem(World.Player, World.Lame, "cle"));

            Assert.That(Marks(game), Is.EqualTo(1));
        }

        [Test]
        public void R10_2_Completing_several_steps_triggers()
        {
            Game game = World.Line("a", "b", "c")
                .Event("fin", new EventsCompletedTrigger(new[] { "b", "c" }), Mark)
                .Event("b", new HeroEnteredTrigger("b", null))
                .Event("c", new HeroEnteredTrigger("c", null)).Start();

            game.Move(World.Lame, "b");
            Assert.That(Marks(game), Is.EqualTo(0));
            game.Move(World.Lame, "c");

            Assert.That(Marks(game), Is.EqualTo(1));
        }

        [Test]
        public void R10_3_An_event_triggers_only_once()
        {
            Game game = World.Line("a", "b").Event("arrivee", new HeroEnteredTrigger("b", null), Mark).Start();

            game.Move(World.Lame, "b");
            game.Move(World.Archere, "b");

            Assert.That(Marks(game), Is.EqualTo(1));
        }

        [Test]
        public void R10_4_Effects_apply_in_the_written_order()
        {
            Game game = World.Line("a", "b").Event("arrivee", new HeroEnteredTrigger("b", null),
                new ObjectiveChanges("suite"), World.Appears("1", "a"), Mark).Start();

            ActionResult result = game.Move(World.Lame, "b");

            Assert.That(result.Facts.Skip(2).Select(fact => fact.GetType()),
                Is.EqualTo(new[] { typeof(EventTriggered), typeof(ObjectiveChanged), typeof(CreatureAppeared), typeof(ItemAppeared) }));
            Assert.That(game.Snapshot().ObjectiveId, Is.EqualTo("suite"));
        }

        [Test]
        public void R10_5_Carrying_the_item_to_the_region_wins_even_on_the_way()
        {
            Game game = World.Line("a", "b", "c").StartingAt("c").Path("a", "x").Item("relique", "c").VictoryWith("relique", "a").Start();
            game.Do(new PickItem(World.Player, World.Lame, "relique"));

            ActionResult result = game.Move(World.Lame, "x");

            Assert.That(game.Snapshot().Status, Is.EqualTo(GameStatus.Won));
            Assert.That(game.Hero(World.Lame).RegionId, Is.EqualTo("a"));
            Assert.That(result.Facts.Last(), Is.InstanceOf<GameWon>());
            game.AssertRefused(new EndDay(World.Player, World.Archere), Refusal.GameOver);
        }

        [Test]
        public void R10_5_Another_hero_or_place_does_not_win()
        {
            Game game = World.Line("a", "b").StartingAt("b").Item("relique", "b").VictoryWith("relique", "a").Start();

            game.Move(World.Lame, "a");
            game.Do(new PickItem(World.Player, World.Archere, "relique"));

            Assert.That(game.Snapshot().Status, Is.EqualTo(GameStatus.InProgress));
        }

        [Test]
        public void R10_2_A_fight_abandoned_by_all_heroes_triggers()
        {
            Game game = World.Line("a").Creature("cible", World.Rampant, "a", immobile: true)
                .Event("fuite", new FightLostTrigger("cible"), Mark).Start(1, 1, 1, 1, 2);
            game.EndDays(World.Archere, World.Tisseur, World.Forgeron);
            game.Attack(World.Lame);
            Assert.That(Marks(game), Is.EqualTo(0));

            game.Leave(World.Lame);

            Assert.That(Marks(game), Is.EqualTo(1));
        }

        [Test]
        public void R10_2_A_creature_reaching_the_citadel_can_end_the_story_before_a_shield_breaks()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "b")
                .Event("arrivee", new CitadelReachedTrigger("cible"), new HeroesWin()).Rust(11).Start();

            game.EndDays(World.AllHeroes);

            Assert.That(game.Snapshot().Status, Is.EqualTo(GameStatus.Won));
            Assert.That((game.Snapshot().Rust, game.Snapshot().Shields), Is.EqualTo((11, 1)));
        }

        [Test]
        public void R10_2_Any_creature_reaching_the_citadel_can_trigger()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "b").Event("arrivee", new CitadelReachedTrigger(null), Mark).Start();

            game.EndDays(World.AllHeroes);

            Assert.That(Marks(game), Is.EqualTo(1));
        }

        [Test]
        public void R6_11_An_event_can_give_the_citadel_a_shield()
        {
            Game game = World.Line("a", "b").Event("abri", new HeroEnteredTrigger("b", null), new CitadelGainsShield()).Start();

            ActionResult result = game.Do(new MoveHero(World.Player, World.Lame, "b"));

            Assert.That(result.Single<ShieldGained>().Shields, Is.EqualTo(2));
            Assert.That(game.Snapshot().Shields, Is.EqualTo(2));
        }

        [Test]
        public void R10_9_An_event_can_strengthen_a_creature()
        {
            Game game = World.Line("a", "b").Creature("cible", World.Rampant, "b", immobile: true)
                .Event("faim", new RustReachedTrigger(1), new CreatureStrengthens("cible", 3)).Start();
            game.EndDays(World.Lame, World.Archere, World.Tisseur);

            ActionResult result = game.Do(new EndDay(World.Player, World.Forgeron));

            Assert.That(result.Single<CreatureForceChanged>(), Is.EqualTo(new CreatureForceChanged("cible", 3, 4)));
        }

        private static int Marks(Game game)
        {
            return game.Snapshot().Items.Count(item => item.ItemId == "marque");
        }
    }
}
