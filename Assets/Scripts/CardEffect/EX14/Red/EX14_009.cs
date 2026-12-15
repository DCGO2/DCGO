using System.Collections;
using System.Collections.Generic;

// Agumon
namespace DCGO.CardEffects.EX14
{
    public class EX14_009 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Alternate Digivolution Requirement - Lv.2 w/[TERMINAL] trait
            if (timing == EffectTiming.None)
            {
                static bool PermanentCondition(Permanent targetPermanent)
                    => targetPermanent.TopCard.EqualsTraits("TERMINAL");

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(
                    permanentCondition: PermanentCondition,
                    digivolutionCost: 0,
                    ignoreDigivolutionRequirement: false,
                    card: card,
                    condition: null,
                    level: 2));
            }
            #endregion

            #region Shared WM/OP
            string SharedEffectName = "Reveal 3, add 1 [TERMINAL]/[NEXT] card to hand, place 1 face down under a [TERMINAL] Tamer";

            string SharedEffectDescription(string tag)
                => $"[{tag}] Reveal the top 3 cards of your deck. Among them, add 1 [TERMINAL] or [NEXT] trait card to the hand and place 1 such card face down under any of your [TERMINAL] trait Tamers. Return the rest to the bottom of the deck.";

            bool CanSelectCardCondition(CardSource cardSource)
                => cardSource.EqualsTraits("TERMINAL") || cardSource.EqualsTraits("NEXT");

            bool CanSelectTamerCondition(Permanent permanent)
                => CardEffectCommons.IsPermanentExistsOnOwnerBattleAreaTamer(permanent, card)
                    && permanent.TopCard.EqualsTraits("TERMINAL");

            bool SharedActivateCondition(Hashtable hashtable, ActivateClass activateClass)
                => card.Owner.LibraryCards.Count >= 1;

            IEnumerator SharedActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
            {
                CardSource tuckedCard = null;

                IEnumerator PlaceUnderTamer(CardSource cardSource)
                {
                    tuckedCard = cardSource;
                    yield return null;
                }

                List<SimplifiedSelectCardConditionClass> selectConditions = new List<SimplifiedSelectCardConditionClass>()
                {
                    new SimplifiedSelectCardConditionClass(
                        canTargetCondition: CanSelectCardCondition,
                        message: "Select 1 [TERMINAL] or [NEXT] trait card to add to the hand.",
                        mode: SelectCardEffect.Mode.AddHand,
                        maxCount: 1,
                        selectCardCoroutine: null),
                };

                if (CardEffectCommons.HasMatchConditionOwnersPermanent(card, CanSelectTamerCondition))
                {
                    selectConditions.Add(new SimplifiedSelectCardConditionClass(
                        canTargetCondition: CanSelectCardCondition,
                        message: "Select 1 [TERMINAL] or [NEXT] trait card to place face down under a [TERMINAL] Tamer.",
                        mode: SelectCardEffect.Mode.Custom,
                        maxCount: 1,
                        selectCardCoroutine: PlaceUnderTamer));
                }

                yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.SimplifiedRevealDeckTopCardsAndSelect(
                    revealCount: 3,
                    simplifiedSelectCardConditions: selectConditions.ToArray(),
                    remainingCardsPlace: RemainingCardsPlace.DeckBottom,
                    activateClass: activateClass));

                if (tuckedCard != null && CardEffectCommons.HasMatchConditionOwnersPermanent(card, CanSelectTamerCondition))
                {
                    SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                    selectPermanentEffect.SetUp(
                        selectPlayer: card.Owner,
                        canTargetCondition: CanSelectTamerCondition,
                        canTargetCondition_ByPreSelecetedList: null,
                        canEndSelectCondition: null,
                        maxCount: 1,
                        canNoSelect: false,
                        canEndNotMax: false,
                        selectPermanentCoroutine: SelectTamerCoroutine,
                        afterSelectPermanentCoroutine: null,
                        mode: SelectPermanentEffect.Mode.Custom,
                        cardEffect: activateClass);

                    selectPermanentEffect.SetUpCustomMessage("Select 1 [TERMINAL] Tamer to place the card under.", "The opponent is selecting 1 Tamer to place the card under.");

                    yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());

                    IEnumerator SelectTamerCoroutine(Permanent permanent)
                    {
                        yield return ContinuousController.instance.StartCoroutine(permanent.AddDigivolutionCardsBottom(
                            new List<CardSource>() { tuckedCard }, activateClass, isFacedown: true));
                    }
                }
            }

            CardEffectFactory.ActivateClassesForSharedEffects(
                ref cardEffects, timing, card,
                SharedEffectName,
                SharedActivateCoroutine,
                SharedEffectDescription,
                optional: false,
                additionalActivateCondition: SharedActivateCondition,
                whenMoving: true,
                onPlay: true);
            #endregion

            #region Inherited - Your Turn +2000 DP
            if (timing == EffectTiming.None)
            {
                cardEffects.Add(CardEffectFactory.ChangeSelfDPStaticEffect(
                    changeValue: 2000,
                    isInheritedEffect: true,
                    card: card,
                    condition: () => CardEffectCommons.IsOwnerTurn(card)));
            }
            #endregion

            return cardEffects;
        }
    }
}
