using System.Collections;
using System.Collections.Generic;
using System.Linq;

// KendoGarurumon
public class BT7_022 : CEntity_Effect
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
            activateClass.SetUpICardEffect("This Digimon gains Jamming", CanUseCondition, card);
            activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, -1, false, EffectDescription());
            cardEffects.Add(activateClass);

            string EffectDescription()
            {
                return "[When Digivolving] If a card with [Hybrid] in its traits or [Koji Minamoto] is in this Digimon's digivolution cards, this Digimon gains <Jamming> for the turn. (This Digimon can't be deleted in battles against Security Digimon.)";
            }

            bool CanUseCondition(Hashtable hashtable)
            {
                return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                    && CardEffectCommons.CanTriggerWhenDigivolving(hashtable, card);
            }

            bool CanActivateCondition(Hashtable hashtable)
            {
                return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass)
                    && card.PermanentOfThisCard().DigivolutionCards.Count((cardSource) => cardSource.EqualsTraits("Hybrid") || cardSource.EqualsCardName("Koji Minamoto")) >= 1;
            }

            IEnumerator ActivateCoroutine(Hashtable _hashtable)
            {
                yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.GainJamming(targetPermanent: card.PermanentOfThisCard(), effectDuration: EffectDuration.UntilEachTurnEnd, activateClass: activateClass));
            }
        }
        #endregion

        return cardEffects;
    }
}
