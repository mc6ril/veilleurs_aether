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
        private readonly IGameScreen _screen;
        private readonly VisualElement _roads;
        private readonly VisualElement _regions = Build.Box("couche");
        private IReadOnlyList<LinkView> _links = Array.Empty<LinkView>();

        public MapPanel(IGameScreen screen)
        {
            _screen = screen;
            _roads = Build.Box("couche");
            _roads.generateVisualContent += DrawRoads;
            Root = Build.Box("carte", _roads, _regions);
        }

        public VisualElement Root { get; }

        public void Show(GameView view)
        {
            _links = view.Links;
            _roads.MarkDirtyRepaint();
            _regions.Clear();
            foreach (RegionView region in view.Regions)
            {
                _regions.Add(CreateRegion(region));
            }
        }

        private void DrawRoads(MeshGenerationContext context)
        {
            Rect area = _roads.contentRect;
            Painter2D painter = context.painter2D;
            painter.lineWidth = 3;
            painter.strokeColor = new Color(0.36f, 0.42f, 0.5f);
            foreach (LinkView link in _links)
            {
                painter.BeginPath();
                painter.MoveTo(new Vector2(area.width * link.FromX / 100f, area.height * link.FromY / 100f));
                painter.LineTo(new Vector2(area.width * link.ToX / 100f, area.height * link.ToY / 100f));
                painter.Stroke();
            }
        }

        private VisualElement CreateRegion(RegionView region)
        {
            Button spot = new Button(() => _screen.SelectRegion(region.Id)) { name = "region-" + region.Id };
            spot.AddToClassList("region");
            spot.EnableInClassList("lieu", region.IsPlace);
            spot.EnableInClassList("brouillard", region.HasFog);
            spot.EnableInClassList("choisie", region.IsSelected);
            spot.text = Symbol(region);

            VisualElement tokens = Build.Box("jetons");
            tokens.pickingMode = PickingMode.Ignore;
            foreach (TokenView hero in region.Heroes)
            {
                tokens.Add(Pawn("heros-" + hero.Id));
            }

            foreach (TokenView creature in region.Creatures)
            {
                VisualElement pawn = Pawn("creature-" + creature.Id);
                pawn.AddToClassList("creature");
                tokens.Add(pawn);
            }

            foreach (TokenView item in region.Items)
            {
                tokens.Add(Token(item));
            }

            Label caption = Build.Text(region.Name, "nom-region");
            caption.EnableInClassList("nom-lieu", region.IsPlace);
            VisualElement anchor = Build.Box("ancre", tokens, spot, caption);
            anchor.pickingMode = PickingMode.Ignore;
            anchor.style.left = Length.Percent(region.X);
            anchor.style.top = Length.Percent(region.Y);
            return anchor;
        }

        private static string Symbol(RegionView region)
        {
            if (region.HasFog)
            {
                return "?";
            }

            return region.EntryCost > 1 ? region.EntryCost.ToString() : string.Empty;
        }

        private static VisualElement Pawn(string className)
        {
            VisualElement pawn = Build.Box("pion");
            pawn.AddToClassList(className);
            pawn.pickingMode = PickingMode.Ignore;
            return pawn;
        }

        private static Label Token(TokenView token)
        {
            Label label = Build.Text(token.Initial, "jeton");
            label.AddToClassList("objet");
            label.tooltip = token.Name;
            label.pickingMode = PickingMode.Ignore;
            return label;
        }
    }
}
