using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Burpmon
namespace DCGO.CardEffects.EX14
{
    public class EX14_063 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            bool TerminalDigimonCardCondition(CardSource cardSource)
                => cardSource.IsDigimon
                    && cardSource.HasLevel
                    && cardSource.Level >= 3
                    && cardSource.EqualsTraits("TERMINAL");

            #region Alternate Digivolution Requirement - Lv.5 or lower w/[TERMINAL] trait
            if (timing == EffectTiming.None)
            {
                static bool PermanentCondition(Permanent targetPermanent)
                    => targetPermanent.TopCard.EqualsTraits("TERMINAL");

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(
                    permanentCondition: PermanentCondition, digivolutionCost: 2, ignoreDigivolutionRequirement: false, card: card, condition: null, maxLevel: 5));
            }
            #endregion

            #region All Turns - Can digivolve into Lv.3+ [TERMINAL] ignoring level
            if (timing == EffectTiming.None)
            {
                AddDigivolutionRequirementClass addDigivolutionRequirementClass = new AddDigivolutionRequirementClass();
                addDigivolutionRequirementClass.SetUpICardEffect("Can digivolve into a Lv.3 or higher [TERMINAL] Digimon card, ignoring level", CanUseCondition, card);
                addDigivolutionRequirementClass.SetUpAddDigivolutionRequirementClass(getEvoCost: GetEvoCost);
                cardEffects.Add(addDigivolutionRequirementClass);

                bool CanUseCondition(Hashtable hashtable)
                    => CardEffectCommons.IsExistOnBattleAreaDigimon(card)
                        && card.PermanentOfThisCard().TopCard == card;

                // The [TERMINAL] card's own digivolution costs apply, with the level part ignored.
                int GetEvoCost(Permanent permanent, CardSource cardSource, CardEffectCommons.IgnoreRequirement ignore, bool checkAvailability)
                {
                    if (permanent != card.PermanentOfThisCard() || !TerminalDigimonCardCondition(cardSource)) return -1;

                    bool ignoreColor = ignore.Equals(CardEffectCommons.IgnoreRequirement.Color) || ignore.Equals(CardEffectCommons.IgnoreRequirement.All);

                    List<int> costs = cardSource.BaseEvoCostsFromEntity
                        .Where(evoCost => ignoreColor || permanent.TopCard.CardColors.Contains(evoCost.CardColor))
                        .Select(evoCost => evoCost.MemoryCost)
                        .ToList();

                    return costs.Count > 0 ? costs.Min() : -1;
                }
            }
            #endregion

            #region End of All Turns - OPT
            if (timing == EffectTiming.OnEndTurn)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("By returning 10 trash cards to the deck bottom, may digivolve into a [TERMINAL] Digimon in hand or trash for free", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, 1, false, EffectDescription());
                activateClass.SetIsSkippable(true);
                activateClass.SetHashString("EX14_063_EOT");
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[End of All Turns] [Once Per Turn] By returning 10 cards from your trash to the bottom of the deck, this Digimon may digivolve into a [TERMINAL] trait Digimon card in the hand or trash without paying the cost.";

                bool DigivolveCardCondition(CardSource cardSource)
                    => cardSource.IsDigimon
                        && cardSource.EqualsTraits("TERMINAL");

                bool CanUseCondition(Hashtable hashtable)
                    => CardEffectCommons.IsExistOnBattleAreaDigimonTrigger(card, activateClass);

                bool CanActivateCondition(Hashtable hashtable)
                    => CardEffectCommons.IsExistOnBattleAreaDigimonActivate(card, activateClass)
                        && card.Owner.TrashCards.Count >= 10;

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    Permanent thisPermanent = card.PermanentOfThisCard();

                    #region Cost - return 10 cards from trash to the bottom of the deck
                    List<CardSource> selectedCards = new List<CardSource>();

                    SelectCardEffect selectCardEffect = GManager.instance.GetComponent<SelectCardEffect>();

                    selectCardEffect.SetUp(
                        canTargetCondition: _ => true,
                        canTargetCondition_ByPreSelecetedList: null,
                        canEndSelectCondition: null,
                        canNoSelect: () => true,
                        selectCardCoroutine: SelectCardCoroutine,
                        afterSelectCardCoroutine: null,
                        message: "Select 10 cards to return to the bottom of the deck.",
                        maxCount: 10,
                        canEndNotMax: false,
                        isShowOpponent: true,
                        mode: SelectCardEffect.Mode.Custom,
                        root: SelectCardEffect.Root.Trash,
                        customRootCardList: null,
                        canLookReverseCard: true,
                        selectPlayer: card.Owner,
                        cardEffect: activateClass);

                    selectCardEffect.SetUpCustomMessage("Select 10 cards to return to the bottom of the deck.", "The opponent is selecting 10 cards to return to the bottom of the deck.");

                    yield return ContinuousController.instance.StartCoroutine(selectCardEffect.Activate());

                    IEnumerator SelectCardCoroutine(CardSource cardSource)
                    {
                        selectedCards.Add(cardSource);
                        yield return null;
                    }

                    if (selectedCards.Count < 10)
                    {
                        activateClass.RemoveUse();
                        yield break;
                    }

                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddLibraryBottomCards(selectedCards, cardEffect: activateClass));
                    #endregion

                    #region May digivolve into a [TERMINAL] Digimon card in the hand or trash
                    if (thisPermanent == null || !CardEffectCommons.IsPermanentExistsOnBattleArea(thisPermanent)) yield break;

                    bool CanDigivolveFromHandCondition(CardSource cardSource)
                        => DigivolveCardCondition(cardSource)
                            && cardSource.CanPlayCardTargetFrame(thisPermanent.PermanentFrame, false, activateClass, SelectCardEffect.Root.Hand);

                    bool CanDigivolveFromTrashCondition(CardSource cardSource)
                        => DigivolveCardCondition(cardSource)
                            && cardSource.CanPlayCardTargetFrame(thisPermanent.PermanentFrame, false, activateClass, SelectCardEffect.Root.Trash);

                    bool canSelectHand = CardEffectCommons.HasMatchConditionOwnersHand(card, CanDigivolveFromHandCondition);
                    bool canSelectTrash = CardEffectCommons.HasMatchConditionOwnersCardInTrash(card, CanDigivolveFromTrashCondition);

                    if (!canSelectHand && !canSelectTrash) yield break;

                    bool isHand = canSelectHand;

                    if (canSelectHand && canSelectTrash)
                    {
                        List<SelectionElement<int>> selectionElements = new List<SelectionElement<int>>()
                        {
                            new(message: "From hand", value: 1, spriteIndex: 0),
                            new(message: "From trash", value: 2, spriteIndex: 0),
                            new(message: "Don't digivolve", value: 3, spriteIndex: 1),
                        };

                        GManager.instance.userSelectionManager.SetIntSelection(
                            selectionElements: selectionElements,
                            selectPlayer: card.Owner,
                            selectPlayerMessage: "From which area will you digivolve?",
                            notSelectPlayerMessage: "The opponent is choosing from which area to select a card.");

                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.userSelectionManager.WaitForEndSelect());

                        if (GManager.instance.userSelectionManager.SelectedIntValue == 3) yield break;

                        isHand = GManager.instance.userSelectionManager.SelectedIntValue == 1;
                    }

                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.DigivolveIntoHandOrTrashCard(
                        targetPermanent: thisPermanent,
                        cardCondition: DigivolveCardCondition,
                        payCost: false,
                        reduceCostTuple: null,
                        fixedCostTuple: null,
                        ignoreDigivolutionRequirementFixedCost: -1,
                        isHand: isHand,
                        activateClass: activateClass,
                        successProcess: null));
                    #endregion
                }
            }
            #endregion

            #region All Turns - Inherited - Can't digivolve into [Burpmon]
            if (timing == EffectTiming.None)
            {
                cardEffects.Add(CardEffectFactory.CanNotDigivolveStaticSelfEffect(
                    cardCondition: cardSource => cardSource.EqualsCardName("Burpmon"),
                    isInheritedEffect: true,
                    card: card,
                    condition: null,
                    effectName: "Can't digivolve into [Burpmon]"));
            }
            #endregion

            return cardEffects;
        }
    }
}
