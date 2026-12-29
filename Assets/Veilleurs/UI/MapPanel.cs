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
        private const float RoadGap = 10;
        private const float RoadDot = 1.7f;
        private const float MarchGap = 15;
        private const int MarchFrame = 50;
        private const int BreachFrame = 40;
        private const float BreachSpeed = 30;

        private static readonly Color RoadShadow = new Color(0.03f, 0.03f, 0.03f, 0.45f);
        private static readonly Color Road = new Color(0.88f, 0.78f, 0.56f, 0.9f);
        private static readonly Color Route = new Color(0.96f, 0.82f, 0.5f, 0.9f);
        private static readonly Color MarchTonight = new Color(1f, 0.36f, 0.26f, 0.95f);
        private static readonly Color MarchLater = new Color(1f, 0.36f, 0.26f, 0.3f);
        private static readonly Color CostlyRoute = new Color(0.93f, 0.45f, 0.32f, 0.9f);

        private readonly IGameScreen _screen;
        private readonly Action<MoveView> _preview;
        private readonly VisualElement _roads;
        private readonly MistLayer _mist = new MistLayer();
        private readonly VisualElement _trace = Build.Box("couche");
        private readonly VisualElement _marches = Build.Box("couche");
        private readonly VisualElement _regions = Build.Box("couche");
        private readonly Dictionary<string, Button> _spots = new Dictionary<string, Button>();
        private readonly EffectLayer _effects = new EffectLayer();
        private readonly PawnSlide _slide = new PawnSlide();
        private readonly VisualElement _card = Build.Box("fiche-region");
        private GameView _view;
        private MoveView _route;
        private RegionView _described;
        private float _marchPhase;

        public MapPanel(IGameScreen screen, Action<MoveView> preview)
        {
            _screen = screen;
            _preview = preview;
            _roads = Build.Box("couche");
            _roads.generateVisualContent += DrawRoads;
            _trace.generateVisualContent += DrawTrace;
            _trace.pickingMode = PickingMode.Ignore;
            _marches.generateVisualContent += DrawMarches;
            _marches.pickingMode = PickingMode.Ignore;
            _marches.schedule.Execute(AnimateMarches).Every(MarchFrame);
            _regions.pickingMode = PickingMode.Ignore;
            VisualElement terrain = Build.Box("terrain");
            terrain.AddToClassList("terrain-" + screen.View.ChronicleId);
            terrain.pickingMode = PickingMode.Ignore;
            Root = Build.Box("carte", terrain, _roads, _mist.Root, _trace, _marches, _regions, _effects.Root, _card);
        }

        public VisualElement Root { get; }

        public void Show(GameView view)
        {
            _view = view;
            _mist.Show(view);
            _regions.Clear();
            foreach (RegionView region in view.Regions)
            {
                _regions.Add(CreateRegion(region));
            }

            foreach (EffectView effect in view.Effects)
            {
                _effects.Play(effect, view.Regions.First(region => region.Id == effect.RegionId));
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
                Draw(painter, RoadShadow, 6, link.FromId, link.ToId);
                DrawDots(painter, link);
            }
        }

        private void DrawDots(Painter2D painter, LinkView link)
        {
            (Vector2 start, Vector2 middle, Vector2 end) = CurveOf(link.FromId, link.ToId);
            float length = (end - start).magnitude;
            painter.fillColor = Road;
            for (float distance = 0; distance <= length; distance += RoadGap)
            {
                painter.BeginPath();
                painter.Arc(PointOn(start, middle, end, distance / length), RoadDot, 0, 360);
                painter.Fill();
            }
        }

        private void DrawTrace(MeshGenerationContext context)
        {
            if (_route == null)
            {
                return;
            }

            Painter2D painter = context.painter2D;
            painter.lineCap = LineCap.Round;
            Color color = _route.NeedsConfirmation ? CostlyRoute : Route;
            foreach ((Color ink, float width) in new[] { (new Color(color.r, color.g, color.b, 0.35f), 13f), (color, 4f) })
            {
                string from = _view.Heroes.First(candidate => candidate.IsSelected).RegionId;
                foreach (string step in _route.Steps)
                {
                    Draw(painter, ink, width, from, step);
                    from = step;
                }
            }

            painter.fillColor = color;
            foreach (string step in _route.Steps)
            {
                painter.BeginPath();
                painter.Arc(PositionOf(step), 5, 0, 360);
                painter.Fill();
            }
        }

        private static Vector2 PointOn(Vector2 start, Vector2 middle, Vector2 end, float t)
        {
            return ((1 - t) * (1 - t) * start) + (2 * t * (1 - t) * middle) + (t * t * end);
        }

        private void Draw(Painter2D painter, Color color, float width, string fromId, string toId)
        {
            (Vector2 start, Vector2 middle, Vector2 end) = CurveOf(fromId, toId);
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.MoveTo(start);
            painter.QuadraticCurveTo(middle, end);
            painter.Stroke();
        }

        private (Vector2 Start, Vector2 Middle, Vector2 End) CurveOf(string fromId, string toId)
        {
            Vector2 from = PositionOf(fromId);
            Vector2 to = PositionOf(toId);
            Vector2 direction = (to - from).normalized;
            Vector2 start = from + direction * RadiusOf(fromId);
            Vector2 end = to - direction * RadiusOf(toId);
            return (start, (start + end) / 2 + BendOf(fromId, toId, end - start), end);
        }

        private void AnimateMarches()
        {
            if (_view.Marches.Count == 0)
            {
                return;
            }

            _marchPhase = (_marchPhase + 1.2f) % MarchGap;
            _marches.MarkDirtyRepaint();
        }

        private void DrawMarches(MeshGenerationContext context)
        {
            foreach (MarchView march in _view.Marches)
            {
                string from = march.FromId;
                bool isWatched = _described?.Id == march.FromId;
                for (int index = 0; index < march.Steps.Count; index++)
                {
                    bool isTonight = index < march.StepsTonight;
                    DrawMarch(context.painter2D, isTonight || isWatched ? MarchTonight : MarchLater, isTonight ? 6 : 4.5f, from, march.Steps[index]);
                    from = march.Steps[index];
                }
            }
        }

        private void DrawMarch(Painter2D painter, Color color, float size, string fromId, string toId)
        {
            (Vector2 start, Vector2 middle, Vector2 end) = CurveOf(fromId, toId);
            float length = (end - start).magnitude;
            painter.strokeColor = color;
            painter.lineWidth = size / 2;
            painter.lineCap = LineCap.Round;
            painter.lineJoin = LineJoin.Round;
            for (float distance = _marchPhase; distance < length; distance += MarchGap)
            {
                float t = distance / length;
                Vector2 point = PointOn(start, middle, end, t);
                Vector2 heading = (((1 - t) * (middle - start)) + (t * (end - middle))).normalized * size;
                Vector2 side = new Vector2(-heading.y, heading.x);
                painter.BeginPath();
                painter.MoveTo(point - heading + side);
                painter.LineTo(point);
                painter.LineTo(point - heading - side);
                painter.Stroke();
            }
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
            spot.EnableInClassList("a-portee", region.Move != null && region.Move.Arrives);
            WatchPointer(spot, region);
            if (!region.IsPlace && !region.HasFog && region.Heroes.Count == 0)
            {
                spot.Add(CreateLantern(region));
            }

            VisualElement anchor = Build.Box("ancre", CreateGlow(region), spot);
            anchor.pickingMode = PickingMode.Ignore;
            anchor.style.left = Length.Percent(region.X);
            anchor.style.top = Length.Percent(region.Y);
            if (region.IsPlace && !region.HasFog)
            {
                Label caption = Build.Text(region.Name, "nom-lieu");
                caption.EnableInClassList("nom-citadelle", region.Id == "citadelle");
                caption.pickingMode = PickingMode.Ignore;
                anchor.Add(caption);
            }

            anchor.Add(CreateTokens(region));
            if (region.IsObjective)
            {
                VisualElement mark = Build.Box("repere");
                mark.EnableInClassList("repere-decale", region.Heroes.Count + region.Creatures.Count + region.Companions.Count > 0);
                mark.pickingMode = PickingMode.Ignore;
                anchor.Add(mark);
            }

            anchor.Add(CreateSites(region, anchor));
            return anchor;
        }

        private static VisualElement CreateGlow(RegionView region)
        {
            VisualElement glow = Build.Box("lueur");
            glow.EnableInClassList("lueur-lieu", region.IsPlace);
            bool isReached = region.Move != null && region.Move.Arrives;
            glow.EnableInClassList("lueur-visible", isReached);
            glow.EnableInClassList("lueur-chere", isReached && region.Move.NeedsConfirmation);
            glow.EnableInClassList("lueur-objectif", region.IsObjective);
            glow.pickingMode = PickingMode.Ignore;
            return glow;
        }

        private static VisualElement CreateLantern(RegionView region)
        {
            VisualElement lantern = Build.Box("lanterne");
            bool isReached = region.Move != null && region.Move.Arrives;
            lantern.EnableInClassList("lanterne-allumee", isReached && !region.Move.NeedsConfirmation);
            lantern.EnableInClassList("lanterne-chere", isReached && region.Move.NeedsConfirmation);
            lantern.pickingMode = PickingMode.Ignore;
            if (region.EntryCost > 1)
            {
                lantern.Add(Build.Box("fissure"));
            }

            return lantern;
        }

        private static VisualElement CreatePips(MoveView move)
        {
            VisualElement pips = Build.Box("pastilles");
            for (int count = 0; count < move.Cycles + move.Overtime; count++)
            {
                VisualElement pip = Build.Box("pastille");
                pip.EnableInClassList("pastille-chere", count >= move.Cycles);
                pips.Add(pip);
            }

            return pips;
        }

        private VisualElement CreateSites(RegionView region, VisualElement anchor)
        {
            VisualElement sites = Build.Box("sites");
            sites.EnableInClassList("sites-lieu", region.IsPlace);
            sites.pickingMode = PickingMode.Ignore;
            foreach (SiteView site in region.Sites)
            {
                if (site.Kind.StartsWith("breche"))
                {
                    anchor.Insert(0, CreateWhirl(site));
                }

                if (site.Kind.StartsWith("bouclier"))
                {
                    anchor.Add(CreateShields(region, site));
                    continue;
                }

                if (site.Kind.StartsWith("puits"))
                {
                    anchor.Add(CreateWell(region, site));
                    continue;
                }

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

        private static VisualElement CreateWhirl(SiteView site)
        {
            VisualElement whirl = Build.Box("tourbillon", Build.Box("tourbillon-bras"), Build.Box("tourbillon-bras"));
            whirl.AddToClassList("tourbillon-" + site.Kind);
            whirl[1].style.rotate = new Rotate(180);
            whirl.pickingMode = PickingMode.Ignore;
            whirl.Children().ToList().ForEach(arm => arm.pickingMode = PickingMode.Ignore);
            whirl.schedule.Execute(() => whirl.style.rotate = new Rotate(-Time.realtimeSinceStartup * BreachSpeed % 360)).Every(BreachFrame);
            return whirl;
        }

        private VisualElement CreateShields(RegionView region, SiteView site)
        {
            Label shields = Build.Text(site.Name, "bouclier");
            shields.AddToClassList("site-" + site.Kind);
            WatchPointer(shields, region);
            return shields;
        }

        private VisualElement CreateWell(RegionView region, SiteView site)
        {
            bool isActive = site.CommandId != null;
            VisualElement well = isActive ? new Button(() => _screen.Press(site.CommandId)) { name = site.CommandId } : Build.Box("puits-decor");
            well.AddToClassList("puits-dessin");
            well.AddToClassList("site-" + site.Kind);
            well.EnableInClassList("jeton-actif", isActive);
            Label caption = Build.Text(isActive ? site.Action : site.Name, "puits-legende");
            caption.EnableInClassList("etiquette-action", isActive);
            caption.pickingMode = PickingMode.Ignore;
            well.Add(caption);
            WatchPointer(well, region);
            return well;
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
                _slide.Follow(pawn, hero.Key, PositionOf(region.Id));
                tokens.Add(pawn);
            }

            foreach (TokenView creature in region.Creatures)
            {
                VisualElement pawn = CreateToken(creature, region, "Attaquer");
                pawn.AddToClassList("creature");
                pawn.AddToClassList("creature-" + creature.Id);
                _slide.Follow(pawn, creature.Key, PositionOf(region.Id));
                tokens.Add(pawn);
            }

            foreach (TokenView companion in region.Companions)
            {
                VisualElement pawn = CreateToken(companion, region, "Emmener");
                pawn.AddToClassList("compagnon");
                pawn.AddToClassList("compagnon-" + companion.Id);
                _slide.Follow(pawn, companion.Key, PositionOf(region.Id));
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
            _trace.MarkDirtyRepaint();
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
                _card.Add(CreatePips(region.Move));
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
