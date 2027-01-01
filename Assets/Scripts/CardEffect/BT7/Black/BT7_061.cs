using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Gigasmon
public class BT7_061 : CEntity_Effect
{
    public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
    {
        List<ICardEffect> cardEffects = new List<ICardEffect>();

        #region Alternate Digivolution Condition - Black Tamer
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
                digivolutionCost: 3,
                ignoreDigivolutionRequirement: false,
                card: card,
                condition: Condition,
                cardColor: CardColor.Black,
                asADigimon: true));
        }
        #endregion

        #region Treat this Tamer as a level 3 black Digimon for this digivolution attempt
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
                "Treat this Tamer as a level 3 black Digimon for this digivolution attempt",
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
                    color: CardColor.Black,
                    activateClass: activateClass);
            }

            cardEffects.Add(activateClass);
        }
        #endregion

        #region Blocker
        if (timing == EffectTiming.None)
        {
            cardEffects.Add(CardEffectFactory.BlockerSelfStaticEffect(isInheritedEffect: false, card: card, condition: null));
        }
        #endregion

        return cardEffects;
    }
}
