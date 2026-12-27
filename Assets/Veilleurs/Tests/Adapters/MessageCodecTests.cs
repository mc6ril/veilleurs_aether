using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using Veilleurs.Core;

namespace Veilleurs.Adapters.Tests
{
    public sealed class MessageCodecTests
    {
        private readonly MessageCodec _codec = new MessageCodec();

        [Test]
        public void Every_action_survives_the_trip()
        {
            foreach (GameAction action in ConcreteTypes(typeof(GameAction)).Select(Sample).Cast<GameAction>())
            {
                string text = _codec.Encode(action);

                Assert.That(_codec.Encode(_codec.DecodeAction(text)), Is.EqualTo(text));
                Assert.That(_codec.DecodeAction(text).GetType(), Is.EqualTo(action.GetType()));
            }
        }

        [Test]
        public void Every_fact_survives_the_trip()
        {
            List<Fact> facts = ConcreteTypes(typeof(Fact)).Select(Sample).Cast<Fact>().ToList();
            GameUpdate update = new GameUpdate(Refusal.None, 12, facts, new GameState { Day = 3 }, true);

            GameUpdate received = _codec.DecodeUpdate(_codec.Encode(update));

            Assert.That(received.Facts.Select(fact => fact.GetType()), Is.EqualTo(facts.Select(fact => fact.GetType())));
            Assert.That(_codec.Encode(received), Is.EqualTo(_codec.Encode(update)));
        }

        [Test]
        public void An_unknown_type_is_refused()
        {
            Assert.That(() => _codec.DecodeAction("{\"type\":\"FileInfo\",\"playerId\":\"a\"}"), Throws.InstanceOf<JsonException>());
        }

        private static IEnumerable<Type> ConcreteTypes(Type parent)
        {
            return parent.Assembly.GetTypes().Where(type => parent.IsAssignableFrom(type) && !type.IsAbstract);
        }

        private static object Sample(Type type)
        {
            System.Reflection.ConstructorInfo constructor = type.GetConstructors().OrderByDescending(item => item.GetParameters().Length).First();
            return constructor.Invoke(constructor.GetParameters().Select(parameter => SampleValue(parameter.ParameterType)).ToArray());
        }

        private static object SampleValue(Type type)
        {
            if (type == typeof(string))
            {
                return "x";
            }

            if (type == typeof(int))
            {
                return 4;
            }

            if (type == typeof(IReadOnlyList<int>))
            {
                return new[] { 1, 6 };
            }

            if (type == typeof(IReadOnlyList<string>))
            {
                return new[] { "x", "y" };
            }

            if (type == typeof(IReadOnlyDictionary<string, int>))
            {
                return new Dictionary<string, int> { ["x"] = 2 };
            }

            throw new NotSupportedException(type.Name);
        }
    }
}
