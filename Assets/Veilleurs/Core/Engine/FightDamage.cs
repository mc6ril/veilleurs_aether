using System;
using System.Collections.Generic;
using System.Linq;

namespace Veilleurs.Core
{
    internal sealed class FightDamage
    {
        private readonly GameContext _context;
        private readonly HeroCondition _condition;

        public FightDamage(GameContext context, HeroCondition condition)
        {
            _context = context;
            _condition = condition;
        }

        public void HurtCreature(CreatureState creature, int damage)
        {
            int willpower = Math.Max(0, creature.Willpower - damage);
            _context.Emit(new CreatureWillpowerChanged(creature.Key, willpower - creature.Willpower, willpower));
            creature.Willpower = willpower;
        }

        public void HurtHeroes(IEnumerable<HeroState> participants, int damage)
        {
            List<HeroState> targets = Targets(participants.ToList());
            int share = damage / targets.Count;
            int rest = damage % targets.Count;
            foreach (HeroState hero in targets.OrderByDescending(target => target.Willpower).ToList())
            {
                int received = share + (rest > 0 ? 1 : 0);
                rest = Math.Max(0, rest - 1);
                Hurt(hero, received);
            }
        }

        private void Hurt(HeroState hero, int damage)
        {
            bool absorbs = _context.DefinitionOf(hero).Ability == HeroAbility.AbsorbOneDamage;
            _condition.ChangeWillpower(hero, -Math.Max(0, absorbs ? damage - 1 : damage));
        }

        private List<HeroState> Targets(List<HeroState> participants)
        {
            List<HeroState> melee = participants.Where(hero => _context.DefinitionOf(hero).Range == HeroRange.Melee).ToList();
            return melee.Count > 0 ? melee : participants;
        }
    }
}
