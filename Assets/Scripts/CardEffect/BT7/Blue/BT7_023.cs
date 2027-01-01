using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Korikakumon
public class BT7_023 : CEntity_Effect
{
    public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
    {
        List<ICardEffect> cardEffects = new List<ICardEffect>();

        #region Alternate Digivolution Condition - Blue Tamer
        if (timing == EffectTiming.None)
        {
            bool Condition()
            {
                return card.Owner.HandCards.Contains(card);
            }

            bool PermanentCondition(Permanent targetPermanent)
            {
                return targetPermanent.IsTamer;
            }

            cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(
                permanentCondition: PermanentCondition,
                digivolutionCost: 2,
                ignoreDigivolutionRequirement: false,
                card: card,
                condition: Condition,
                cardColor: CardColor.Blue,
                asADigimon: true));
        }
        #endregion

        #region Treat this Tamer as a level 3 blue Digimon for this digivolution attempt
        if (timing == EffectTiming.BeforePayCost)
        {
            bool CanUseCondition(Hashtable hashtable)
            {
                if (CardEffectCommons.IsExistOnHand(card))
                {
                    bool PermanentCondition(Permanent targetPermanent)
                    {
                        return targetPermanent.IsTamer;
                    }

                    bool CardCondition(CardSource cardSource)
                    {
                        return cardSource == card;
                    }

                    return CardEffectCommons.CanTriggerWhenPermanentWouldDigivolve(
                        hashtable,
                        PermanentCondition,
                        CardCondition);
                }

                return false;
            }

            ActivateClass activateClass = new ActivateClass();

            activateClass.SetUpICardEffect(
                "Treat this Tamer as a level 3 blue Digimon for this digivolution attempt",
                CanUseCondition,
                card);

            activateClass.SetUpActivateClass(
                null,
                ActivateCoroutine,
                -1,
                false,
                "");

            activateClass.SetIsBackgroundProcess(true);

            IEnumerator ActivateCoroutine(Hashtable hashtable)
            {
                List<Permanent> targetPermanents =
                    CardEffectCommons.GetPermanentsFromHashtable(hashtable);

                if (targetPermanents == null || targetPermanents.Count == 0)
                    yield break;

                Permanent targetPermanent = targetPermanents.FirstOrDefault(
                    permanent => permanent != null && permanent.IsTamer);

                if (targetPermanent == null)
                    yield break;

                yield return CardEffectCommons.BecomeDigimonForDigivolutionAttempt(
                    targetPermanent: targetPermanent,
                    level: 3,
                    color: CardColor.Blue,
                    activateClass: activateClass);
            }

            cardEffects.Add(activateClass);
        }
        #endregion

        #region When Digivolving
        if (timing == EffectTiming.OnEnterFieldAnyone)
        {
            ActivateClass activateClass = new ActivateClass();
            activateClass.SetUpICardEffect("Opponent's 1 Digimon can't Attack or Block", CanUseCondition, card);
            activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, -1, false, EffectDescription());
            cardEffects.Add(activateClass);

            string EffectDescription()
            {
                return "[When Digivolving] If a card with [Hybrid] in its traits or [Tommy Himi] is in this Digimon's digivolution cards, 1 of your opponent's Digimon with no digivolution cards can't attack or block until the end of their next turn.";
            }

            bool CanSelectPermanentCondition(Permanent permanent)
            {
                return CardEffectCommons.IsPermanentExistsOnOpponentBattleAreaDigimon(permanent, card)
                    && permanent.HasNoDigivolutionCards;
            }

            bool CanUseCondition(Hashtable hashtable)
            {
                return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                    && CardEffectCommons.CanTriggerWhenDigivolving(hashtable, card);
            }

            bool CanActivateCondition(Hashtable hashtable)
            {
                return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass)
                    && card.PermanentOfThisCard().DigivolutionCards.Count((cardSource) => cardSource.EqualsTraits("Hybrid") || cardSource.EqualsCardName("Tommy Himi")) >= 1;
            }

            IEnumerator ActivateCoroutine(Hashtable _hashtable)
            {
                if (CardEffectCommons.HasMatchConditionPermanent(CanSelectPermanentCondition))
                {
                    SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                    selectPermanentEffect.SetUp(
                        selectPlayer: card.Owner,
                        canTargetCondition: CanSelectPermanentCondition,
                        canTargetCondition_ByPreSelecetedList: null,
                        canEndSelectCondition: null,
                        maxCount: 1,
                        canNoSelect: false,
                        canEndNotMax: false,
                        selectPermanentCoroutine: SelectPermanentCoroutine,
                        afterSelectPermanentCoroutine: null,
                        mode: SelectPermanentEffect.Mode.Custom,
                        cardEffect: activateClass);

                    selectPermanentEffect.SetUpCustomMessage("Select 1 Digimon that will get effects.", "The opponent is selecting 1 Digimon that will get effects.");

                    yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());

                    IEnumerator SelectPermanentCoroutine(Permanent permanent)
                    {
                        Permanent selectedPermanent = permanent;

                        yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.GainCanNotAttack(targetPermanent: selectedPermanent, defenderCondition: null, effectDuration: EffectDuration.UntilOpponentTurnEnd, activateClass: activateClass, effectName: "Can't Attack"));

                        yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.GainCanNotBlock(targetPermanent: selectedPermanent, attackerCondition: null, effectDuration: EffectDuration.UntilOpponentTurnEnd, activateClass: activateClass, effectName: "Can't Block"));
                    }
                }
            }
        }
        #endregion

        return cardEffects;
    }
}
