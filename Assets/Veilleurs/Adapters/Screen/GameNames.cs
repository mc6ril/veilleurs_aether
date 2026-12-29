using System.Collections.Generic;
using System.Linq;
using Veilleurs.Core;

namespace Veilleurs.Adapters
{
    internal sealed class GameNames
    {
        private const string UnknownRegion = "Région inconnue";

        private readonly GameTexts _texts;
        private readonly Dictionary<string, string> _creatureIds;
        private readonly IReadOnlyList<BreachDefinition> _breaches;
        private readonly HashSet<string> _companions;
        private HashSet<string> _hiddenRegions = new HashSet<string>();

        public GameNames(GameData data)
        {
            _texts = data.Texts;
            ChronicleDefinition chronicle = data.Definition.Chronicle;
            _breaches = chronicle.Breaches;
            _companions = new HashSet<string>(chronicle.Companions.Select(companion => companion.ItemId));
            _creatureIds = chronicle.Creatures
                .Concat(chronicle.Events.SelectMany(item => item.Effects).Concat(chronicle.Fogs.SelectMany(fog => fog.Effects))
                    .OfType<CreatureAppears>().Select(effect => effect.Placement))
                .ToDictionary(placement => placement.Key, placement => placement.CreatureId);
        }

        public void HideRegions(IEnumerable<string> regionIds)
        {
            _hiddenRegions = new HashSet<string>(regionIds);
        }

        public bool IsHidden(string regionId)
        {
            return _hiddenRegions.Contains(regionId);
        }

        public string Hero(string id)
        {
            return _texts.Heroes.TryGetValue(id, out NamedText text) ? text.Name : id;
        }

        public string HeroAbility(string id)
        {
            return _texts.Heroes.TryGetValue(id, out NamedText text) ? text.Description : string.Empty;
        }

        public string Creature(string id)
        {
            return Find(_texts.Creatures, id);
        }

        public string CreatureByKey(string key)
        {
            return Creature(CreatureId(key));
        }

        public string CreatureId(string key)
        {
            return _creatureIds.TryGetValue(key, out string id) ? id : _breaches.FirstOrDefault(breach => breach.IsOriginOf(key))?.CreatureId ?? key;
        }

        public string Region(string id)
        {
            return IsHidden(id) ? UnknownRegion : Find(_texts.Regions, id);
        }

        public string Item(string id)
        {
            return Find(_texts.Items, id);
        }

        public bool IsCompanion(string itemId)
        {
            return _companions.Contains(itemId);
        }

        public string Offer(string id)
        {
            return Find(_texts.Offers, id);
        }

        public ObjectiveView Objective(string id)
        {
            ObjectiveText text = _texts.Objectives[id];
            return new ObjectiveView(text.Name, text.Description);
        }

        public IReadOnlyList<string> ObjectiveRegions(string id)
        {
            return _texts.Objectives[id].Regions;
        }

        public StoryView Introduction()
        {
            return ToView(_texts.Introduction);
        }

        public StoryView Event(string id)
        {
            return _texts.Events.TryGetValue(id, out StoryText text) ? ToView(text) : null;
        }

        private static StoryView ToView(StoryText text)
        {
            return new StoryView(text.Name, text.Description, text.Lesson);
        }

        private static string Find(IReadOnlyDictionary<string, string> texts, string id)
        {
            return texts.TryGetValue(id, out string text) ? text : id;
        }
    }
}
