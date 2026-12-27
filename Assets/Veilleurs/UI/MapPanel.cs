using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Veilleurs.Adapters;

namespace Veilleurs.UI
{
    internal sealed class MapPanel
    {
        private const float RoadBend = 0.09f;

        private static readonly Color RoadShadow = new Color(0.03f, 0.03f, 0.03f, 0.45f);
        private static readonly Color Road = new Color(0.78f, 0.68f, 0.5f, 0.5f);
        private static readonly Color Route = new Color(0.96f, 0.82f, 0.5f, 0.9f);
        private static readonly Color CostlyRoute = new Color(0.93f, 0.45f, 0.32f, 0.9f);

        private readonly IGameScreen _screen;
        private readonly Action<MoveView> _preview;
        private readonly VisualElement _roads;
        private readonly VisualElement _regions = Build.Box("couche");
        private readonly Dictionary<string, Button> _spots = new Dictionary<string, Button>();
        private readonly VisualElement _card = Build.Box("fiche-region");
        private GameView _view;
        private MoveView _route;
        private RegionView _described;

        public MapPanel(IGameScreen screen, Action<MoveView> preview)
        {
            _screen = screen;
            _preview = preview;
            _roads = Build.Box("couche");
            _roads.generateVisualContent += DrawRoads;
            _regions.pickingMode = PickingMode.Ignore;
            VisualElement terrain = Build.Box("terrain");
            terrain.AddToClassList("terrain-" + screen.View.ChronicleId);
            terrain.pickingMode = PickingMode.Ignore;
            Root = Build.Box("carte", terrain, _roads, _regions, _card);
        }

        public VisualElement Root { get; }

        public void Show(GameView view)
        {
            _view = view;
            _regions.Clear();
            foreach (RegionView region in view.Regions)
            {
                _regions.Add(CreateRegion(region));
            }

            Restore();
        }

        private static string CostOf(MoveView move)
        {
            if (!move.Arrives)
            {
                return $"Trop loin pour aujourd'hui : il s'arrêtera en chemin, après {FrenchText.Count(move.Cycles, "Cycle")}.";
            }

            return move.Overtime > 0
                ? $"{FrenchText.Count(move.Cycles + move.Overtime, "Cycle")}, dont {move.Overtime} en plus de sa journée : -{move.WillpowerCost} de volonté"
                : FrenchText.Count(move.Cycles, "Cycle");
        }

        private void DrawRoads(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.lineCap = LineCap.Round;
            foreach (LinkView link in _view.Links)
            {
                Draw(painter, RoadShadow, 8, link.FromId, link.ToId);
            }

            foreach (LinkView link in _view.Links)
            {
                Draw(painter, Road, 2.5f, link.FromId, link.ToId);
            }

            HeroView hero = _view.Heroes.First(candidate => candidate.IsSelected);
            string from = hero.RegionId;
            foreach (string step in _route?.Steps ?? Array.Empty<string>())
            {
                Draw(painter, _route.NeedsConfirmation ? CostlyRoute : Route, 4, from, step);
                from = step;
            }
        }

        private void Draw(Painter2D painter, Color color, float width, string fromId, string toId)
        {
            Vector2 from = PositionOf(fromId);
            Vector2 to = PositionOf(toId);
            Vector2 direction = (to - from).normalized;
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            Vector2 start = from + direction * RadiusOf(fromId);
            Vector2 end = to - direction * RadiusOf(toId);
            painter.MoveTo(start);
            painter.QuadraticCurveTo((start + end) / 2 + BendOf(fromId, toId, end - start), end);
            painter.Stroke();
        }

        private static Vector2 BendOf(string fromId, string toId, Vector2 road)
        {
            bool isForward = string.CompareOrdinal(fromId, toId) < 0;
            Vector2 side = isForward ? new Vector2(-road.y, road.x) : new Vector2(road.y, -road.x);
            bool isLeft = (fromId.Length + toId.Length) % 2 == 0;
            return side * (isLeft ? RoadBend : -RoadBend);
        }

