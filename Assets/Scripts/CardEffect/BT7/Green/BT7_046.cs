using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Beetlemon
public class BT7_046 : CEntity_Effect
{
    public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
    {
        List<ICardEffect> cardEffects = new List<ICardEffect>();

        #region Alternate Digivolution Condition - Green Tamer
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
                cardColor: CardColor.Green,
                asADigimon: true));
        }
        #endregion

        #region Treat this Tamer as a level 3 green Digimon for this digivolution attempt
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
                "Treat this Tamer as a level 3 green Digimon for this digivolution attempt",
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
                    color: CardColor.Green,
                    activateClass: activateClass);
            }

            cardEffects.Add(activateClass);
        }
        #endregion

        #region When Digivolving
        if (timing == EffectTiming.OnEnterFieldAnyone)
        {
            ActivateClass activateClass = new ActivateClass();
            activateClass.SetUpICardEffect("Reveal the top 5 cards of deck", CanUseCondition, card);
            activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, -1, false, EffectDescription());
            cardEffects.Add(activateClass);

            string EffectDescription()
            {
                return "[When Digivolving] Reveal the top 5 cards of your deck. Add 1 card with [Hybrid] in its traits and 1 [J.P. Shibayama] among them to your hand. Place the remaining cards at the bottom of your deck in any order.";
            }

            bool CanSelectCardCondition(CardSource cardSource)
            {
                return cardSource.CardTraits.Contains("Hybrid");
            }

            bool CanSelectCardCondition1(CardSource cardSource)
            {
                return cardSource.CardNames.Contains("J.P. Shibayama");
            }

            bool CanUseCondition(Hashtable hashtable)
            {
                return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                    && CardEffectCommons.CanTriggerWhenDigivolving(hashtable, card);
            }

            bool CanActivateCondition(Hashtable hashtable)
            {
                return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass);
            }

            IEnumerator ActivateCoroutine(Hashtable _hashtable)
            {
                yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.SimplifiedRevealDeckTopCardsAndSelect(
                    revealCount: 5,
                    simplifiedSelectCardConditions:
                    new SimplifiedSelectCardConditionClass[]
                    {
                        new SimplifiedSelectCardConditionClass(
                            canTargetCondition:CanSelectCardCondition,
                            message: "Select 1 card with [Hybrid] in its traits.",
                            mode: SelectCardEffect.Mode.AddHand,
                            maxCount: 1,
                            selectCardCoroutine: null),
                        new SimplifiedSelectCardConditionClass(
                            canTargetCondition:CanSelectCardCondition1,
                            message: "Select 1 [J.P. Shibayama].",
                            mode: SelectCardEffect.Mode.AddHand,
                            maxCount: 1,
                            selectCardCoroutine: null),
                    },
                    remainingCardsPlace: RemainingCardsPlace.DeckBottom,
                    activateClass: activateClass,
                    mutualConditions: true
                ));
            }
        }
        #endregion

        return cardEffects;
    }
}
