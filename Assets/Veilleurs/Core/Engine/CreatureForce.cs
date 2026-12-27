using System;

namespace Veilleurs.Core
{
    public static class CreatureForce
    {
        public static int Of(CreatureDefinition definition, CreatureState creature)
        {
            return Math.Max(0, definition.Force - creature.ForceLost);
        }
    }
}
