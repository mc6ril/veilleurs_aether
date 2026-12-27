using System;
using System.Linq;
using Veilleurs.Adapters;
using Veilleurs.Adapters.Tests;
using Veilleurs.Core;

int games = args.Length > 0 ? int.Parse(args[0]) : 2000;
GameDefinition definition = new GameDataReader(ProjectFiles.DataFolder).Read("tutoriel").Definition;
Console.WriteLine($"Tutoriel, {games} parties par ligne");
Console.WriteLine("| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros |");
Console.WriteLine("|---|---|---|---|---|---|");
foreach (double idle in new[] { 0, 0.1, 0.2, 0.3 })
{
    foreach (BotStyle style in new[]
    {
        new BotStyle("Prudent, à deux", idle, 3, false, 2),
        new BotStyle("Prudent, à trois", idle, 3, false, 3),
        new BotStyle("Acharné, à deux", idle, 0, true, 2),
        new BotStyle("Curieux, à deux", idle, 3, false, 2, true)
    })
    {
        var results = Enumerable.Range(1, games).AsParallel().Select(seed => Play(style, seed)).ToList();
        Console.WriteLine(FormattableString.Invariant(
            $"| {style.Name} | {idle:P0} | {results.Average(item => item.Won ? 1.0 : 0.0):P1} | {results.Average(item => item.Day):F1} ({results.Min(item => item.Day)}-{results.Max(item => item.Day)}) | {results.Average(item => item.Rust):F1} | {results.Average(item => item.Falls):F1} |"));
    }
}

(bool Won, int Day, int Rust, int Falls) Play(BotStyle style, int seed)
{
    Game game = Game.Create(definition, new[] { "joueur-1" }, new SeededDice((ulong)seed * 7919));
    TutorialBot bot = new TutorialBot(definition, style, seed);
    GameState state = game.PublicSnapshot();
    int falls = 0;
    for (int count = 0; state.Status == GameStatus.InProgress; count++)
    {
        ActionResult result = game.Execute(bot.Next(state));
        if (result.Refusal != Refusal.None || count > 5000)
        {
            throw new InvalidOperationException($"Partie {seed} bloquée : {result.Refusal}");
        }

        falls += result.Facts.Count(fact => fact is HeroFell);
        state = game.PublicSnapshot();
    }

    return (state.Status == GameStatus.Won, state.Day, state.Rust, falls);
}
