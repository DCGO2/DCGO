using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Folder Continent
namespace DCGO.CardEffects.P
{
    public class P_256 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            bool HasFolderTrait(CardSource cardSource)
                => cardSource.EqualsTraits("NSp")
                    || cardSource.EqualsTraits("DS")
                    || cardSource.EqualsTraits("NSo")
                    || cardSource.EqualsTraits("WG")
                    || cardSource.EqualsTraits("ME")
                    || cardSource.EqualsTraits("VB");

            #region Ignore Color Requirement
            if (timing == EffectTiming.None)
            {
                IgnoreColorConditionClass ignoreColorConditionClass = new IgnoreColorConditionClass();
                ignoreColorConditionClass.SetUpICardEffect("Ignore color requirements", CanUseCondition, card);
                ignoreColorConditionClass.SetUpIgnoreColorConditionClass(cardCondition: cardSource => cardSource == card);
                cardEffects.Add(ignoreColorConditionClass);

                bool CanUseCondition(Hashtable hashtable)
                    => !card.Owner.SecurityCards.Any(cardSource => !cardSource.IsFlipped && cardSource.EqualsCardName("Folder Continent"));
            }
            #endregion

            #region {Security} All Turns
            if (timing == EffectTiming.None)
            {
                string EffectDescription()
                    => "{Security} [All Turns] All of your level 3 or higher Digimon get +2000 DP.";

                bool Condition()
                    => CardEffectCommons.IsExistInSecurity(card, false);

                bool PermanentCondition(Permanent permanent)
                    => CardEffectCommons.IsPermanentExistsOnOwnerBattleAreaDigimon(permanent, card)
                        && permanent.TopCard.HasLevel
                        && permanent.Level >= 3;

                cardEffects.Add(CardEffectFactory.ChangeDPStaticEffect(
                    permanentCondition: PermanentCondition,
                    changeValue: 2000,
                    isInheritedEffect: false,
                    card: card,
                    condition: Condition,
                    effectName: EffectDescription));
            }
            #endregion

            #region Main
            if (timing == EffectTiming.OptionSkill)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("Replace your top security card with this face-up card, then if your turn, may play 1 card for 3 less", CanUseCondition, card);
                activateClass.SetUpActivateClass(null, ActivateCoroutine, -1, false, EffectDescription());
                activateClass.SetIsOptionEffect(true);
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[Main] Add your top security card to the hand and place this card face up as the top security card. Then, if it's your turn, you may play 1 [NSp], [DS], [NSo], [WG], [ME] or [VB] trait card from your hand with the cost reduced by 3.";

                bool CanUseCondition(Hashtable hashtable)
                    => CardEffectCommons.CanTriggerOptionMainEffect(hashtable, card);

                bool CanSelectCardCondition(CardSource cardSource)
                    => HasFolderTrait(cardSource)
                        && cardSource.HasPlayCost
                        && CardEffectCommons.CanPlayAsNewPermanent(cardSource, true, activateClass, fixedCost: Math.Max(0, cardSource.GetCostItself - 3));

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectFactory.ReplaceTopSecurityWithFaceUpOptionEffect(card, activateClass));

                    if (!CardEffectCommons.IsOwnerTurn(card)
                        || !CardEffectCommons.HasMatchConditionOwnersHand(card, CanSelectCardCondition)) yield break;

                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                        canTargetCondition: CanSelectCardCondition,
                        root: SelectCardEffect.Root.Hand,
                        cardEffect: activateClass,
                        payCost: true,
                        reduceCostTuple: (reduceCost: 3, reduceCostCardCondition: null)));
                }
            }
            #endregion

            #region Security
            if (timing == EffectTiming.SecuritySkill)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("May play 1 play cost 5 or lower [NSp]/[DS]/[NSo]/[WG]/[ME]/[VB] card from hand or trash for free", CanUseCondition, card);
                activateClass.SetUpActivateClass(null, ActivateCoroutine, -1, true, EffectDescription());
                activateClass.SetIsSecurityEffect(true);
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[Security] You may play 1 play cost 5 or lower [NSp], [DS], [NSo], [WG], [ME] or [VB] trait card from your hand or trash without paying the cost.";

                bool CanSelectCardCondition(CardSource cardSource, SelectCardEffect.Root root)
                    => HasFolderTrait(cardSource)
                        && cardSource.HasPlayCost
                        && cardSource.BasePlayCostFromEntity <= 5
                        && CardEffectCommons.CanPlayAsNewPermanent(cardSource, false, activateClass, root);

                bool CanPlayFromHand()
                    => CardEffectCommons.HasMatchConditionOwnersHand(card, cardSource => CanSelectCardCondition(cardSource, SelectCardEffect.Root.Hand));

                bool CanPlayFromTrash()
                    => CardEffectCommons.HasMatchConditionOwnersCardInTrash(card, cardSource => CanSelectCardCondition(cardSource, SelectCardEffect.Root.Trash));

                bool CanUseCondition(Hashtable hashtable)
                    => CardEffectCommons.CanTriggerSecurityEffect(hashtable, card)
                        && (CanPlayFromHand() || CanPlayFromTrash());

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    bool canPlayFromHand = CanPlayFromHand();
                    bool canPlayFromTrash = CanPlayFromTrash();

                    if (!canPlayFromHand && !canPlayFromTrash) yield break;

                    SelectCardEffect.Root root = canPlayFromHand ? SelectCardEffect.Root.Hand : SelectCardEffect.Root.Trash;

                    if (canPlayFromHand && canPlayFromTrash)
                    {
                        List<SelectionElement<int>> selectionElements = new List<SelectionElement<int>>()
                        {
                            new(message: "From hand", value: 1, spriteIndex: 0),
                            new(message: "From trash", value: 2, spriteIndex: 0),
                            new(message: "Don't play", value: 0, spriteIndex: 1),
                        };

                        GManager.instance.userSelectionManager.SetIntSelection(
                            selectionElements: selectionElements,
                            selectPlayer: card.Owner,
                            selectPlayerMessage: "From which area will you play a card?",
                            notSelectPlayerMessage: "The opponent is choosing from which area to play a card.");

                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.userSelectionManager.WaitForEndSelect());

                        int answer = GManager.instance.userSelectionManager.SelectedIntValue;

                        if (answer == 0) yield break;

                        root = answer == 1 ? SelectCardEffect.Root.Hand : SelectCardEffect.Root.Trash;
                    }

                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                        canTargetCondition: cardSource => CanSelectCardCondition(cardSource, root),
                        root: root,
                        cardEffect: activateClass,
                        payCost: false));
                }
            }
            #endregion

            return cardEffects;
        }
    }
}
