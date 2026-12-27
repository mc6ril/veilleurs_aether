using System.Collections.Generic;

namespace Veilleurs.Core
{
    public sealed class PlayerState
    {
        public string Id { get; set; }

        public List<string> HeroIds { get; set; } = new List<string>();

        public PlayerState Copy()
        {
            return new PlayerState { Id = Id, HeroIds = new List<string>(HeroIds) };
        }
    }
}
