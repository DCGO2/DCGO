using System;
using System.Collections;
using System.Collections.Generic;

// Nyaromon
namespace DCGO.CardEffects.EX14
{
    public class EX14_001 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Inherited - When Attacking
            if (timing == EffectTiming.OnAllyAttack)
            {
                bool CanSelectCardCondition(CardSource cardSource, ActivateClass activateClass)
                    => cardSource.EqualsTraits("TERMINAL")
                        && cardSource.HasPlayCost
                        && CardEffectCommons.CanPlayAsNewPermanent(cardSource, true, activateClass, fixedCost: Math.Max(0, cardSource.GetCostItself - 2));

                bool AdditionalActivateCondition(Hashtable hashtable, ActivateClass activateClass)
                    => CardEffectCommons.HasMatchConditionOwnersHand(card, cardSource => CanSelectCardCondition(cardSource, activateClass));

                IEnumerator ActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                        canTargetCondition: cardSource => CanSelectCardCondition(cardSource, activateClass),
                        root: SelectCardEffect.Root.Hand,
                        cardEffect: activateClass,
                        payCost: true,
                        reduceCostTuple: (reduceCost: 2, reduceCostCardCondition: null)));
                }

                cardEffects.Add(CardEffectFactory.WhenAttackingClass(
                    card,
                    "May play 1 [TERMINAL] card from hand for 2 less",
                    ActivateCoroutine,
                    "[When Attacking] [Once Per Turn] You may play 1 card with the [TERMINAL] trait from your hand with the cost reduced by 2.",
                    optional: true,
                    additionalActivateCondition: AdditionalActivateCondition,
                    maxCountPerTurn: 1,
                    hashValue: "EX14_001_Inherited",
                    isInherited: true));
            }
            #endregion

            return cardEffects;
        }
    }
}
