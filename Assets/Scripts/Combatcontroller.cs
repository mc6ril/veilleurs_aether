using System.Collections.Generic;
using System.Linq;

// C# PUR : chef d'orchestre d'une phase de combat.
// Machine a etats qui SE MET EN PAUSE pour les decisions du joueur.
//
// Cycle d'un round :
//   1) Phase de PAIEMENT : chaque heros actif paie 1 Cycle.
//        - s'il a un Cycle normal -> il le depense, aucun choix.
//        - s'il est a sec -> DECISION requise : puiser un bonus (-1 volonte)
//          ou se retirer. Le controleur passe en AwaitingDecisions et attend.
//   2) Quand tous les paiements sont regles -> ReadyToRoll.
//   3) rollRound() lance les des, resout le round, puis relance un round
//      (ou termine si victoire / defaite).
//   Fuite totale : si apres paiement plus aucun heros actif mais au moins
//   un vivant -> l'ennemi regenere et le combat se termine (Fled).

public enum CombatStatus { AwaitingDecisions, ReadyToRoll, Finished }
public enum CombatFinalOutcome { None, HeroesWin, HeroesDefeated, Fled }

// Un combattant heros, adosse a l'etat de cycles/volonte.
// (On le construit depuis HeroState au moment d'engager le combat.)
public class CombatHero : IDamageable
{
    public string Name => name;
    public int Willpower { get => willpower; set => willpower = value; }
    public HeroAbility Ability => ability;

    public string name;
    public int numDice;
    public int dieMax;
    public int attackPower;       // bonus fixe ajoute au meilleur de
    public int willpower;
    public int cyclesRemaining;
    public int bonusCyclesLeft;
    public CombatRange range;
    public HeroAbility ability = HeroAbility.None;
    public bool retired;

    public bool IsDown => willpower <= 0;
    public bool IsActive => !IsDown && !retired;
    public bool HasNormalCycle => cyclesRemaining > 0;
    public bool HasBonus => bonusCyclesLeft > 0;
}

public class CombatEnemy
{
    public string name;
    public int numDice;
    public int dieMax;
    public int attackPower;       // bonus fixe ajoute au meilleur de
    public int willpower;
    public int maxWillpower;

    public bool IsDown => willpower <= 0;
}

public class CombatController
{
    public CombatStatus status = CombatStatus.AwaitingDecisions;
    public CombatFinalOutcome outcome = CombatFinalOutcome.None;
    public List<string> log = new List<string>();

    // Les heros a sec en attente d'une decision (puiser / se retirer).
    public List<string> pendingDecisions = new List<string>();

    public List<CombatHero> heroes;
    public CombatEnemy enemy;
    private IDiceRoller dice;

    public CombatController(List<CombatHero> heroes, CombatEnemy enemy, IDiceRoller dice)
    {
        this.heroes = heroes;
        this.enemy = enemy;
        this.dice = dice;
        BeginRound();
    }

    // Debut de round : phase de paiement.
    private void BeginRound()
    {
        pendingDecisions.Clear();
        foreach (var h in heroes.Where(x => x.IsActive))
        {
            if (h.HasNormalCycle)
                h.cyclesRemaining--;           // paie sans choix
            else
                pendingDecisions.Add(h.name);  // a sec -> decision requise
        }

        if (pendingDecisions.Count > 0)
            status = CombatStatus.AwaitingDecisions;
        else
            AfterPayment();
    }

    // --- Reponses du joueur (ou de l'UI) pour un heros a sec ---

    // Le heros puise dans un Cycle bonus (-1 volonte). S'il n'a plus de
    // bonus, il est force de se retirer.
    public void DecidePuiseBonus(string heroName)
    {
        var h = heroes.First(x => x.name == heroName);
        if (h.HasBonus)
        {
            h.bonusCyclesLeft--;
            h.willpower--;
            log.Add($"{heroName} puise dans un Cycle bonus (-1 volonte -> {h.willpower}).");
        }
        else
        {
            h.retired = true;
            log.Add($"{heroName} n'a plus de bonus -> retrait force.");
        }
        ResolvePending(heroName);
    }