        private Vector2 PositionOf(string regionId)
        {
            RegionView region = _view.Regions.First(candidate => candidate.Id == regionId);
            return new Vector2(region.X, region.Y) * _roads.contentRect.size / 100f;
        }

        private float RadiusOf(string regionId)
        {
            return _spots[regionId].layout.width / 2;
        }

        private VisualElement CreateRegion(RegionView region)
        {
            Button spot = new Button(() => _screen.SelectRegion(region.Id)) { name = "region-" + region.Id };
            _spots[region.Id] = spot;
            spot.AddToClassList("region");
            spot.EnableInClassList("lieu", region.IsPlace);
            spot.AddToClassList("lieu-" + region.Id);
            spot.EnableInClassList("abimee", region.EntryCost > 1);
            spot.EnableInClassList("a-portee", region.Move != null && !region.Move.NeedsConfirmation);
            spot.EnableInClassList("a-portee-chere", region.Move != null && region.Move.Arrives && region.Move.NeedsConfirmation);
            spot.EnableInClassList("region-objectif", region.IsObjective);
            WatchPointer(spot, region);
            if (region.HasFog)
            {
                spot.Add(Build.Text("?", "brouillard"));
            }

            Label caption = Build.Text(region.Name, "nom-region");
            caption.EnableInClassList("nom-lieu", region.IsPlace);
            caption.EnableInClassList("nom-citadelle", region.Id == "citadelle");
            caption.pickingMode = PickingMode.Ignore;
            VisualElement anchor = Build.Box("ancre", spot, caption, CreateTokens(region));
            anchor.pickingMode = PickingMode.Ignore;
            anchor.style.left = Length.Percent(region.X);
            anchor.style.top = Length.Percent(region.Y);
            if (region.IsObjective)
            {
                Label mark = Build.Text("!", "repere");
                mark.EnableInClassList("repere-lieu", region.IsPlace);
                mark.pickingMode = PickingMode.Ignore;
                anchor.Add(mark);
            }

            anchor.Add(CreateSites(region));
            if (region.Move != null && region.Move.Arrives)
            {
                anchor.Add(CreateCost(region));
            }

            return anchor;
        }

        private static Label CreateCost(RegionView region)
        {
            Label cost = Build.Text((region.Move.Cycles + region.Move.Overtime).ToString(), "cout");
            cost.EnableInClassList("cout-lieu", region.IsPlace);
            cost.EnableInClassList("cout-cher", region.Move.NeedsConfirmation);
            cost.pickingMode = PickingMode.Ignore;
            return cost;
        }

        private VisualElement CreateSites(RegionView region)
        {
            VisualElement sites = Build.Box("sites");
            sites.EnableInClassList("sites-lieu", region.IsPlace);
            sites.pickingMode = PickingMode.Ignore;
            foreach (SiteView site in region.Sites)
            {
                bool isActive = site.CommandId != null;
                VisualElement mark = isActive
                    ? Build.Button(site.CommandId, site.Action, () => _screen.Press(site.CommandId))
                    : Build.Text(site.Name, "site");
                mark.AddToClassList("site");
                mark.AddToClassList("site-" + site.Kind);
                mark.EnableInClassList("site-actif", isActive);
                mark.pickingMode = isActive ? PickingMode.Position : PickingMode.Ignore;
                sites.Add(mark);
            }

            return sites;
        }

