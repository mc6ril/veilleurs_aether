using System;
using System.Collections.Generic;

namespace Veilleurs.Core.Tests
{
    public sealed class ScriptedDice : IDice
    {
        private readonly Queue<int> _values;

        public ScriptedDice(params int[] values)
        {
            _values = new Queue<int>(values);
        }

        public ulong State => 0;

        public int Remaining => _values.Count;

        public int Roll(int sides)
        {
            if (_values.Count == 0)
            {
                throw new InvalidOperationException("Jet non prévu par le test.");
            }

            return _values.Dequeue();
        }
    }
}
