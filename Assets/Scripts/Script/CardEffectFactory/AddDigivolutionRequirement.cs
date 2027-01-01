using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;

public partial class CardEffectFactory
{
    #region Static effect that adds one's own card's digivolution requirement
    public static AddDigivolutionRequirementClass AddSelfDigivolutionRequirementStaticEffect(
        Func<Permanent, bool> permanentCondition,
        int digivolutionCost,
        bool ignoreDigivolutionRequirement,
        CardSource card,
        Func<bool> condition,
        string effectName = null,
        Func<CardSource, bool> cardCondition = null,
        Func<int> costEquation = null,
        CardColor cardColor = CardColor.None,
        int level = -1,
        int minLevel = -1,
        int maxLevel = -1,
        bool asADigimon = false)
    {
        bool CanUseCondition()
        {
            return condition == null || condition();
        }

        return AddDigivolutionRequirementStaticEffect(
            permanentCondition: permanentCondition,
            cardCondition: cardCondition ?? ((cardSource) => cardSource == card),
            ignoreDigivolutionRequirement: ignoreDigivolutionRequirement,
            digivolutionCost: digivolutionCost,
            isInheritedEffect: false,
            card: card,
            condition: CanUseCondition,
            effectName: effectName ?? "Can digivolve to this card",
            costEquation: costEquation,
            cardColor: cardColor,
            level: level,
            minLevel: minLevel,
            maxLevel: maxLevel,
            asADigimon: asADigimon);
    }
    #endregion

    #region Static effect that adds digivolution requirement
    public static AddDigivolutionRequirementClass AddDigivolutionRequirementStaticEffect(
        Func<Permanent, bool> permanentCondition,
        Func<CardSource, bool> cardCondition,
        bool ignoreDigivolutionRequirement,
        int digivolutionCost,
        bool isInheritedEffect,
        CardSource card,
        Func<bool> condition,
        string effectName,
        Func<int> costEquation = null,
        CardColor cardColor = CardColor.None,
        int level = -1,
        int minLevel = -1,
        int maxLevel = -1,
        bool asADigimon = false)
    {
        AddDigivolutionRequirementClass addDigivolutionRequirementClass =
            new AddDigivolutionRequirementClass();

        addDigivolutionRequirementClass.SetUpICardEffect(
            effectName,
            CanUseCondition,
            card);

        addDigivolutionRequirementClass.SetUpAddDigivolutionRequirementClass(
            getEvoCost: GetEvoCost,
            asADigimon: asADigimon);

        if (isInheritedEffect)
        {
            addDigivolutionRequirementClass.SetIsInheritedEffect(true);
        }

        bool CanUseCondition(Hashtable hashtable)
        {
            return condition == null || condition();
        }

        int GetEvoCost(
            Permanent permanent,
            CardSource cardSource,
            CardEffectCommons.IgnoreRequirement ignore,
            bool checkAvailability)
        {
            if (ignoreDigivolutionRequirement
                && !cardSource.Owner.CanIgnoreDigivolutionRequirement(permanent, cardSource))
            {
                return -1;
            }

            if (cardColor == CardColor.None
                || ((ignore.Equals(CardEffectCommons.IgnoreRequirement.Color)
                        || ignore.Equals(CardEffectCommons.IgnoreRequirement.All))
                    && cardSource.Owner.CanIgnoreDigivolutionRequirement(permanent, cardSource))
                || permanent.TopCard.CardColors.Contains(cardColor))
            {
                bool ignoreLevel =
                    (level < 0 && minLevel < 0 && maxLevel < 0)
                    || ((ignore.Equals(CardEffectCommons.IgnoreRequirement.Level)
                            || ignore.Equals(CardEffectCommons.IgnoreRequirement.All))
                        && cardSource.Owner.CanIgnoreDigivolutionRequirement(permanent, cardSource));

                if (ignoreLevel
                    || (permanent.TopCard.HasLevel
                        && (permanent.TopCard.Level == level
                            || (level < 0
                                && (minLevel < 0 || permanent.TopCard.Level >= minLevel)
                                && (maxLevel < 0 || permanent.TopCard.Level <= maxLevel)))))
                {
                    if (CardCondition(cardSource) && PermanentCondition(permanent))
                    {
                        return costEquation != null ? costEquation() : digivolutionCost;
                    }
                }
            }

            return -1;
        }

        bool PermanentCondition(Permanent permanent)
        {
            if (permanent != null)
            {
                if (permanent.TopCard != null)
                {
                    if (permanentCondition == null || permanentCondition(permanent))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        bool CardCondition(CardSource cardSource)
        {
            if (cardSource != null)
            {
                if (cardCondition == null || cardCondition(cardSource))
                {
                    return true;
                }
            }

            return false;
        }

        return addDigivolutionRequirementClass;
    }
#endregion

}