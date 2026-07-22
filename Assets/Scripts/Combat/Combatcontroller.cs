using System.Collections.Generic;
using System.Linq;

// C# PUR : chef d'orchestre d'une phase de combat.
//
// Cycle d'un round :
//   1) Phase de PAIEMENT : chaque heros actif paie 1 Cycle.
//        - s'il a un Cycle normal -> il le depense.
//        - s'il est a sec -> retrait automatique, aucune decision a prendre.
//   2) ReadyToRoll.
//   3) rollRound() lance les des, resout le round, puis relance un round
//      (ou termine si victoire / defaite).
//   Fuite totale : si apres paiement plus aucun heros actif mais au moins
//   un vivant -> l'ennemi regenere et le combat se termine (Fled).

public enum CombatStatus { ReadyToRoll, Finished }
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
    public CombatRange range;
    public HeroAbility ability = HeroAbility.None;
    public bool retired;

    public bool IsDown => willpower <= 0;
    public bool IsActive => !IsDown && !retired;
    public bool HasNormalCycle => cyclesRemaining > 0;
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
    public CombatStatus status = CombatStatus.ReadyToRoll;
    public CombatFinalOutcome outcome = CombatFinalOutcome.None;
    public List<string> log = new List<string>();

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

    // Debut de round : phase de paiement. Un heros a sec est retire
    // automatiquement du combat, sans decision a prendre.
    private void BeginRound()
    {
        foreach (var h in heroes.Where(x => x.IsActive))
        {
            if (h.HasNormalCycle)
                h.cyclesRemaining--;
            else
            {
                h.retired = true;
                log.Add($"{h.name} n'a plus de Cycle -> retrait automatique.");
            }
        }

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

        log.Add("--- Round ---");

        int heroTotal = 0;
        foreach (var h in active)
        {
            var rolls = new List<int>();
            int best = CombatMath.BestOf(dice, h.numDice, h.dieMax, h.ability, rolls);
            int contribution = best + h.attackPower;
            heroTotal += contribution;
            log.Add($"  {h.name} : des [{string.Join(", ", rolls)}] -> meilleur {best} +{h.attackPower} = {contribution}");
        }

        var enemyRolls = new List<int>();
        int enemyBestDie = CombatMath.BestOf(dice, enemy.numDice, enemy.dieMax, HeroAbility.None, enemyRolls);
        int enemyBest = enemyBestDie + enemy.attackPower;
        log.Add($"  {enemy.name} : des [{string.Join(", ", enemyRolls)}] -> meilleur {enemyBestDie} +{enemy.attackPower} = {enemyBest}");

        if (heroTotal > enemyBest)
        {
            enemy.willpower -= heroTotal;
            log.Add($"{heroTotal} contre {enemyBest} : {enemy.name} encaisse {heroTotal} (reste {System.Math.Max(0, enemy.willpower)})");
        }
        else
        {
            var melee = active.Where(h => h.range == CombatRange.Melee).ToList();
            var receivers = melee.Count > 0 ? melee : active.Where(h => h.range == CombatRange.Ranged).ToList();
            var hit = CombatMath.Distribute(receivers, enemyBest);
            if (heroTotal == enemyBest) enemy.willpower -= heroTotal;
            string names = hit.Count > 0 ? string.Join(" + ", hit) : "personne";
            log.Add($"{heroTotal} contre {enemyBest} : {names} encaisse{(hit.Count > 1 ? "nt" : "")} {enemyBest}");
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