        private VisualElement CreateTokens(RegionView region)
        {
            VisualElement tokens = Build.Box("jetons");
            tokens.EnableInClassList("jetons-lieu", region.IsPlace);
            tokens.pickingMode = PickingMode.Ignore;
            foreach (TokenView hero in region.Heroes)
            {
                VisualElement pawn = Build.Box("pion");
                pawn.AddToClassList("heros-" + hero.Id);
                pawn.EnableInClassList("pion-choisi", _view.Heroes.Any(candidate => candidate.IsSelected && candidate.Id == hero.Id));
                pawn.pickingMode = PickingMode.Ignore;
                tokens.Add(pawn);
            }

            foreach (TokenView creature in region.Creatures)
            {
                VisualElement pawn = CreateToken(creature, region, "Attaquer");
                pawn.AddToClassList("creature");
                pawn.AddToClassList("creature-" + creature.Id);
                tokens.Add(pawn);
            }

            foreach (TokenView item in region.Items)
            {
                VisualElement token = CreateToken(item, region, "Ramasser");
                token.AddToClassList("objet");
                token.Add(Build.Text(item.Initial, "initiale"));
                tokens.Add(token);
            }

            return tokens;
        }

        private VisualElement CreateToken(TokenView token, RegionView region, string action)
        {
            if (token.CommandId == null)
            {
                VisualElement idle = new VisualElement();
                idle.pickingMode = PickingMode.Ignore;
                return idle;
            }

            Button button = new Button(() => _screen.Press(token.CommandId)) { name = token.CommandId };
            button.AddToClassList("jeton-actif");
            Label label = Build.Text(action, "etiquette-action");
            label.pickingMode = PickingMode.Ignore;
            button.Add(label);
            WatchPointer(button, region);
            return button;
        }

        private void WatchPointer(VisualElement element, RegionView region)
        {
            element.RegisterCallback<PointerEnterEvent>(_ => Describe(region));
            element.RegisterCallback<PointerLeaveEvent>(_ => Restore());
        }

        private void Restore()
        {
            RegionView pending = _view.Regions.FirstOrDefault(region => region.IsAwaitingConfirmation);
            if (pending == null)
            {
                Leave();
            }
            else
            {
                Describe(pending);
            }
        }

        private void Leave()
        {
            _described = null;
            _card.style.display = DisplayStyle.None;
            Trace(null);
        }

        private void Trace(MoveView route)
        {
            _route = route;
            _roads.MarkDirtyRepaint();
            _preview(route);
        }

        private void Describe(RegionView region)
        {
            if (ReferenceEquals(region, _described))
            {
                return;
            }

            _described = region;
            Trace(region.Move);
            _card.Clear();
            _card.Add(Build.Text(region.Name, "nom-fiche"));
            if (region.Details.Length > 0)
            {
                _card.Add(Build.Text(region.Details, "texte"));
            }

            if (region.Move != null)
            {
                Label cost = Build.Text(CostOf(region.Move), "cout-fiche");
                cost.EnableInClassList("cout-fiche-cher", region.Move.NeedsConfirmation);
                _card.Add(cost);
            }

            if (region.IsAwaitingConfirmation)
            {
                _card.Add(Build.Box("ligne", _view.Commands
                    .Where(command => command.Id == CommandIds.Move || command.Id == CommandIds.CancelMove)
                    .Select(CreateAnswer).ToArray()));
            }

            Place(region);
        }

        private Button CreateAnswer(CommandView command)
        {
            Button button = Build.Button(command.Id, command.Label, () => _screen.Press(command.Id));
            button.EnableInClassList("bouton-discret", command.Id == CommandIds.CancelMove);
            return button;
        }

        private void Place(RegionView region)
        {
            bool isRight = region.X > 55;
            bool isLow = region.Y > 60;
            _card.style.display = _card.childCount > 1 ? DisplayStyle.Flex : DisplayStyle.None;
            _card.pickingMode = region.IsAwaitingConfirmation ? PickingMode.Position : PickingMode.Ignore;
            _card.style.left = isRight ? StyleKeyword.Auto : Length.Percent(region.X);
            _card.style.right = isRight ? Length.Percent(100 - region.X) : StyleKeyword.Auto;
            _card.style.top = isLow ? StyleKeyword.Auto : Length.Percent(region.Y);
            _card.style.bottom = isLow ? Length.Percent(100 - region.Y) : StyleKeyword.Auto;
        }
    }
}
