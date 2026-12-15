using System.Collections;
using System.Collections.Generic;

// Vilemon
namespace DCGO.CardEffects.EX14
{
    public class EX14_042 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Shared WM/OP/WD
            string SharedEffectName = "If opponent's trash has 10 or fewer cards, trash the top 2 cards of both players' decks";

            string SharedEffectDescription(string tag)
                => $"[{tag}] If your opponent's trash has 10 or fewer cards, trash the top 2 cards of both players' decks.";

            bool SharedActivateCondition(Hashtable hashtable, ActivateClass activateClass)
                => card.Owner.Enemy.TrashCards.Count <= 10;

            IEnumerator SharedActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
            {
                yield return ContinuousController.instance.StartCoroutine(new IAddTrashCardsFromLibraryTop(2, card.Owner, activateClass).AddTrashCardsFromLibraryTop());
                yield return ContinuousController.instance.StartCoroutine(new IAddTrashCardsFromLibraryTop(2, card.Owner.Enemy, activateClass).AddTrashCardsFromLibraryTop());
            }

            CardEffectFactory.ActivateClassesForSharedEffects(
                ref cardEffects, timing, card,
                SharedEffectName,
                SharedActivateCoroutine,
                SharedEffectDescription,
                optional: false,
                additionalActivateCondition: SharedActivateCondition,
                whenMoving: true,
                onPlay: true,
                whenDigivolving: true);
            #endregion

            #region All Turns - Guard
            if (timing == EffectTiming.WhenRemoveField)
            {
                cardEffects.Add(CardEffectFactory.GuardSelfEffect(
                    isInheritedEffect: false,
                    card: card,
                    condition: () => card.Owner.Enemy.TrashCards.Count >= 10));
            }
            #endregion

            #region Inherited - When Attacking
            if (timing == EffectTiming.OnAllyAttack)
            {
                IEnumerator ActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
                {
                    yield return ContinuousController.instance.StartCoroutine(new IAddTrashCardsFromLibraryTop(1, card.Owner, activateClass).AddTrashCardsFromLibraryTop());
                    yield return ContinuousController.instance.StartCoroutine(new IAddTrashCardsFromLibraryTop(1, card.Owner.Enemy, activateClass).AddTrashCardsFromLibraryTop());
                }

                cardEffects.Add(CardEffectFactory.WhenAttackingClass(
                    card,
                    "Trash the top card of both players' decks",
                    ActivateCoroutine,
                    "[When Attacking] [Once Per Turn] Trash the top card of both players' decks.",
                    optional: false,
                    maxCountPerTurn: 1,
                    hashValue: "EX14_042_Inherited",
                    isInherited: true));
            }
            #endregion

            return cardEffects;
        }
    }
}