    // Le heros choisit de se retirer.
    public void DecideRetire(string heroName)
    {
        var h = heroes.First(x => x.name == heroName);
        h.retired = true;
        log.Add($"{heroName} choisit de se retirer.");
        ResolvePending(heroName);
    }

    private void ResolvePending(string heroName)
    {
        pendingDecisions.RemoveAll(p => p == heroName);
        if (pendingDecisions.Count == 0)
            AfterPayment();
    }

    private void AfterPayment()
    {
        if (CheckAllGone()) return;
        status = CombatStatus.ReadyToRoll;
    }

    // Fuite totale (tous partis, au moins un vivant) -> regeneration.
    // Ou defaite (tous a terre).
    private bool CheckAllGone()
    {
        bool anyActive = heroes.Any(h => h.IsActive);
        bool anyAlive = heroes.Any(h => !h.IsDown);

        if (!anyActive && anyAlive)
        {
            enemy.willpower = enemy.maxWillpower;
            outcome = CombatFinalOutcome.Fled;
            status = CombatStatus.Finished;
            log.Add($"Tous les heros ont quitte -> {enemy.name} regenere a {enemy.willpower}.");
            return true;
        }
        if (!anyAlive)
        {
            outcome = CombatFinalOutcome.HeroesDefeated;
            status = CombatStatus.Finished;
            return true;
        }
        return false;
    }



    // Lance les des et resout le round. A appeler quand status == ReadyToRoll.
    public void RollRound()
    {
        if (status != CombatStatus.ReadyToRoll) return;

        var active = heroes.Where(h => h.IsActive).ToList();

        // SECURITE : sans combattant actif, aucun degat ne peut etre
        // inflige ni subi -> le combat tournerait en boucle.
        // On termine proprement (fuite si des heros sont encore vivants).
        if (active.Count == 0)
        {
            bool anyAlive = heroes.Any(h => !h.IsDown);
            if (anyAlive)
            {
                enemy.willpower = enemy.maxWillpower;
                outcome = CombatFinalOutcome.Fled;
                log.Add($"Plus aucun combattant : {enemy.name} regenere.");
            }
            else
            {
                outcome = CombatFinalOutcome.HeroesDefeated;
            }
            status = CombatStatus.Finished;
            return;
        }

        int heroTotal = 0;
        foreach (var h in active)
            heroTotal += CombatMath.BestOf(dice, h.numDice, h.dieMax, h.ability) + h.attackPower;

        int enemyBest = CombatMath.BestOf(dice, enemy.numDice, enemy.dieMax) + enemy.attackPower;

        if (heroTotal > enemyBest)
        {
            enemy.willpower -= heroTotal;
            log.Add($"Round: {heroTotal} vs {enemyBest} -> {enemy.name} -{heroTotal} (reste {System.Math.Max(0, enemy.willpower)})");
        }
        else
        {
            var melee = active.Where(h => h.range == CombatRange.Melee).ToList();
            var receivers = melee.Count > 0 ? melee : active.Where(h => h.range == CombatRange.Ranged).ToList();
            var hit = CombatMath.Distribute(receivers, enemyBest);
            if (heroTotal == enemyBest) enemy.willpower -= heroTotal;
            log.Add($"Round: {heroTotal} vs {enemyBest} -> {string.Join("+", hit)} encaissent {enemyBest}");
        }

        if (enemy.IsDown)
        {
            outcome = CombatFinalOutcome.HeroesWin;
            status = CombatStatus.Finished;
            log.Add($"{enemy.name} vaincu !");
            return;
        }
        if (heroes.All(h => h.IsDown))
        {
            outcome = CombatFinalOutcome.HeroesDefeated;
            status = CombatStatus.Finished;
            log.Add("Tous les heros sont a terre.");
            return;
        }

        BeginRound(); // enchaine le round suivant (nouvelle phase de paiement)
    }
}