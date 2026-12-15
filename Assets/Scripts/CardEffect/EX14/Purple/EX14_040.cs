using System;
using System.Collections;
using System.Collections.Generic;

// DemiDevimon
namespace DCGO.CardEffects.EX14
{
    public class EX14_040 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Shared WM/OP
            string SharedEffectName = "Reveal 3, add 1 [Creepymon] text/[Evil]/[Fallen Angel]/[Wrath] card to hand, then trash 1 hand card";

            string SharedEffectDescription(string tag)
                => $"[{tag}] Reveal the top 3 cards of your deck. Add 1 card with [Creepymon] in its text or the [Evil], [Fallen Angel] or [Wrath] trait among them to the hand. Return the rest to the bottom of the deck. Then, trash 1 card in your hand.";

            bool CanSelectCardCondition(CardSource cardSource)
                => cardSource.HasText("Creepymon")
                    || cardSource.EqualsTraits("Evil")
                    || cardSource.EqualsTraits("Fallen Angel")
                    || cardSource.EqualsTraits("Wrath");

            IEnumerator SharedActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
            {
                if (card.Owner.LibraryCards.Count >= 1)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.SimplifiedRevealDeckTopCardsAndSelect(
                        revealCount: 3,
                        simplifiedSelectCardConditions: new SimplifiedSelectCardConditionClass[]
                        {
                            new SimplifiedSelectCardConditionClass(
                                canTargetCondition: CanSelectCardCondition,
                                message: "Select 1 card with [Creepymon] in its text or the [Evil], [Fallen Angel] or [Wrath] trait.",
                                mode: SelectCardEffect.Mode.AddHand,
                                maxCount: 1,
                                selectCardCoroutine: null),
                        },
                        remainingCardsPlace: RemainingCardsPlace.DeckBottom,
                        activateClass: activateClass));
                }

                if (card.Owner.HandCards.Count >= 1)
                {
                    SelectHandEffect selectHandEffect = GManager.instance.GetComponent<SelectHandEffect>();

                    selectHandEffect.SetUp(
                        selectPlayer: card.Owner,
                        canTargetCondition: _ => true,
                        canTargetCondition_ByPreSelecetedList: null,
                        canEndSelectCondition: null,
                        maxCount: Math.Min(1, card.Owner.HandCards.Count),
                        canNoSelect: false,
                        canEndNotMax: false,
                        isShowOpponent: true,
                        selectCardCoroutine: null,
                        afterSelectCardCoroutine: null,
                        mode: SelectHandEffect.Mode.Discard,
                        cardEffect: activateClass);

                    yield return ContinuousController.instance.StartCoroutine(selectHandEffect.Activate());
                }
            }

            CardEffectFactory.ActivateClassesForSharedEffects(
                ref cardEffects, timing, card,
                SharedEffectName,
                SharedActivateCoroutine,
                SharedEffectDescription,
                optional: false,
                whenMoving: true,
                onPlay: true);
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
                    hashValue: "EX14_040_Inherited",
                    isInherited: true));
            }
            #endregion

            return cardEffects;
        }
    }
}
