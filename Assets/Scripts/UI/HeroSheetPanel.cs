using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// Les cartes des Veilleurs participants, posees dans les 4 cases
// dessinees a gauche sur l'illustration de fond (Assets/Art/Carte.png) :
// une carte illustree par heros engage dans la partie, cliquable pour
// le selectionner. L'illustration ne prevoit que 4 cases ; au-dela, les
// heros supplementaires n'ont pas de case et ne sont pas affiches.
internal class HeroSheetPanel
{
    private readonly GameUIToolkit ui;
    private readonly VisualElement heroesList;
    private readonly List<VisualElement> cards = new List<VisualElement>();

    public HeroSheetPanel(GameUIToolkit ui)
    {
        this.ui = ui;
        heroesList = ui.root.Q<VisualElement>("heroes-list");

        // Le conteneur couvre tout l'ecran par commodite de layout (cf.
        // .heroes-list) : lui seul doit laisser passer les clics vers la
        // carte en dessous, les cartes qu'il contient restent cliquables.
        if (heroesList != null) heroesList.pickingMode = PickingMode.Ignore;
    }

    // Repositionne les cartes deja construites sur leurs 4 cases : appele
    // au demarrage et a chaque redimensionnement (ui.mapScreenRect change).
    public void ApplyDimensions()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            VisualElement card = cards[i];
            card.style.left = ui.MapPercentXToPanel(ui.heroCardXPercent);
            card.style.width = ui.MapPercentWidthToPanel(ui.heroCardWidthPercent);
            card.style.top = ui.MapPercentYToPanel(ui.heroCardTopPercents[i]);
            card.style.height = ui.MapPercentHeightToPanel(ui.heroCardHeightPercent);
        }
    }

    // Une carte par heros participant (state.heroes), construite une seule
    // fois au demarrage : la liste des participants ne change pas en cours
    // de partie. Chaque carte est calee sur l'une des 4 cases fixes de
    // l'illustration, dans l'ordre (position posee par ApplyDimensions).
    public void Build()
    {
        heroesList.Clear();
        cards.Clear();

        int slots = ui.heroCardTopPercents.Length;
        for (int i = 0; i < ui.state.heroes.Count && i < slots; i++)
        {
            HeroState h = ui.state.heroes[i];
            HeroData data = ui.turns.GetHeroData(h.heroId);
            if (data == null) continue;

            var card = new VisualElement();
            card.AddToClassList("hero-card");
            card.style.backgroundImage = data.avatar != null
                ? new StyleBackground(data.avatar)
                : new StyleBackground(StyleKeyword.None);

            string heroId = h.heroId;
            card.RegisterCallback<ClickEvent>(_ => SelectHero(heroId));

            heroesList.Add(card);
            cards.Add(card);
        }

        ApplyDimensions();
    }

    // Surbrillance du Veilleur selectionne, estompage de ceux tombes.
    public void Refresh()
    {
        for (int i = 0; i < heroesList.childCount && i < ui.state.heroes.Count; i++)
        {
            HeroState h = ui.state.heroes[i];
            VisualElement card = heroesList[i];

            card.EnableInClassList("hero-card-selected", h.heroId == ui.selectedHeroId);
            card.EnableInClassList("hero-card-down", h.IsDown);
        }
    }

    private void SelectHero(string heroId)
    {
        HeroState h = ui.state.GetHero(heroId);
        if (h == null || h.IsDown) return;

        ui.selectedHeroId = heroId;
        ui.RefreshAll();
    }

    // Si le heros selectionne vient d'epuiser tous ses Cycles (deplacement,
    // combat...), inutile d'attendre un clic sur une autre carte : on avance
    // directement sur le prochain qui peut encore agir.
    public void AdvanceIfSpent()
    {
        HeroState h = ui.selectedHeroId != null ? ui.state.GetHero(ui.selectedHeroId) : null;
        if (h != null && !ui.turns.CanHeroAct(h))
            SelectNextActingHero();
    }

    // Passe au prochain Veilleur qui peut encore agir aujourd'hui (vivant,
    // n'a pas passe, a de quoi depenser). Si personne ne peut plus agir,
    // la selection ne change pas (la nuit va tomber via CheckNightFalls).
    private void SelectNextActingHero()
    {
        if (ui.state.heroes.Count == 0) return;

        int idx = ui.state.heroes.FindIndex(h => h.heroId == ui.selectedHeroId);
        if (idx < 0) idx = 0;

        for (int step = 1; step <= ui.state.heroes.Count; step++)
        {
            HeroState candidate = ui.state.heroes[(idx + step) % ui.state.heroes.Count];
            if (ui.turns.CanHeroAct(candidate))
            {
                ui.selectedHeroId = candidate.heroId;
                return;
            }
        }
    }
}
