using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Masaki Nitta
namespace DCGO.CardEffects.EX14
{
    public class EX14_073 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Start of Your Main Phase
            if (timing == EffectTiming.OnStartMainPhase)
            {
                cardEffects.Add(CardEffectFactory.Gain1MemoryTamerOpponentDigimonEffect(card));
            }
            #endregion

            #region Your Turn
            if (timing == EffectTiming.OnDiscardLibrary)
            {
                List<Permanent> canDigivolvePermanents = null;
                bool canDigivolveCreepymon = false;

                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("May digivolve a digimon into [Creepymon] Text/[Wrath] trait in trash or this card into [Creepymon]", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, 1, false, EffectDescription());
                activateClass.SetHashString("Your_Turn_EX14_073");
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[Your Turn] [Once Per Turn] When your opponent's deck is trashed from, 1 of your Digimon may digivolve into a [Creepymon] text or [Wrath] trait Digimon card in the trash with the cost reduced by 1. If their trash has 20 or more cards, instead this Tamer may digivolve into [Creepymon] in the trash for a digivolution cost of 4, ignoring digivolution requirements.";

                bool CanUseCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                        && CardEffectCommons.IsOwnerTurn(card)
                        && CardEffectCommons.CanTriggerWhenDiscardLibrary(hashtable, cardSource => cardSource.Owner == card.Owner.Enemy);
                }

                bool CanActivateCondition(Hashtable hashtable)
                {
                    if(CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass))
                    {
                        canDigivolvePermanents = card.Owner.GetBattleAreaDigimons().Filter(CanDigivolveDigimon);
                        canDigivolveCreepymon = card.Owner.Enemy.TrashCards.Count >= 20 && card.Owner.TrashCards.Any(cardSource => ValidCreepymon(cardSource) && !cardSource.CanNotEvolve(card.PermanentOfThisCard()));

                        return canDigivolvePermanents.Any() || canDigivolveCreepymon;
                    }
                    return false;
                }

                bool ValidDigivolutionTarget(CardSource cardSource)
                {
                    return cardSource.HasText("Creepymon")
                        || cardSource.EqualsTraits("Wrath");
                }

                bool ValidCreepymon(CardSource cardSource) => cardSource.EqualsCardName("Creepymon");

                bool CanDigivolveDigimon(Permanent permanent) => card.Owner.TrashCards.Any(cardSource => ValidDigivolutionTarget(cardSource) && cardSource.CanEvolve(permanent, true));

                IEnumerator ActivateCoroutine(Hashtable hashtable)
                {
                    bool used = false;
                    int selection = canDigivolveCreepymon ? 2 : 1;
                    if (canDigivolvePermanents.Any() && canDigivolveCreepymon)
                    {
                        List<SelectionElement<int>> selectionElements = new List<SelectionElement<int>>()
                        {
                            new(message: "Digivolve a digimon in play into a [Creepymon] text or [Wrath] trait in trash", value: 1, spriteIndex: 0),
                            new(message: "Digivolve this card into a [Creepymon] in trash", value: 2, spriteIndex: 0),
                            new(message: "Do not digivolve", value: 3, spriteIndex: 1)
                        };
                        GManager.instance.hideCannotSelectObject.SetUpHideCannotSelectObject(new List<FieldPermanentCard>(){card.PermanentOfThisCard().ShowingPermanentCard}, false);

                        GManager.instance.userSelectionManager.SetIntSelection(
                            selectionElements: selectionElements,
                            selectPlayer: card.Owner,
                            selectPlayerMessage: "Will you digivolve?",
                            notSelectPlayerMessage: "The opponent is choosing to digivolve.");

                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.userSelectionManager.WaitForEndSelect());

                        GManager.instance.hideCannotSelectObject.Close();

                        selection = GManager.instance.userSelectionManager.SelectedIntValue;
                    }

                    bool selecting = true;

                    IEnumerator SuccessProcess()
                    {
                        used = true;
                        selecting = false;

                        yield return null;
                    }

                    switch(selection)
                    {
                        case 1:
                            while (selecting)//Stops if they noselect a permanant, or do select a digimon card to digivolve into, allows them to change their mind while looking through trash
                            {
                                SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();
                                selectPermanentEffect.SetUp(
                                    selectPlayer: card.Owner,
                                    canTargetCondition: canDigivolvePermanents.Contains,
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
                                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.DigivolveIntoHandOrTrashCard(
                                        targetPermanent: permanents[0],
                                        cardCondition: ValidDigivolutionTarget,
                                        payCost: true,
                                        reduceCostTuple: (1, null),
                                        fixedCostTuple: null,
                                        ignoreDigivolutionRequirementFixedCost: -1,
                                        isHand: false,
                                        activateClass: activateClass,
                                        successProcess: SuccessProcess()));
                                }
                                else
                                {
                                    selecting = false;
                                }
                            }
                            break;
                        case 2:
                            yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.DigivolveIntoHandOrTrashCard(
                                targetPermanent: card.PermanentOfThisCard(),
                                cardCondition: ValidCreepymon,
                                payCost: true,
                                reduceCostTuple: null,
                                fixedCostTuple: null,
                                ignoreDigivolutionRequirementFixedCost: 4,
                                isHand: false,
                                activateClass: activateClass,
                                successProcess: SuccessProcess(),
                                ignoreRequirements: CardEffectCommons.IgnoreRequirement.All));
                            break;
                    }
                    if(!used) activateClass.RemoveUse();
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