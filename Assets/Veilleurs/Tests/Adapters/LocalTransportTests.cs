using System.Collections.Generic;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class LocalTransportTests
    {
        [Test]
        public void An_action_comes_back_as_an_update()
        {
            GameDefinition definition = new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel").Definition;
            Arbiter arbiter = new Arbiter(Game.Create(definition, new[] { "joueur-1" }, new SeededDice(1)), new MemorySaveStore());
            LocalTransport transport = new LocalTransport(arbiter, new MessageCodec());
            List<GameUpdate> updates = new List<GameUpdate>();
            transport.Received += updates.Add;

            transport.Connect();
            transport.Send(new EndDay("joueur-1", "lame"));
            transport.Send(new EndDay("joueur-1", "lame"));

            Assert.That(updates.Count, Is.EqualTo(3));
            Assert.That(updates[0].State.Heroes.Count, Is.EqualTo(4));
            Assert.That(updates[1].Facts[0], Is.EqualTo(new HeroDayEnded("lame")));
            Assert.That(updates[2].Refusal, Is.EqualTo(Refusal.DayEnded));
        }
    }
}
