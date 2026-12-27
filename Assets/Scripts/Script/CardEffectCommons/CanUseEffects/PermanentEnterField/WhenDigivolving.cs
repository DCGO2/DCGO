
using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;

public partial class CardEffectCommons
{
    #region Can trigger [When Digivolving] effect

    public static bool CanTriggerWhenDigivolving(
        Hashtable hashtable,
        CardSource card,
        Func<SelectCardEffect.Root, bool> rootCondition = null)
    {
        return CanTriggerOnEnterField(
            hashtable,
            card,
            true,
            rootCondition);
    }

    #endregion

    #region Can trigger "When permanent digivolves" effect

    public static bool CanTriggerWhenPermanentDigivolving(
        Hashtable hashtable,
        Func<Permanent, bool> permanentCondition,
        Func<SelectCardEffect.Root, bool> rootCondition = null,
        bool wasTamer = false,
        bool wasTamerOrDigimon = false)
    {
        // These two options are mutually exclusive.
        if (wasTamer && wasTamerOrDigimon)
            return false;

        return CanTriggerOnPermanentEnterField(
            hashtable,
            permanentCondition,
            true,
            rootCondition,
            wasTamer,
            wasTamerOrDigimon);
    }

    #endregion

    #region Can trigger "When permanent is played or digivolves" effect

    static bool CanTriggerOnPermanentEnterField(
        Hashtable hashtable,
        Func<Permanent, bool> permanentCondition,
        bool isEvolution,
        Func<SelectCardEffect.Root, bool> rootCondition = null,
        bool wasTamer = false,
        bool wasTamerOrDigimon = false)
    {
        bool IsEvolution = CardEffectCommons.IsEvolution(hashtable);

        if (IsEvolution == isEvolution)
        {
            List<Hashtable> hashtables =
                GetHashtablesFromHashtable(hashtable);

            if (hashtables != null)
            {
                foreach (Hashtable hashtable1 in hashtables)
                {
                    Permanent permanent =
                        GetPermanentFromHashtable(hashtable1);

                    if (permanent != null)
                    {
                        if (permanentCondition != null)
                        {
                            if (permanentCondition(permanent))
                            {
                                // Check what the permanent was before digivolving.
                                // Played permanents do not need this check.
                                if (isEvolution)
                                {
                                    bool wasDigimonBeforeDigivolving =
                                        hashtable1.ContainsKey("WasDigimonBeforeDigivolving")
                                        && hashtable1["WasDigimonBeforeDigivolving"] is bool
                                        && (bool)hashtable1["WasDigimonBeforeDigivolving"];

                                    bool wasTamerBeforeDigivolving =
                                        hashtable1.ContainsKey("WasTamerBeforeDigivolving")
                                        && hashtable1["WasTamerBeforeDigivolving"] is bool
                                        && (bool)hashtable1["WasTamerBeforeDigivolving"];

                                    bool validPreviousType;

                                    if (wasTamer)
                                    {
                                        // Tamer only.
                                        validPreviousType =
                                            wasTamerBeforeDigivolving;
                                    }
                                    else if (wasTamerOrDigimon)
                                    {
                                        // Either Tamer or Digimon.
                                        validPreviousType =
                                            wasTamerBeforeDigivolving
                                            || wasDigimonBeforeDigivolving;
                                    }
                                    else
                                    {
                                        // Default: Digimon only.
                                        validPreviousType =
                                            wasDigimonBeforeDigivolving;
                                    }

                                    if (!validPreviousType)
                                        continue;
                                }

                                SelectCardEffect.Root root =
                                    GetRootFromHashtable(hashtable1);

                                if (
                                    rootCondition == null
                                    || rootCondition(root)
                                    || root == SelectCardEffect.Root.None
                                )
                                {
                                    return true;
                                }
                            }
                        }
                    }
                }
            }
        }

        return false;
    }

    #endregion
}
