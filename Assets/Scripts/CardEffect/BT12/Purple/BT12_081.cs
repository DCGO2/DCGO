using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Astamon
namespace DCGO.CardEffects.BT12
{
    public class BT12_081 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Alternate Digivolution Condition
            if (timing == EffectTiming.None)
            {
                bool PermanentCondition(Permanent targetPermanent)
                {
                    return targetPermanent.TopCard.EqualsCardName("Psychemon");
                }

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(permanentCondition: PermanentCondition, digivolutionCost: 5, ignoreDigivolutionRequirement: false, card: card, condition: null));
            }

            if (timing == EffectTiming.None)
            {
                bool PermanentCondition(Permanent targetPermanent)
                {
                    return targetPermanent.TopCard.HasSaveText
                        && (targetPermanent.TopCard.CardColors.Contains(CardColor.Yellow)
                            || targetPermanent.TopCard.CardColors.Contains(CardColor.Green)
                            || targetPermanent.TopCard.CardColors.Contains(CardColor.Purple));
                }

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(permanentCondition: PermanentCondition, digivolutionCost: 3, ignoreDigivolutionRequirement: false, card: card, condition: null, level: 4));
            }
            #endregion

            #region When Digivolving
            if (timing == EffectTiming.OnEnterFieldAnyone)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("Play 1 lvl 4 or lower from tamer sources or if this has 4+ sources, it may digivolve to [Quartzmon] from hand/under tamer for 3 less instead", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, -1, false, EffectDescription());
                cardEffects.Add(activateClass);

                string EffectDescription()
                {
                    return "[When Digivolving] You may play 1 level 4 or lower Digimon card with <Save> from under one of your Tamers without paying its cost. If there are 4 or more digivolution cards under this Digimon, it can be digivolved into a [Quartzmon] in your hand or under one of your Tamers with the digivolution cost reduced by 3 instead.";
                }

                bool CanSelectTamerCondition(Permanent permanent)
                {
                    return CardEffectCommons.IsPermanentExistsOnOwnerBattleAreaTamer(permanent, card)
                        && permanent.DigivolutionCards.Count(CanSelectCardCondition) >= 1;
                }

                bool CanSelectCardCondition(CardSource cardSource)
                {
                    return cardSource.IsDigimon
                        && cardSource.HasLevel
                        && cardSource.Level <= 4
                        && cardSource.HasSaveText
                        && CardEffectCommons.CanPlayAsNewPermanent(cardSource, false, activateClass);
                }

                bool CanSelectQuartzmonTamerCondition(Permanent permanent)
                {
                    return CardEffectCommons.IsPermanentExistsOnOwnerBattleAreaTamer(permanent, card)
                        && permanent.DigivolutionCards.Some(CanSelectQuartzmonCardCondition);
                }

                bool CanSelectQuartzmonCardCondition(CardSource cardSource)
                {
                    return cardSource.EqualsCardName("Quartzmon")
                        && cardSource.CanPlayCardTargetFrame(
                            card.PermanentOfThisCard().PermanentFrame,
                            PayCost: true,
                            cardEffect: activateClass);
                }

                bool CanUseCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                        && CardEffectCommons.CanTriggerWhenDigivolving(hashtable, card);
                }

                bool CanActivateCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass)
                        && card.Owner.GetBattleAreaPermanents().Some(CanSelectTamerCondition)
                            || (card.PermanentOfThisCard().DigivolutionCards.Count >= 4
                            && (card.Owner.GetBattleAreaPermanents().Some(CanSelectQuartzmonTamerCondition)
                                || card.Owner.HandCards.Some(CanSelectQuartzmonCardCondition)));
                }

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    bool canPlay = card.Owner.GetBattleAreaPermanents().Some(CanSelectTamerCondition);
                    bool canEvo = card.PermanentOfThisCard().DigivolutionCards.Count >= 4;

                    if (canPlay && canEvo)
                    {
                        List<SelectionElement<int>> selectionElements = new List<SelectionElement<int>>()
                        {
                            new SelectionElement<int>(message: $"Play From Sources", value : 0, spriteIndex: 0),
                            new SelectionElement<int>(message: $"Digivolve to [Quartzmon]", value : 1, spriteIndex: 0),
                            new SelectionElement<int>(message: $"Don't activate", value : 2, spriteIndex: 1),
                        };

                        string selectPlayerMessage = "Which effect would you like to do?";
                        string notSelectPlayerMessage = "The opponent is choosing effect to do.";

                        GManager.instance.userSelectionManager.SetIntSelection(selectionElements: selectionElements, selectPlayer: card.Owner, selectPlayerMessage: selectPlayerMessage, notSelectPlayerMessage: notSelectPlayerMessage);
                    }
                    else
                    {
                        GManager.instance.userSelectionManager.SetInt(canPlay ? 0 : 1);
                    }

                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.userSelectionManager.WaitForEndSelect());

                    int selection = GManager.instance.userSelectionManager.SelectedIntValue;

                    if (selection == 2) yield break;

                    if (selection == 0)
                    {
                        SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                        selectPermanentEffect.SetUp(
                            selectPlayer: card.Owner,
                            canTargetCondition: CanSelectTamerCondition,
                            canTargetCondition_ByPreSelecetedList: null,
                            canEndSelectCondition: null,
                            maxCount: 1,
                            canNoSelect: true,
                            canEndNotMax: false,
                            selectPermanentCoroutine: SelectPermanentCoroutine,
                            afterSelectPermanentCoroutine: null,
                            mode: SelectPermanentEffect.Mode.Custom,
                            cardEffect: activateClass);

                        selectPermanentEffect.SetUpCustomMessage("Select 1 Tamer which has digivolution cards.", "The opponent is selecting 1 Tamer which has digivolution cards.");

                        yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());

                        IEnumerator SelectPermanentCoroutine(Permanent permanent)
                        {
                            yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                                canTargetCondition: CanSelectCardCondition,
                                root: SelectCardEffect.Root.DigivolutionCards,
                                cardEffect: activateClass,
                                payCost: false,
                                targetPermanent: permanent
                            ));
                        }
                    }
                    else
                    { 
                        bool canSelectHand = card.Owner.HandCards.Some(CanSelectQuartzmonCardCondition);
                        bool canSelectTamer = card.Owner.GetBattleAreaPermanents().Some(CanSelectQuartzmonTamerCondition);

                        if (!canSelectHand && !canSelectTamer) yield break;

                        int selection2;

                        if (canSelectHand && canSelectTamer)
                        {
                            List<SelectionElement<int>> selectionElements = new List<SelectionElement<int>>()
                            {
                                new(message: "From hand", value: 1, spriteIndex: 0),
                                new(message: "From under Tamer", value: 2, spriteIndex: 0),
                                new(message: "Don't digivolve", value: 3, spriteIndex: 1),
                            };

                            string selectPlayerMessage = "From which area do you select 1 [Quartzmon]?";
                            string notSelectPlayerMessage = "The opponent is selecting from which area to select 1 [Quartzmon].";

                            GManager.instance.userSelectionManager.SetIntSelection(selectionElements: selectionElements, selectPlayer: card.Owner, selectPlayerMessage: selectPlayerMessage, notSelectPlayerMessage: notSelectPlayerMessage);

                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.userSelectionManager.WaitForEndSelect());

                            selection2 = GManager.instance.userSelectionManager.SelectedIntValue;
                        }
                        else selection2 = canSelectHand ? 1 : 2;

                        if (selection2 == 3) yield break;

                        if (selection2 == 1)
                        {
                            yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.DigivolveIntoHandOrTrashCard(
                                targetPermanent: card.PermanentOfThisCard(),
                                cardCondition: CanSelectQuartzmonCardCondition,
                                payCost: true,
                                reduceCostTuple: (reduceCost: 3, reduceCostCardCondition: null),
                                fixedCostTuple: null,
                                ignoreDigivolutionRequirementFixedCost: -1,
                                isHand: true,
                                activateClass: activateClass,
                                successProcess: null
                            ));
                        }
                        else
                        {
                            Permanent selectedPermanent = null;

                            SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                            selectPermanentEffect.SetUp(
                                selectPlayer: card.Owner,
                                canTargetCondition: CanSelectQuartzmonTamerCondition,
                                canTargetCondition_ByPreSelecetedList: null,
                                canEndSelectCondition: null,
                                maxCount: 1,
                                canNoSelect: true,
                                canEndNotMax: false,
                                selectPermanentCoroutine: SelectPermanentCoroutine,
                                afterSelectPermanentCoroutine: null,
                                mode: SelectPermanentEffect.Mode.Custom,
                                cardEffect: activateClass);

                            selectPermanentEffect.SetUpCustomMessage("Select 1 Tamer.", "The opponent is selecting 1 Tamer.");

                            yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());

                            IEnumerator SelectPermanentCoroutine(Permanent permanent)
                            {
                                selectedPermanent = permanent;

                                yield return null;
                            }

                            if (selectedPermanent != null)
                            {
                                CardSource selectedCard = null;

                                SelectCardEffect selectCardEffect = GManager.instance.GetComponent<SelectCardEffect>();

                                selectCardEffect.SetUp(
                                    canTargetCondition: CanSelectQuartzmonCardCondition,
                                    canTargetCondition_ByPreSelecetedList: null,
                                    canEndSelectCondition: null,
                                    canNoSelect: () => false,
                                    selectCardCoroutine: SelectCardCoroutine,
                                    afterSelectCardCoroutine: null,
                                    message: "Select 1 [Quartzmon] to digivolve from digivolution cards.",
                                    maxCount: 1,
                                    canEndNotMax: false,
                                    isShowOpponent: true,
                                    mode: SelectCardEffect.Mode.Custom,
                                    root: SelectCardEffect.Root.DigivolutionCards,
                                    customRootCardList: selectedPermanent.DigivolutionCards,
                                    canLookReverseCard: true,
                                    selectPlayer: card.Owner,
                                    cardEffect: activateClass);

                                selectCardEffect.SetUpCustomMessage(
                                    "Select 1 [Quartzmon] to digivolve from digivolution cards.",
                                    "The opponent is selecting 1 [Quartzmon] to digivolve from digivolution cards.");

                                selectCardEffect.SetUpCustomMessage_ShowCard("Played Card");

                                yield return StartCoroutine(selectCardEffect.Activate());

                                IEnumerator SelectCardCoroutine(CardSource cardSource)
                                {
                                    selectedCard = cardSource;
                                    cardSource.willBeRemoveSources = true;

                                    yield return null;
                                }

                                PlayCardClass playCardClass = new PlayCardClass(
                                    cardSources: new List<CardSource>() { selectedCard },
                                    hashtable: CardEffectCommons.CardEffectHashtable(activateClass),
                                    payCost: true,
                                    targetPermanent: card.PermanentOfThisCard(),
                                    isTapped: false,
                                    root: SelectCardEffect.Root.DigivolutionCards,
                                    activateETB: true);

                                playCardClass.SetReducedCost(3);

                                yield return ContinuousController.instance.StartCoroutine(playCardClass.PlayCard());
                            }
                        }
                    }
                }
            }
            #endregion

            #region Inherited
            if (timing == EffectTiming.OnAllyAttack)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("<Draw 1>", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, 1, false, EffectDescription());
                activateClass.SetIsInheritedEffect(true);
                activateClass.SetHashString("Draw1_BT12_081");
                cardEffects.Add(activateClass);

                string EffectDescription()
                {
                    return "[When Attacking] [Once Per Turn] If this Digimon has <Save> in its text, <Draw 1>. (Draw 1 card from your deck.)";
                }

                bool CanUseCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaDigimonTrigger(card, activateClass)
                        && CardEffectCommons.CanTriggerOnAttack(hashtable, card);
                }

                bool CanActivateCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaDigimonActivate(card, activateClass)
                        && card.PermanentOfThisCard().TopCard.HasSaveText;
                }

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    yield return ContinuousController.instance.StartCoroutine(new DrawClass(card.Owner, 1, activateClass).Draw());
                }
            }
            #endregion

            return cardEffects;
        }
    }
}