using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Tsukasa Kagura
namespace DCGO.CardEffects.EX14
{
    public class EX14_071 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Reduce Play Cost
            if (timing == EffectTiming.None)
            {
                bool Condition()
                {
                    return card.Owner.GetFieldPermanents().Any(PermanentCondition);
                }

                bool PermanentCondition(Permanent permanent)
                {
                    return permanent.TopCard.HasText("Lucemon")
                        && permanent.IsDigimon;
                }

                cardEffects.Add(CardEffectFactory.MandatorySelfPlayCostReduction(2, card, Condition));
            }
            #endregion

            #region Your Turn
            if (timing == EffectTiming.OnAllyAttack)
            {
                ActivateClass activateClass = new ();
                activateClass.SetUpICardEffect("By suspending this, 1 [Lucemon] in name may digivolve into 1 [Lucemon] in name from hand or trash for -2", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, -1, true, EffectDescription());
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[Your Turn] When one of your Digimon with [Lucemon] in its name attacks, by suspending this Tamer, 1 of your such Digimon may digivolve into such a Digimon card in the hand or trash with the cost reduced by 2.";

                bool CanUseCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                        && CardEffectCommons.IsOwnerTurn(card)
                        && CardEffectCommons.CanTriggerOnPermanentAttack(hashtable, PermanentCondition);
                }

                bool PermanentCondition(Permanent permanent)
                {
                    return CardEffectCommons.IsPermanentExistsOnOwnerBattleAreaDigimon(permanent, card)
                        && permanent.TopCard.ContainsCardName("Lucemon");
                }

                bool CanActivateCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass)
                        && CardEffectCommons.CanActivateSuspendCostEffect(card);
                }

                bool CardSelectCondition(CardSource cardSource)
                {
                    return cardSource.IsDigimon
                        && cardSource.ContainsCardName("Lucemon");
                }

                IEnumerator ActivateCoroutine(Hashtable hashtable)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.SuspendPeremanentAndProcessAccordingToResult(
                        new List<Permanent>() { card.PermanentOfThisCard() },
                        activateClass,
                        SuccessProcess,
                        null));

                    IEnumerator SuccessProcess(List<Permanent> suspendedPermaments)
                    {
                        bool selecting = true;

                        List<Permanent> permanents = card.Owner.GetBattleAreaDigimons()
                            .Filter(
                                permanent => permanent.TopCard.ContainsCardName("Lucemon") && card.Owner.TrashCards.Any(
                                    cardSource => CardSelectCondition(cardSource) && cardSource.CanEvolve(permanent, true)));

                        while (selecting)//Stops if they noselect a permanant, or do select a digimon card to digivolve into, allows them to change their mind while looking through trash
                        {
                            SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();
                            selectPermanentEffect.SetUp(
                                selectPlayer: card.Owner,
                                canTargetCondition: permanents.Contains,
                                canTargetCondition_ByPreSelecetedList: null,
                                canEndSelectCondition: null,
                                maxCount: 1,
                                canNoSelect: true,
                                canEndNotMax: false,
                                selectPermanentCoroutine: null,
                                afterSelectPermanentCoroutine: AfterSelectPermanentCoroutine,
                                mode: SelectPermanentEffect.Mode.Custom,
                                cardEffect: activateClass);

                            selectPermanentEffect.SetUpCustomMessage("Select 1 Digimon to digivolve", "The opponent is selecting 1 Digimon to digivolve");
                            yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());
                        }

                        IEnumerator AfterSelectPermanentCoroutine(List<Permanent> permanents)
                        {
                            if (permanents.Count == 1)
                            {
                                Permanent selectedPermanent = permanents[0];

                                bool CanDigivolveCondition(CardSource cardSource)
                                    => CardSelectCondition(cardSource)
                                        && cardSource.CanEvolve(selectedPermanent, true);

                                bool canSelectHand = CardEffectCommons.HasMatchConditionOwnersHand(card, CanDigivolveCondition);
                                bool canSelectTrash = CardEffectCommons.HasMatchConditionOwnersCardInTrash(card, CanDigivolveCondition);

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
                                    targetPermanent: selectedPermanent,
                                    cardCondition: CardSelectCondition,
                                    payCost: true,
                                    reduceCostTuple: (2, null),
                                    fixedCostTuple: null,
                                    ignoreDigivolutionRequirementFixedCost: -1,
                                    isHand: isHand,
                                    activateClass: activateClass,
                                    successProcess: SuccessfulDigivolve()));

                                IEnumerator SuccessfulDigivolve()
                                {
                                    selecting = false;

                                    yield return null;
                                }
                            }
                            else
                            {
                                selecting = false;
                            }
                        }
                    }
                }
            }
            #endregion

            #region Security 
            if (timing == EffectTiming.SecuritySkill)
            {
                cardEffects.Add(CardEffectFactory.PlaySelfTamerSecurityEffect(card));
            }
            #endregion

            return cardEffects;
        }
    }
}