using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Omnimon Incursion
namespace DCGO.CardEffects.P
{
    public class P_255 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Main
            if (timing == EffectTiming.OptionSkill)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("May play 1 [Omnimon]/[Royal Knight] text card with play cost 6 or less from hand for free, then place this card in the battle area", CanUseCondition, card);
                activateClass.SetUpActivateClass(null, ActivateCoroutine, -1, false, EffectDescription());
                activateClass.SetIsOptionEffect(true);
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[Main] You may play 1 card with [Omnimon] or [Royal Knight] in its text and a play cost of 6 or less from your hand without paying the cost. Then, place this card in the battle area.";

                bool CanUseCondition(Hashtable hashtable)
                    => CardEffectCommons.CanTriggerOptionMainEffect(hashtable, card);

                bool CanSelectCardCondition(CardSource cardSource)
                    => (cardSource.HasText("Omnimon") || cardSource.HasText("Royal Knight"))
                        && cardSource.HasPlayCost
                        && cardSource.GetCostItself <= 6
                        && CardEffectCommons.CanPlayAsNewPermanent(cardSource, false, activateClass);

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    if (CardEffectCommons.HasMatchConditionOwnersHand(card, CanSelectCardCondition))
                    {
                        yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                            canTargetCondition: CanSelectCardCondition,
                            root: SelectCardEffect.Root.Hand,
                            cardEffect: activateClass,
                            payCost: false));
                    }

                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlaceDelayOptionCards(card: card, cardEffect: activateClass));
                }
            }
            #endregion

            #region Opponent's Turn - Delay
            if (timing == EffectTiming.WhenRemoveField)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("<Delay> May play 1 [Omnimon] from hand or under your [King Drasil_7D6]s for free", CanUseCondition, card);
                activateClass.SetUpActivateClass(null, ActivateCoroutine, -1, true, EffectDescription());
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[Opponent's Turn] When any of your [Royal Knight] trait Digimon would leave the battle area other than by your effects, <Delay>\n・You may play 1 [Omnimon] from your hand or under your [King Drasil_7D6]s on the field without paying the cost.";

                bool RoyalKnightDigimonCondition(Permanent permanent)
                    => CardEffectCommons.IsPermanentExistsOnOwnerBattleAreaDigimon(permanent, card)
                        && permanent.TopCard.HasRoyalKnightTraits;

                // [King Drasil_7D6] is a Digi-Egg, so "on the field" includes the breeding area.
                bool KingDrasilCondition(Permanent permanent)
                    => CardEffectCommons.IsPermanentExistsOnField(permanent)
                        && permanent.TopCard.Owner == card.Owner
                        && permanent.TopCard.EqualsCardName("King Drasil_7D6");

                bool OmnimonCondition(CardSource cardSource, SelectCardEffect.Root root)
                    => cardSource.EqualsCardName("Omnimon")
                        && CardEffectCommons.CanPlayAsNewPermanent(cardSource, false, activateClass, root);

                bool CanUseCondition(Hashtable hashtable)
                    => CardEffectCommons.CanDeclareOptionDelayEffect(card)
                        && CardEffectCommons.IsOpponentTurn(card)
                        && CardEffectCommons.CanTriggerWhenPermanentRemoveField(hashtable, RoyalKnightDigimonCondition)
                        && !CardEffectCommons.IsByEffect(hashtable, cardEffect => CardEffectCommons.IsOwnerEffect(cardEffect, card));

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.DeletePeremanentAndProcessAccordingToResult(
                        targetPermanents: new List<Permanent>() { card.PermanentOfThisCard() },
                        activateClass: activateClass,
                        successProcess: _ => DelayPaid(),
                        failureProcess: null));

                    IEnumerator DelayPaid()
                    {
                        List<Permanent> kingDrasils = card.Owner.GetFieldPermanents().Filter(KingDrasilCondition);

                        bool canPlayFromHand = CardEffectCommons.HasMatchConditionOwnersHand(card, cardSource => OmnimonCondition(cardSource, SelectCardEffect.Root.Hand));
                        bool canPlayFromSources = kingDrasils.Any(permanent => permanent.DigivolutionCards.Any(cardSource => OmnimonCondition(cardSource, SelectCardEffect.Root.DigivolutionCards)));

                        if (!canPlayFromHand && !canPlayFromSources) yield break;

                        bool fromHand = canPlayFromHand;

                        if (canPlayFromHand && canPlayFromSources)
                        {
                            List<SelectionElement<int>> selectionElements = new List<SelectionElement<int>>()
                            {
                                new(message: "From hand", value: 1, spriteIndex: 0),
                                new(message: "From under [King Drasil_7D6]", value: 2, spriteIndex: 0),
                                new(message: "Don't play", value: 0, spriteIndex: 1),
                            };

                            GManager.instance.userSelectionManager.SetIntSelection(
                                selectionElements: selectionElements,
                                selectPlayer: card.Owner,
                                selectPlayerMessage: "From where will you play [Omnimon]?",
                                notSelectPlayerMessage: "The opponent is choosing from where to play [Omnimon].");

                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.userSelectionManager.WaitForEndSelect());

                            int answer = GManager.instance.userSelectionManager.SelectedIntValue;

                            if (answer == 0) yield break;

                            fromHand = answer == 1;
                        }

                        if (fromHand)
                        {
                            yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                                canTargetCondition: cardSource => OmnimonCondition(cardSource, SelectCardEffect.Root.Hand),
                                root: SelectCardEffect.Root.Hand,
                                cardEffect: activateClass,
                                payCost: false));

                            yield break;
                        }

                        bool KingDrasilWithOmnimonCondition(Permanent permanent)
                            => KingDrasilCondition(permanent)
                                && permanent.DigivolutionCards.Any(cardSource => OmnimonCondition(cardSource, SelectCardEffect.Root.DigivolutionCards));

                        List<Permanent> drasilsWithOmnimon = kingDrasils.Where(KingDrasilWithOmnimonCondition).ToList();

                        Permanent selectedDrasil = null;

                        if (drasilsWithOmnimon.Count == 1)
                        {
                            selectedDrasil = drasilsWithOmnimon[0];
                        }
                        else if (drasilsWithOmnimon.Count >= 2)
                        {
                            SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                            selectPermanentEffect.SetUp(
                                selectPlayer: card.Owner,
                                canTargetCondition: KingDrasilWithOmnimonCondition,
                                canTargetCondition_ByPreSelecetedList: null,
                                canEndSelectCondition: null,
                                maxCount: 1,
                                canNoSelect: true,
                                canEndNotMax: false,
                                selectPermanentCoroutine: SelectPermanentCoroutine,
                                afterSelectPermanentCoroutine: null,
                                mode: SelectPermanentEffect.Mode.Custom,
                                cardEffect: activateClass);

                            selectPermanentEffect.SetUpCustomMessage("Select 1 [King Drasil_7D6] to play [Omnimon] from.", "The opponent is selecting 1 [King Drasil_7D6] to play [Omnimon] from.");

                            yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());

                            IEnumerator SelectPermanentCoroutine(Permanent permanent)
                            {
                                selectedDrasil = permanent;
                                yield return null;
                            }
                        }

                        if (selectedDrasil == null || !KingDrasilWithOmnimonCondition(selectedDrasil)) yield break;

                        List<CardSource> sourceCandidates = selectedDrasil.DigivolutionCards
                            .Where(cardSource => OmnimonCondition(cardSource, SelectCardEffect.Root.DigivolutionCards))
                            .ToList();

                        CardSource selectedCard = null;

                        SelectCardEffect selectCardEffect = GManager.instance.GetComponent<SelectCardEffect>();

                        selectCardEffect.SetUp(
                            canTargetCondition: cardSource => sourceCandidates.Contains(cardSource),
                            canTargetCondition_ByPreSelecetedList: null,
                            canEndSelectCondition: null,
                            canNoSelect: () => true,
                            selectCardCoroutine: SelectCardCoroutine,
                            afterSelectCardCoroutine: null,
                            message: "Select 1 [Omnimon] to play.",
                            maxCount: 1,
                            canEndNotMax: false,
                            isShowOpponent: true,
                            mode: SelectCardEffect.Mode.Custom,
                            root: SelectCardEffect.Root.Custom,
                            customRootCardList: sourceCandidates,
                            canLookReverseCard: true,
                            selectPlayer: card.Owner,
                            cardEffect: activateClass);

                        selectCardEffect.SetUpCustomMessage("Select 1 [Omnimon] to play.", "The opponent is selecting 1 [Omnimon] to play.");
                        selectCardEffect.SetUpCustomMessage_ShowCard("Played Card");

                        yield return ContinuousController.instance.StartCoroutine(selectCardEffect.Activate());

                        IEnumerator SelectCardCoroutine(CardSource cardSource)
                        {
                            selectedCard = cardSource;
                            yield return null;
                        }

                        if (selectedCard == null) yield break;

                        yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayPermanentCards(
                            cardSources: new List<CardSource>() { selectedCard },
                            activateClass: activateClass,
                            payCost: false,
                            isTapped: false,
                            root: SelectCardEffect.Root.DigivolutionCards,
                            activateETB: true));
                    }
                }
            }
            #endregion

            #region Security
            if (timing == EffectTiming.SecuritySkill)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("1 of your opponent's Digimon can't attack, then add this card or 1 [Omnimon] from trash to the hand", CanUseCondition, card);
                activateClass.SetUpActivateClass(null, ActivateCoroutine, -1, false, EffectDescription());
                activateClass.SetIsSecurityEffect(true);
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[Security] 1 of your opponent's Digimon can't attack for the turn. Then, add this card or 1 [Omnimon] from your trash to the hand.";

                bool CanUseCondition(Hashtable hashtable)
                    => CardEffectCommons.CanTriggerSecurityEffect(hashtable, card);

                bool OpponentDigimonCondition(Permanent permanent)
                    => CardEffectCommons.IsPermanentExistsOnOpponentBattleAreaDigimon(permanent, card);

                bool OmnimonInTrashCondition(CardSource cardSource)
                    => cardSource.EqualsCardName("Omnimon");

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    if (CardEffectCommons.HasMatchConditionPermanent(OpponentDigimonCondition))
                    {
                        SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                        selectPermanentEffect.SetUp(
                            selectPlayer: card.Owner,
                            canTargetCondition: OpponentDigimonCondition,
                            canTargetCondition_ByPreSelecetedList: null,
                            canEndSelectCondition: null,
                            maxCount: 1,
                            canNoSelect: false,
                            canEndNotMax: false,
                            selectPermanentCoroutine: SelectPermanentCoroutine,
                            afterSelectPermanentCoroutine: null,
                            mode: SelectPermanentEffect.Mode.Custom,
                            cardEffect: activateClass);

                        selectPermanentEffect.SetUpCustomMessage("Select 1 Digimon that can't attack.", "The opponent is selecting 1 Digimon that can't attack.");

                        yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());

                        IEnumerator SelectPermanentCoroutine(Permanent permanent)
                        {
                            yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.GainCanNotAttack(
                                targetPermanent: permanent, defenderCondition: null, effectDuration: EffectDuration.UntilEachTurnEnd, activateClass: activateClass, effectName: "Can't Attack"));
                        }
                    }

                    bool addOmnimon = false;

                    if (CardEffectCommons.HasMatchConditionOwnersCardInTrash(card, OmnimonInTrashCondition))
                    {
                        List<SelectionElement<bool>> selectionElements = new List<SelectionElement<bool>>()
                        {
                            new SelectionElement<bool>(message: "Add this card", value: false, spriteIndex: 0),
                            new SelectionElement<bool>(message: "Add 1 [Omnimon] from trash", value: true, spriteIndex: 0),
                        };

                        GManager.instance.userSelectionManager.SetBoolSelection(
                            selectionElements: selectionElements,
                            selectPlayer: card.Owner,
                            selectPlayerMessage: "Which card will you add to the hand?",
                            notSelectPlayerMessage: "The opponent is choosing which card to add to the hand.");

                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.userSelectionManager.WaitForEndSelect());

                        addOmnimon = GManager.instance.userSelectionManager.SelectedBoolValue;
                    }

                    if (!addOmnimon)
                    {
                        yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.AddThisCardToHand(card, activateClass));
                        yield break;
                    }

                    SelectCardEffect selectCardEffect = GManager.instance.GetComponent<SelectCardEffect>();

                    selectCardEffect.SetUp(
                        canTargetCondition: OmnimonInTrashCondition,
                        canTargetCondition_ByPreSelecetedList: null,
                        canEndSelectCondition: null,
                        canNoSelect: () => false,
                        selectCardCoroutine: null,
                        afterSelectCardCoroutine: null,
                        message: "Select 1 [Omnimon] to add to the hand.",
                        maxCount: 1,
                        canEndNotMax: false,
                        isShowOpponent: true,
                        mode: SelectCardEffect.Mode.AddHand,
                        root: SelectCardEffect.Root.Trash,
                        customRootCardList: null,
                        canLookReverseCard: true,
                        selectPlayer: card.Owner,
                        cardEffect: activateClass);

                    yield return ContinuousController.instance.StartCoroutine(selectCardEffect.Activate());
                }
            }
            #endregion

            return cardEffects;
        }
    }
}
