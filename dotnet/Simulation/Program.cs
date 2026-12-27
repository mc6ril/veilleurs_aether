using System;
using System.Collections.Generic;
using System.Linq;
using Veilleurs.Adapters;
using Veilleurs.Adapters.Tests;
using Veilleurs.Core;

string chronicleId = args[0];
int games = int.Parse(args[1]);
GameDefinition definition = new GameDataReader(ProjectFiles.DataFolder).Read(chronicleId).Definition;
Console.WriteLine($"{chronicleId}, {games} parties par ligne");
Console.WriteLine("| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros | Achats |");
Console.WriteLine("|---|---|---|---|---|---|---|");
foreach (double idle in new[] { 0, 0.1, 0.2, 0.3 })
{
    foreach ((BotStyle style, Func<int, Func<GameState, GameAction>> createBot) in chronicleId == "tutoriel" ? Tutorial(idle) : ChronicleOne(idle))
    {
        var results = Enumerable.Range(1, games).AsParallel().Select(seed => Play(createBot(seed), seed)).ToList();
        Console.WriteLine(FormattableString.Invariant(
            $"| {style.Name} | {idle:P0} | {results.Average(item => item.Won ? 1.0 : 0.0):P1} | {results.Average(item => item.Day):F1} ({results.Min(item => item.Day)}-{results.Max(item => item.Day)}) | {results.Average(item => item.Rust):F1} | {results.Average(item => item.Falls):F1} | {results.Average(item => item.Purchases):F1} |"));
    }
}

IEnumerable<(BotStyle, Func<int, Func<GameState, GameAction>>)> Tutorial(double idle)
{
    return new[]
    {
        new BotStyle("Prudent, à deux", idle, 3, false, 2),
        new BotStyle("Prudent, à trois", idle, 3, false, 3),
        new BotStyle("Acharné, à deux", idle, 0, true, 2),
        new BotStyle("Curieux, à deux", idle, 3, false, 2, true)
    }.Select(style => (style, (Func<int, Func<GameState, GameAction>>)(seed => new TutorialBot(definition, style, seed).Next)));
}

IEnumerable<(BotStyle, Func<int, Func<GameState, GameAction>>)> ChronicleOne(double idle)
{
    foreach (int breaches in new[] { 0, 1, 2, 3 })
    {
        BotStyle style = new BotStyle($"{breaches} brèches refermées", idle, 0, true, 2, true);
        yield return (style, seed => new ChronicleOneBot(definition, style, breaches, seed).Next);
    }
}

(bool Won, int Day, int Rust, int Falls, int Purchases) Play(Func<GameState, GameAction> next, int seed)
{
    Game game = Game.Create(definition, new[] { "joueur-1" }, new SeededDice((ulong)seed * 7919));
    GameState state = game.PublicSnapshot();
    int falls = 0;
    int purchases = 0;
    for (int count = 0; state.Status == GameStatus.InProgress; count++)
    {
        GameAction action = next(state);
        ActionResult result = game.Execute(action);
        if (result.Refusal != Refusal.None || count > 5000)
        {
            throw new InvalidOperationException($"Partie {seed} bloquée : {action} {result.Refusal}");
        }

        falls += result.Facts.Count(fact => fact is HeroFell);
        purchases += result.Facts.Count(fact => fact is OfferBought);
        state = game.PublicSnapshot();
    }

    return (state.Status == GameStatus.Won, state.Day, state.Rust, falls, purchases);
}
