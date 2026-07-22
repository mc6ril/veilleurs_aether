using System.Collections.Generic;

// Objets poses au sol, par region : depot, consultation et ramassage manuel.
internal class LootController
{
    private readonly TurnController tc;

    // Objets poses au sol, par region
    private readonly Dictionary<string, List<string>> itemsOnGround = new Dictionary<string, List<string>>();

    public LootController(TurnController tc)
    {
        this.tc = tc;
    }

    public void PlaceItemOnGround(string itemId, string regionId)
    {
        if (!itemsOnGround.ContainsKey(regionId))
            itemsOnGround[regionId] = new List<string>();
        itemsOnGround[regionId].Add(itemId);
    }

    public List<string> ItemsAt(string regionId)
    {
        return itemsOnGround.ContainsKey(regionId)
            ? new List<string>(itemsOnGround[regionId])
            : new List<string>();
    }

    // Ramassage MANUEL : le joueur clique explicitement.
    public ActionResult PickUpItem(string heroId, string itemId)
    {
        if (tc.phase != GamePhase.Day)
            return ActionResult.Fail("Ce n'est pas le jour.");

        HeroState h = tc.state.GetHero(heroId);
        if (h == null) return ActionResult.Fail($"Heros '{heroId}' introuvable.");

        string region = h.currentRegionId;
        if (!itemsOnGround.ContainsKey(region) || !itemsOnGround[region].Contains(itemId))
            return ActionResult.Fail($"'{itemId}' n'est pas ici.");

        itemsOnGround[region].Remove(itemId);
        h.inventory.Add(itemId);
        tc.log.Add($"{heroId} ramasse {itemId}.");

        if (tc.eventEngine != null)
            foreach (string m in tc.eventEngine.OnItemPickedUp(itemId, heroId))
                tc.log.Add(m);

        tc.victory.CheckVictory();
        return ActionResult.Ok($"{itemId} ramasse.");
    }
}
