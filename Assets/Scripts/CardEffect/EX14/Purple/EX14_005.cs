using System.Collections;
using System.Collections.Generic;

// Pagumon
namespace DCGO.CardEffects.EX14
{
    public class EX14_005 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Inherited - On Deletion
            if (timing == EffectTiming.OnDestroyedAnyone)
            {
                bool CanSelectCardCondition(CardSource cardSource, ActivateClass activateClass)
                    => (cardSource.EqualsTraits("Evil") || cardSource.EqualsTraits("Wrath"))
                        && cardSource.HasPlayCost
                        && cardSource.BasePlayCostFromEntity <= 4
                        && CardEffectCommons.CanPlayAsNewPermanent(cardSource, false, activateClass, SelectCardEffect.Root.Trash);

                bool AdditionalActivateCondition(Hashtable hashtable, ActivateClass activateClass)
                    => card.Owner.Enemy.TrashCards.Count >= 10
                        && CardEffectCommons.HasMatchConditionOwnersCardInTrash(card, cardSource => CanSelectCardCondition(cardSource, activateClass));

                IEnumerator ActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                        canTargetCondition: cardSource => CanSelectCardCondition(cardSource, activateClass),
                        root: SelectCardEffect.Root.Trash,
                        cardEffect: activateClass,
                        payCost: false));
                }

                cardEffects.Add(CardEffectFactory.OnDeletionClass(
                    card,
                    "If opponent's trash has 10+ cards, may play 1 cost 4 or lower [Evil]/[Wrath] card from trash",
                    ActivateCoroutine,
                    "[On Deletion] If your opponent has 10 or more cards in their trash, you may play 1 play cost 4 or lower [Evil] or [Wrath] trait card from your trash without paying the cost.",
                    optional: false,
                    isSkippable: true,
                    additionalActivateCondition: AdditionalActivateCondition,
                    isInherited: true));
            }
            #endregion

            return cardEffects;
        }
    }
}
